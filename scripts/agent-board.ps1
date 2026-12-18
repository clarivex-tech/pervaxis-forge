<#
.SYNOPSIS
  Update an issue's card on the GitHub project board: Status, Priority (organization issue field) and Estimate.

.DESCRIPTION
  Used by AI coding agents (any tool) and by run-next-ticket.ps1, so nobody has to look up project, field or option IDs.
  Settings come from scripts/agent-loop.json. Requires the GitHub CLI (gh) signed in with the 'project' scope.
  Works in Windows PowerShell 5.1 and PowerShell 7.

.EXAMPLE
  .\scripts\agent-board.ps1 -Issue 308 -Show
  .\scripts\agent-board.ps1 -Issue 308 -Status "In progress"
  .\scripts\agent-board.ps1 -Issue 308 -Status Blocked
  .\scripts\agent-board.ps1 -Issue 308 -Priority High
  .\scripts\agent-board.ps1 -Issue 308 -Estimate 3
  .\scripts\agent-board.ps1 -Issue 308 -Size M
#>
param(
	[int]$Issue,
	[string]$Status,
	[string]$Priority,
	[string]$Size,
	[double]$Estimate = -1,
	[switch]$Show
)

$ErrorActionPreference = 'Stop'

function Get-AgentLoopConfig {
	$path = Join-Path $PSScriptRoot 'agent-loop.json'
	Get-Content -Raw -Path $path | ConvertFrom-Json
}

# Runs gh and returns its standard output. Throws when gh fails.
function Invoke-Gh([string[]]$GhArgs) {
	$out = & gh @GhArgs
	if ($LASTEXITCODE -ne 0) { throw "gh $($GhArgs[0]) $($GhArgs[1]) failed (exit $LASTEXITCODE)" }
	($out | Out-String)
}

# GraphQL call. Every value goes in as a variable, so the query text never contains double quotes
# (Windows PowerShell 5.1 does not pass embedded double quotes to native programs reliably).
function Invoke-Gql([string]$Query, [hashtable]$Vars = @{}) {
	$ghArgs = @('api', 'graphql', '-f', "query=$Query")
	foreach ($key in $Vars.Keys) {
		$value = $Vars[$key]
		if ($null -eq $value) { continue }
		if ($value -is [int] -or $value -is [double]) { $ghArgs += @('-F', "$key=$value") }
		else { $ghArgs += @('-f', "$key=$value") }
	}
	$result = (Invoke-Gh $ghArgs) | ConvertFrom-Json
	if ($result.errors) { throw "GraphQL error: $($result.errors[0].message)" }
	$result.data
}

$script:BoardContext = $null

function Get-BoardContext {
	if ($script:BoardContext) { return $script:BoardContext }
	$cfg = Get-AgentLoopConfig
	$q = 'query($o:String!,$n:Int!){ organization(login:$o){ issueFields(first:50){ nodes{ ... on IssueFieldSingleSelect{ id name options{ id name } } } } projectV2(number:$n){ id fields(first:50){ nodes{ ... on ProjectV2FieldCommon{ id name dataType } ... on ProjectV2SingleSelectField{ options{ id name } } } } } } }'
	$data = Invoke-Gql $q @{ o = $cfg.owner; n = [int]$cfg.project }
	$fields = $data.organization.projectV2.fields.nodes
	$script:BoardContext = [pscustomobject]@{
		Config        = $cfg
		ProjectId     = $data.organization.projectV2.id
		StatusField   = $fields | Where-Object { $_.name -eq 'Status' } | Select-Object -First 1
		SizeField     = $fields | Where-Object { $_.name -eq 'Size' } | Select-Object -First 1
		EstimateField = $fields | Where-Object { $_.name -eq 'Estimate' } | Select-Object -First 1
		PriorityField = $data.organization.issueFields.nodes | Where-Object { $_.name -eq 'Priority' } | Select-Object -First 1
	}
	$script:BoardContext
}

function Get-IssuePriorityName($IssueNode) {
	$value = $IssueNode.issueFieldValues.nodes | Where-Object { $_.field -and $_.field.name -eq 'Priority' } | Select-Object -First 1
	if ($value) { $value.name } else { $null }
}

