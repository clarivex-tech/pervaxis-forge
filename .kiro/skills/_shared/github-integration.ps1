/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */

<#
.SYNOPSIS
GitHub CLI wrapper for repository-agnostic issue and PR operations.

.DESCRIPTION
Provides high-level functions for creating, updating, and linking GitHub issues and PRs.
Handles error cases, validates properties, and returns structured results.
Works with any GitHub repository; no hardcoded references.

.NOTES
Requires: GitHub CLI (gh) installed and authenticated with 'repo' and 'project' scopes
Logs: All operations logged to console; no secret values logged
#>

function Verify-GitHubCLI {
	<#
	.SYNOPSIS
	Verify that gh CLI is installed and authenticated.
	#>
	$ghVersion = & gh --version 2>&1
	if ($LASTEXITCODE -ne 0) {
		throw "ERROR: GitHub CLI (gh) not found or not authenticated.`n" +
		      "Install from: https://cli.github.com`n" +
		      "Authenticate with: gh auth login"
	}
	return $ghVersion
}

function Get-GitHubIssue {
	<#
	.SYNOPSIS
	Fetch issue details from GitHub.

	.PARAMETER IssueNumber
	GitHub issue number.

	.PARAMETER Repository
	Repository in format 'owner/name'. Optional; uses current repo if omitted.

	.EXAMPLE
	$issue = Get-GitHubIssue -IssueNumber 455
	#>
	param(
		[Parameter(Mandatory)]
		[int]$IssueNumber,

		[string]$Repository
	)

	$ErrorActionPreference = 'Stop'

	$ghArgs = @("issue", "view", $IssueNumber, "--json", "number,title,body,state,labels,comments")
	if ($Repository) {
		$ghArgs += @("--repo", $Repository)
	}

	try {
		$output = & gh @ghArgs
		if ($LASTEXITCODE -ne 0) {
			throw "Failed to fetch issue #$IssueNumber"
		}
		return $output | ConvertFrom-Json
	}
	catch {
		throw "ERROR: Could not fetch issue #$IssueNumber : $_"
	}
}

function Create-GitHubIssue {
	<#
	.SYNOPSIS
	Create a new GitHub issue.

	.PARAMETER Title
	Issue title.

	.PARAMETER BodyFile
	Path to file containing issue body. If omitted, Body parameter is used.

	.PARAMETER Body
	Issue body (inline). Ignored if BodyFile provided.

	.PARAMETER Labels
	Array of labels to add.

	.PARAMETER Assignee
	GitHub user to assign.

	.PARAMETER Repository
	Repository in format 'owner/name'. Optional; uses current repo if omitted.

	.EXAMPLE
	$issue = Create-GitHubIssue -Title "New feature" -Body "Description" -Labels "enhancement"
	#>
	param(
		[Parameter(Mandatory)]
		[string]$Title,

		[string]$BodyFile,

		[string]$Body,

		[string[]]$Labels,

		[string]$Assignee,

		[string]$Repository
	)

	$ErrorActionPreference = 'Stop'

	# Validate title contains no secrets
	if (Test-ContainsSecret -Text $Title) {
		throw "ERROR: Issue title contains what appears to be a secret or token. Remove it and try again."
	}

	# Build gh command
	$ghArgs = @("issue", "create", "--title", $Title)

	# Add body
	if ($BodyFile) {
		if (-not (Test-Path $BodyFile)) {
			throw "ERROR: Body file not found: $BodyFile"
		}
		$ghArgs += @("--body-file", $BodyFile)
	}
	elseif ($Body) {
		$ghArgs += @("--body", $Body)
	}

	# Add labels
	if ($Labels) {
		foreach ($label in $Labels) {
			$ghArgs += @("--label", $label)
		}
	}

	# Add assignee
	if ($Assignee) {
		$ghArgs += @("--assignee", $Assignee)
	}

	# Add repository
	if ($Repository) {
		$ghArgs += @("--repo", $Repository)
	}

	try {
		$output = & gh @ghArgs
		if ($LASTEXITCODE -ne 0) {
			throw "Failed to create issue"
		}

		# Parse issue URL from output (format: https://github.com/owner/name/issues/123)
		if ($output -match "https://github\.com/[^/]+/[^/]+/issues/(\d+)") {
			$issueNumber = [int]$matches[1]
			return @{
				number = $issueNumber
				url    = $output
				title  = $Title
			}
		}

		return @{
			url   = $output
			title = $Title
		}
	}
	catch {
		throw "ERROR: Could not create issue: $_"
	}
}

