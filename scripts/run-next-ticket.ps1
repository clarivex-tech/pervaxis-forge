<#
.SYNOPSIS
  Work through the board's Ready column with an AI coding agent, one issue per fresh session.

.DESCRIPTION
  For each issue: checks the stop file and a clean working tree, updates the base branch, picks the next Ready issue
  (Priority, then age), claims it, runs the AI tool headless with AUTO_APPROVE=true, then checks the card. If the agent
  ended without reaching Done, In review or Blocked, the card is moved to Blocked with a comment.
  The process is in docs/DEVELOPER_PROTOCOL.md (sections 0 and 12). Settings are in scripts/agent-loop.json.

.EXAMPLE
  .\scripts\run-next-ticket.ps1 -Tool claude -DryRun
  .\scripts\run-next-ticket.ps1 -Tool claude -MaxTickets 5
  .\scripts\run-next-ticket.ps1 -Tool copilot
  .\scripts\run-next-ticket.ps1 -Tool claude -Issue 308 -AutoApprove false
#>
param(
	[string]$Tool,
	[ValidateSet('true', 'false')][string]$AutoApprove = 'true',
	[int]$MaxTickets = 0,
	[int]$TimeoutMinutes = 0,
	[int]$Issue = 0,
	[switch]$DryRun
)

$ErrorActionPreference = 'Stop'
# agent-board.ps1 has its own -Issue parameter; dot-sourcing it resets $Issue, so keep the caller's value.
$issueArg = $Issue
. (Join-Path $PSScriptRoot 'agent-board.ps1')
$Issue = $issueArg

$cfg = Get-AgentLoopConfig
$toolNames = @($cfg.tools.PSObject.Properties.Name)
if (-not $Tool) { throw "Pass -Tool <name> to choose the AI tool (no default, so tokens are only spent on purpose). Configured: $($toolNames -join ', ')." }
if ($MaxTickets -le 0) { $MaxTickets = [int]$cfg.maxTickets }
if ($TimeoutMinutes -le 0) { $TimeoutMinutes = [int]$cfg.timeoutMinutes }
$interactive = ($AutoApprove -eq 'false')
if ($interactive -and -not $Issue) { throw 'With -AutoApprove false, pass -Issue <number> (one interactive issue at a time).' }

$toolCfg = $cfg.tools.$Tool
if (-not $toolCfg) { throw "Unknown tool '$Tool'. Configured: $($toolNames -join ', ')." }
$exe = Get-Command $toolCfg.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $exe -and -not $DryRun) { throw "'$($toolCfg.exe)' is not installed or not on PATH." }

$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$loopDir = Join-Path $root '.agent-loop'
$logDir = Join-Path $loopDir 'logs'
$stopFile = Join-Path $loopDir 'STOP'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$me = (Invoke-Gh @('api', 'user', '--jq', '.login')).Trim()
$repoFull = "$($cfg.owner)/$($cfg.repo)"
$base = $cfg.baseBranch

function New-Prompt([int]$Number) {
	$mode = $AutoApprove
	"Follow docs/DEVELOPER_PROTOCOL.md (read it fully first) for GitHub issue #$Number in $repoFull with AUTO_APPROVE=$mode. " +
	"Work on this one issue only. Begin at Step 0 and apply the protocol's Approval mode rules (section 0) at every gate and every question. " +
	"Post the status comments the protocol requires, keep the board card's Status current with scripts/agent-board.ps1, " +
	"and end the session once the card is Done, In review or Blocked."
}

# Windows PowerShell 5.1 joins Start-Process arguments without quoting, so quote anything with spaces.
function Join-Arguments([string[]]$List) {
	($List | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }) -join ' '
}

# Callers wrap the result in @() because PowerShell unwraps a one-item array into a string, and splatting a string passes one character.
function Expand-ToolArgs($Template, [string]$Prompt) {
	@($Template | ForEach-Object { $_.Replace('{PROMPT}', $Prompt) })
}

function Add-IssueComment([int]$Number, [string]$Body) {
	$file = Join-Path $loopDir "comment-$Number.md"
	Set-Content -Path $file -Value $Body -Encoding UTF8
	$null = Invoke-Gh @('issue', 'comment', "$Number", '--repo', $repoFull, '--body-file', $file)
	Remove-Item $file
}

function Test-CleanTree {
	$status = (& git status --porcelain | Out-String).Trim()
	$status.Length -eq 0
}

function Update-BaseBranch {
	& git switch $base | Out-Null
	if ($LASTEXITCODE -ne 0) { return $false }
	& git pull --ff-only origin $base | Out-Null
	$LASTEXITCODE -eq 0
}

$results = @()
$stopReason = 'run limit reached'

Write-Host "Agent loop: $repoFull, board $($cfg.project), tool $Tool, AUTO_APPROVE=$AutoApprove, up to $MaxTickets issue(s), $TimeoutMinutes min each"