# Issue details plus its card on this board. Adds the issue to the board if it is not there yet.
function Get-IssueCard([int]$Number) {
	$ctx = Get-BoardContext
	$q = 'query($o:String!,$r:String!,$i:Int!,$s:String!){ repository(owner:$o,name:$r){ issue(number:$i){ id number title state assignees(first:10){ nodes{ login } } labels(first:30){ nodes{ name } } issueFieldValues(first:20){ nodes{ ... on IssueFieldSingleSelectValue{ name field{ ... on IssueFieldSingleSelect{ name } } } } } projectItems(first:20){ nodes{ id project{ number } fieldValueByName(name:$s){ ... on ProjectV2ItemFieldSingleSelectValue{ name } } } } } } }'
	$data = Invoke-Gql $q @{ o = $ctx.Config.owner; r = $ctx.Config.repo; i = $Number; s = 'Status' }
	$node = $data.repository.issue
	if (-not $node) { throw "Issue #$Number not found in $($ctx.Config.owner)/$($ctx.Config.repo)" }
	$item = $node.projectItems.nodes | Where-Object { $_.project.number -eq [int]$ctx.Config.project } | Select-Object -First 1
	$itemId = $null; $status = $null
	if ($item) {
		$itemId = $item.id
		if ($item.fieldValueByName) { $status = $item.fieldValueByName.name }
	}
	else {
		$add = 'mutation($p:ID!,$c:ID!){ addProjectV2ItemById(input:{projectId:$p,contentId:$c}){ item{ id } } }'
		$itemId = (Invoke-Gql $add @{ p = $ctx.ProjectId; c = $node.id }).addProjectV2ItemById.item.id
	}
	[pscustomobject]@{
		Number    = $node.number
		Title     = $node.title
		State     = $node.state
		IssueId   = $node.id
		ItemId    = $itemId
		Status    = $status
		Priority  = Get-IssuePriorityName $node
		Assignees = @($node.assignees.nodes | ForEach-Object { $_.login })
		Labels    = @($node.labels.nodes | ForEach-Object { $_.name })
	}
}

function Find-Option($Field, [string]$Name, [string]$What) {
	$option = $Field.options | Where-Object { $_.name -eq $Name } | Select-Object -First 1
	if (-not $option) {
		$valid = ($Field.options | ForEach-Object { $_.name }) -join ', '
		throw "Unknown $What '$Name'. Valid values: $valid"
	}
	$option
}

function Set-IssueBoardOption([int]$Number, $Field, [string]$FieldName, [string]$Name) {
	if (-not $Field) { throw "The board has no '$FieldName' field" }
	$ctx = Get-BoardContext
	$option = Find-Option $Field $Name $FieldName
	$card = Get-IssueCard $Number
	$m = 'mutation($p:ID!,$i:ID!,$f:ID!,$v:String!){ updateProjectV2ItemFieldValue(input:{projectId:$p,itemId:$i,fieldId:$f,value:{singleSelectOptionId:$v}}){ projectV2Item{ id } } }'
	$null = Invoke-Gql $m @{ p = $ctx.ProjectId; i = $card.ItemId; f = $Field.id; v = $option.id }
	Write-Host "#$Number $FieldName -> $($option.name)"
}

function Set-IssueStatus([int]$Number, [string]$Name) {
	Set-IssueBoardOption $Number (Get-BoardContext).StatusField 'Status' $Name
}

function Set-IssueSize([int]$Number, [string]$Name) {
	Set-IssueBoardOption $Number (Get-BoardContext).SizeField 'Size' $Name
}

function Set-IssuePriority([int]$Number, [string]$Name) {
	$ctx = Get-BoardContext
	if (-not $ctx.PriorityField) { throw "The organization has no 'Priority' issue field" }
	$option = Find-Option $ctx.PriorityField $Name 'Priority'
	$card = Get-IssueCard $Number
	$m = 'mutation($i:ID!,$f:ID!,$v:ID!){ setIssueFieldValue(input:{issueId:$i,issueFields:[{fieldId:$f,singleSelectOptionId:$v}]}){ clientMutationId } }'
	$null = Invoke-Gql $m @{ i = $card.IssueId; f = $ctx.PriorityField.id; v = $option.id }
	Write-Host "#$Number Priority -> $($option.name)"
}