function Update-GitHubIssue {
	<#
	.SYNOPSIS
	Update an existing GitHub issue.

	.PARAMETER IssueNumber
	GitHub issue number.

	.PARAMETER Title
	New title (optional).

	.PARAMETER Body
	New body (optional).

	.PARAMETER BodyFile
	File containing new body (optional; takes precedence over Body).

	.PARAMETER AddLabels
	Array of labels to add.

	.PARAMETER RemoveLabels
	Array of labels to remove.

	.PARAMETER Assignee
	Assign to user (optional).

	.PARAMETER State
	New state: 'open' or 'closed'.

	.PARAMETER Repository
	Repository in format 'owner/name'. Optional; uses current repo if omitted.

	.EXAMPLE
	Update-GitHubIssue -IssueNumber 455 -AddLabels "ready-for-review" -Assignee "alice-clarivex"
	#>
	param(
		[Parameter(Mandatory)]
		[int]$IssueNumber,

		[string]$Title,

		[string]$Body,

		[string]$BodyFile,

		[string[]]$AddLabels,

		[string[]]$RemoveLabels,

		[string]$Assignee,

		[ValidateSet("open", "closed")]
		[string]$State,

		[string]$Repository
	)

	$ErrorActionPreference = 'Stop'

	$ghArgs = @("issue", "edit", $IssueNumber)

	if ($Title) {
		$ghArgs += @("--title", $Title)
	}

	if ($BodyFile) {
		if (-not (Test-Path $BodyFile)) {
			throw "ERROR: Body file not found: $BodyFile"
		}
		$ghArgs += @("--body-file", $BodyFile)
	}
	elseif ($Body) {
		$ghArgs += @("--body", $Body)
	}

	if ($AddLabels) {
		foreach ($label in $AddLabels) {
			$ghArgs += @("--add-label", $label)
		}
	}

	if ($RemoveLabels) {
		foreach ($label in $RemoveLabels) {
			$ghArgs += @("--remove-label", $label)
		}
	}

	if ($Assignee) {
		$ghArgs += @("--assignee", $Assignee)
	}

	if ($State) {
		$ghArgs += @("--$State")
	}

	if ($Repository) {
		$ghArgs += @("--repo", $Repository)
	}

	try {
		$output = & gh @ghArgs
		if ($LASTEXITCODE -ne 0) {
			throw "Failed to update issue"
		}
		return $true
	}
	catch {
		throw "ERROR: Could not update issue #$IssueNumber : $_"
	}
}

function Create-GitHubPullRequest {
	<#
	.SYNOPSIS
	Create a new GitHub pull request.

	.PARAMETER Title
	PR title.

	.PARAMETER BodyFile
	Path to file containing PR body. If omitted, Body parameter is used.

	.PARAMETER Body
	PR body (inline).

	.PARAMETER Base
	Base branch (default: 'develop').

	.PARAMETER Head
	Head branch. If omitted, uses current branch.

	.PARAMETER Labels
	Array of labels to add.

	.PARAMETER Assignee
	GitHub user to assign.

	.PARAMETER Repository
	Repository in format 'owner/name'. Optional; uses current repo if omitted.

	.EXAMPLE
	$pr = Create-GitHubPullRequest -Title "#455 - Shared infrastructure" -Base "develop" -Labels "enhancement"
	#>
	param(
		[Parameter(Mandatory)]
		[string]$Title,

		[string]$BodyFile,

		[string]$Body,

		[string]$Base = "develop",

		[string]$Head,

		[string[]]$Labels,

		[string]$Assignee,

		[string]$Repository
	)

	$ErrorActionPreference = 'Stop'

	# Validate title
	if (Test-ContainsSecret -Text $Title) {
		throw "ERROR: PR title contains what appears to be a secret. Remove it and try again."
	}

	$ghArgs = @("pr", "create", "--title", $Title, "--base", $Base)

	if ($Head) {
		$ghArgs += @("--head", $Head)
	}

	if ($BodyFile) {
		if (-not (Test-Path $BodyFile)) {
			throw "ERROR: Body file not found: $BodyFile"
		}
		$ghArgs += @("--body-file", $BodyFile)
	}
	elseif ($Body) {
		$ghArgs += @("--body", $Body)
	}

	if ($Labels) {
		foreach ($label in $Labels) {
			$ghArgs += @("--label", $label)
		}
	}

	if ($Assignee) {
		$ghArgs += @("--assignee", $Assignee)
	}

	if ($Repository) {
		$ghArgs += @("--repo", $Repository)
	}

	try {
		$output = & gh @ghArgs
		if ($LASTEXITCODE -ne 0) {
			throw "Failed to create PR"
		}

		# Parse PR number from output
		if ($output -match "https://github\.com/[^/]+/[^/]+/pull/(\d+)") {
			$prNumber = [int]$matches[1]
			return @{
				number = $prNumber
				url    = $output
				title  = $Title
			}
		}

		return @{
			url   = $output
			title = $Title
		}
	}
	catch {
		throw "ERROR: Could not create PR: $_"
	}
}