for ($n = 0; $n -lt $MaxTickets; $n++) {
	if (Test-Path $stopFile) { $stopReason = 'stop file found (.agent-loop/STOP)'; break }

	if (-not $DryRun) {
		if (-not (Test-CleanTree)) { $stopReason = 'working tree is not clean; commit or stash, then run again'; break }
		if (-not (Update-BaseBranch)) { $stopReason = "could not update $base from origin"; break }
	}

	if ($Issue) {
		$card = Get-IssueCard $Issue
		if ($card.State -ne 'OPEN') { $stopReason = "issue #$Issue is not open"; break }
		$next = [pscustomobject]@{ Number = $card.Number; Title = $card.Title; Priority = $card.Priority }
	}
	else {
		$queue = @(Get-ReadyQueue $me)
		if ($DryRun) {
			if ($queue.Count -eq 0) { Write-Host 'Ready queue is empty.' }
			else {
				Write-Host "Ready queue ($($queue.Count)), in the order the loop would take them:"
				$queue | Format-Table Number, Priority, Created, Title -AutoSize | Out-String | Write-Host
			}
			if (-not $exe) { Write-Host "Note: '$($toolCfg.exe)' is not on PATH; a real run would stop." }
			$stopReason = 'dry run'
			break
		}
		if ($queue.Count -eq 0) { $stopReason = 'no Ready issues left'; break }
		$next = $queue[0]
	}

	if ($DryRun) {
		Write-Host "Would run #$($next.Number) ($($next.Priority)) $($next.Title)"
		$stopReason = 'dry run'
		break
	}

	$number = $next.Number
	$started = Get-Date
	Write-Host ""
	Write-Host "=== #$number [$($next.Priority)] $($next.Title)"
	$null = Invoke-Gh @('issue', 'edit', "$number", '--repo', $repoFull, '--add-assignee', '@me')
	Set-IssueStatus $number 'In progress'

	$prompt = New-Prompt $number
	$exitInfo = ''
	if ($interactive) {
		$toolArgs = @(Expand-ToolArgs $toolCfg.interactive $prompt)
		& $exe.Source @toolArgs
		$exitInfo = "exit code $LASTEXITCODE"
	}
	else {
		$toolArgs = @(Expand-ToolArgs $toolCfg.headless $prompt)
		$log = Join-Path $logDir "$stamp-issue-$number.log"
		$errLog = Join-Path $logDir "$stamp-issue-$number.err.log"
		$emptyInput = Join-Path $loopDir 'empty-input.txt'
		Set-Content -Path $emptyInput -Value '' -Encoding ASCII
		$proc = Start-Process -FilePath $exe.Source -ArgumentList (Join-Arguments $toolArgs) -WorkingDirectory $root `
			-NoNewWindow -PassThru -RedirectStandardOutput $log -RedirectStandardError $errLog -RedirectStandardInput $emptyInput
		$null = $proc.Handle # keeps ExitCode readable after the process ends
		if ($proc.WaitForExit($TimeoutMinutes * 60 * 1000)) {
			$exitInfo = "exit code $($proc.ExitCode)"
		}
		else {
			& taskkill /PID $proc.Id /T /F | Out-Null
			$exitInfo = "timed out after $TimeoutMinutes minutes"
		}
		Write-Host "Agent finished: $exitInfo. Log: .agent-loop/logs/$(Split-Path $log -Leaf)"
	}

	$after = Get-IssueCard $number
	$outcome = $after.Status
	if (@('Done', 'In review', 'Blocked') -notcontains $after.Status) {
		Set-IssueStatus $number 'Blocked'
		$body = "**Agent status: Blocked**`n- Mode: AUTO_APPROVE=$AutoApprove, tool: $Tool`n" +
		"- Summary: the agent session ended ($exitInfo) with the card still in '$($after.Status)'.`n" +
		"- Blocked on: the owner should read the session log on the machine that ran the loop, then move the card back to Ready.`n" +
		"- Follow-ups: none"
		Add-IssueComment $number $body
		$outcome = 'Blocked (by loop)'
	}
	$minutes = [math]::Round(((Get-Date) - $started).TotalMinutes, 1)
	Write-Host "#$number -> $outcome ($minutes min)"
	$results += [pscustomobject]@{ Issue = $number; Title = $next.Title; Priority = $next.Priority; Outcome = $outcome; Minutes = $minutes; Exit = $exitInfo }

	if ($Issue) { $stopReason = 'single issue run'; break }
}

if ($results.Count -gt 0 -and -not $DryRun) {
	if (Test-CleanTree) { Update-BaseBranch | Out-Null }
	$summary = Join-Path $loopDir "run-$stamp.md"
	$lines = @("# Agent loop run $stamp", '', "Repository $repoFull, tool $Tool, AUTO_APPROVE=$AutoApprove. Stopped: $stopReason.", '',
		'| Issue | Priority | Outcome | Minutes | Agent | Title |', '|---|---|---|---|---|---|')
	$lines += $results | ForEach-Object { "| #$($_.Issue) | $($_.Priority) | $($_.Outcome) | $($_.Minutes) | $($_.Exit) | $($_.Title) |" }
	Set-Content -Path $summary -Value $lines -Encoding UTF8
	Write-Host ""
	$results | Format-Table Issue, Priority, Outcome, Minutes, Title -AutoSize | Out-String | Write-Host
	Write-Host "Summary: .agent-loop/$(Split-Path $summary -Leaf)"
}
Write-Host "Stopped: $stopReason"