function Set-IssueEstimate([int]$Number, [double]$Value) {
	$ctx = Get-BoardContext
	if (-not $ctx.EstimateField) { throw "The board has no 'Estimate' field" }
	$card = Get-IssueCard $Number
	$m = 'mutation($p:ID!,$i:ID!,$f:ID!,$v:Float!){ updateProjectV2ItemFieldValue(input:{projectId:$p,itemId:$i,fieldId:$f,value:{number:$v}}){ projectV2Item{ id } } }'
	$null = Invoke-Gql $m @{ p = $ctx.ProjectId; i = $card.ItemId; f = $ctx.EstimateField.id; v = [double]$Value }
	Write-Host "#$Number Estimate -> $Value"
}

# Ready, open issues of this repository on the board, best first.
function Get-ReadyQueue([string]$Me) {
	$ctx = Get-BoardContext
	$cfg = $ctx.Config
	$q = 'query($o:String!,$n:Int!,$s:String!,$c:String){ organization(login:$o){ projectV2(number:$n){ items(first:100,after:$c){ pageInfo{ hasNextPage endCursor } nodes{ fieldValueByName(name:$s){ ... on ProjectV2ItemFieldSingleSelectValue{ name } } content{ ... on Issue{ number title state createdAt repository{ name owner{ login } } assignees(first:10){ nodes{ login } } labels(first:30){ nodes{ name } } issueFieldValues(first:20){ nodes{ ... on IssueFieldSingleSelectValue{ name field{ ... on IssueFieldSingleSelect{ name } } } } } } } } } } } }'
	$cursor = $null
	$items = @()
	do {
		$page = (Invoke-Gql $q @{ o = $cfg.owner; n = [int]$cfg.project; s = 'Status'; c = $cursor }).organization.projectV2.items
		$items += $page.nodes
		$cursor = $page.pageInfo.endCursor
	} while ($page.pageInfo.hasNextPage)

	$order = @($cfg.priorityOrder)
	$queue = foreach ($it in $items) {
		$issue = $it.content
		if (-not $issue -or -not $issue.number) { continue }
		if (-not $it.fieldValueByName -or $it.fieldValueByName.name -ne 'Ready') { continue }
		if ($issue.state -ne 'OPEN') { continue }
		if ($issue.repository.name -ne $cfg.repo -or $issue.repository.owner.login -ne $cfg.owner) { continue }
		$assignees = @($issue.assignees.nodes | ForEach-Object { $_.login })
		if ($assignees.Count -gt 0 -and -not ($assignees -contains $Me)) { continue }
		$labels = @($issue.labels.nodes | ForEach-Object { $_.name })
		if (@($labels | Where-Object { $cfg.skipLabels -contains $_ }).Count -gt 0) { continue }
		$priority = Get-IssuePriorityName $issue
		$rank = [array]::IndexOf($order, $priority)
		if ($rank -lt 0) { $rank = 99 }
		[pscustomobject]@{
			Number   = $issue.number
			Title    = $issue.title
			Priority = $(if ($priority) { $priority } else { '(none)' })
			Rank     = $rank
			Created  = [datetime]$issue.createdAt
		}
	}
	@($queue | Sort-Object Rank, Created)
}

# Stop here when dot-sourced by run-next-ticket.ps1 (only the functions are wanted).
if ($MyInvocation.InvocationName -eq '.') { return }

if (-not $Issue) { throw 'Pass -Issue <number>. Example: .\scripts\agent-board.ps1 -Issue 308 -Status Blocked' }
if ($Status) { Set-IssueStatus $Issue $Status }
if ($Priority) { Set-IssuePriority $Issue $Priority }
if ($Size) { Set-IssueSize $Issue $Size }
if ($Estimate -ge 0) { Set-IssueEstimate $Issue $Estimate }
if ($Show -or (-not $Status -and -not $Priority -and -not $Size -and $Estimate -lt 0)) {
	Get-IssueCard $Issue | Format-List Number, Title, State, Status, Priority, Assignees, Labels
}