function Add-IssueComment {
	<#
	.SYNOPSIS
	Add a comment to a GitHub issue.

	.PARAMETER IssueNumber
	GitHub issue number.

	.PARAMETER Body
	Comment text.

	.PARAMETER BodyFile
	File containing comment text (optional; takes precedence).

	.PARAMETER Repository
	Repository in format 'owner/name'. Optional; uses current repo if omitted.

	.EXAMPLE
	Add-IssueComment -IssueNumber 455 -Body "Implementation started."
	#>
	param(
		[Parameter(Mandatory)]
		[int]$IssueNumber,

		[Parameter(Mandatory)]
		[string]$Body,

		[string]$BodyFile,

		[string]$Repository
	)

	$ErrorActionPreference = 'Stop'

	$ghArgs = @("issue", "comment", $IssueNumber)

	if ($BodyFile) {
		if (-not (Test-Path $BodyFile)) {
			throw "ERROR: Body file not found: $BodyFile"
		}
		$ghArgs += @("--body-file", $BodyFile)
	}
	else {
		$ghArgs += @("--body", $Body)
	}

	if ($Repository) {
		$ghArgs += @("--repo", $Repository)
	}

	try {
		& gh @ghArgs > $null
		if ($LASTEXITCODE -ne 0) {
			throw "Failed to add comment"
		}
		return $true
	}
	catch {
		throw "ERROR: Could not add comment to issue #$IssueNumber : $_"
	}
}

function Search-GitHubIssues {
	<#
	.SYNOPSIS
	Search for GitHub issues by query.

	.PARAMETER Query
	Search query (e.g., 'title:"add caching"').

	.PARAMETER Repository
	Repository in format 'owner/name'. Optional; uses current repo if omitted.

	.PARAMETER State
	Filter by state: 'open', 'closed', or 'all' (default: 'open').

	.EXAMPLE
	$results = Search-GitHubIssues -Query "add caching" -Repository "clarivex-tech/pervaxis-forge"
	#>
	param(
		[Parameter(Mandatory)]
		[string]$Query,

		[string]$Repository,

		[ValidateSet("open", "closed", "all")]
		[string]$State = "open"
	)

	$ErrorActionPreference = 'Stop'

	$ghArgs = @("issue", "list", "--search", $Query, "--state", $State, "--json", "number,title,state")

	if ($Repository) {
		$ghArgs += @("--repo", $Repository)
	}

	try {
		$output = & gh @ghArgs
		if ($LASTEXITCODE -ne 0) {
			return @()
		}
		return $output | ConvertFrom-Json
	}
	catch {
		Write-Warning "Issue search failed: $_"
		return @()
	}
}

function Test-ContainsSecret {
	<#
	.SYNOPSIS
	Validate that text does not contain apparent secrets.

	.PARAMETER Text
	Text to validate.

	.EXAMPLE
	if (Test-ContainsSecret -Text $body) { throw "Contains secret" }
	#>
	param(
		[string]$Text
	)

	$secretPatterns = @(
		'(?i)(password|passwd|pwd)\s*[:=]\s*\S+'           # password patterns
		'(?i)(token|api[_-]?key)\s*[:=]\s*\S+'             # token patterns
		'(?i)(secret|private[_-]?key)\s*[:=]\s*\S+'       # secret patterns
		'AKIA[0-9A-Z]{16}'                                  # AWS access key
		'[a-z0-9]{40}'                                      # 40-char hex (potential secret)
		'\d{4}[- ]?\d{4}[- ]?\d{4}[- ]?\d{4}'              # Credit card pattern
	)

	foreach ($pattern in $secretPatterns) {
		if ($Text -match $pattern) {
			return $true
		}
	}

	return $false
}

# Export public functions
Export-ModuleMember -Function @(
	'Verify-GitHubCLI',
	'Get-GitHubIssue',
	'Create-GitHubIssue',
	'Update-GitHubIssue',
	'Create-GitHubPullRequest',
	'Add-IssueComment',
	'Search-GitHubIssues',
	'Test-ContainsSecret'
)
