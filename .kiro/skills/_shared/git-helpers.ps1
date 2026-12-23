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
Git workflow helpers: branch creation, commits, pushes, PR operations.

.DESCRIPTION
Provides safe Git operations with validation, error handling, and preservation of unrelated changes.
Follows Forge conventions: small commits, descriptive messages, feature branches.

.NOTES
Requires: Git CLI, PowerShell 5.1+
Conventions: feature/<ISSUE>, type(scope): summary commit messages
#>

function Test-RepositoryClean {
	<#
	.SYNOPSIS
	Verify repository state is clean (no uncommitted changes unrelated to task).

	.DESCRIPTION
	Checks git status. Allows changes only if they are related to the current task
	(i.e., in feature branch). Fails if develop/main have uncommitted changes.

	.EXAMPLE
	Test-RepositoryClean
	#>
	$ErrorActionPreference = 'Stop'

	# Check if we're in a Git repo
	$status = & git status --porcelain 2>&1
	if ($LASTEXITCODE -ne 0) {
		throw "ERROR: Not in a Git repository or Git not available."
	}

	# If we're on develop or main, we should have zero changes
	$currentBranch = & git rev-parse --abbrev-ref HEAD
	if ($currentBranch -in @("develop", "main")) {
		if ($status) {
			throw "ERROR: Repository has uncommitted changes on branch '$currentBranch'.`n" +
			      "Commit, stash, or discard them before proceeding."
		}
	}

	# On feature branch, some changes are OK; we're just warning if there are many
	if ($status -and $currentBranch -like "feature/*") {
		$changeCount = ($status -split "`n").Count
		if ($changeCount -gt 50) {
			Write-Warning "Large number of uncommitted changes ($changeCount files). Ensure they're all related to your task."
		}
	}

	return $true
}

function Update-DevelopBranch {
	<#
	.SYNOPSIS
	Update develop branch from origin.

	.DESCRIPTION
	Ensures develop is up-to-date before creating feature branch.
	Does a fast-forward merge only (no merge commits).

	.EXAMPLE
	Update-DevelopBranch
	#>
	$ErrorActionPreference = 'Stop'

	Write-Host "Updating develop branch..."

	# Fetch latest
	& git fetch origin
	if ($LASTEXITCODE -ne 0) {
		throw "ERROR: Failed to fetch from origin."
	}

	# Check current branch
	$currentBranch = & git rev-parse --abbrev-ref HEAD

	# Switch to develop if not already there
	if ($currentBranch -ne "develop") {
		Write-Host "Switching to develop branch..."
		& git switch develop
		if ($LASTEXITCODE -ne 0) {
			throw "ERROR: Failed to switch to develop branch."
		}
	}

	# Pull (fast-forward only)
	& git pull origin develop --ff-only
	if ($LASTEXITCODE -ne 0) {
		throw "ERROR: Failed to pull develop. Repository may have diverged from origin.`n" +
		      "Resolve merge conflicts manually, then try again."
	}

	Write-Host "✓ develop branch is up-to-date."
	return $true
}

function New-FeatureBranch {
	<#
	.SYNOPSIS
	Create a new feature branch from develop.

	.PARAMETER IssueNumber
	GitHub issue number. Branch will be named 'feature/<ISSUE>'.

	.EXAMPLE
	New-FeatureBranch -IssueNumber 455
	#>
	param(
		[Parameter(Mandatory)]
		[int]$IssueNumber
	)

	$ErrorActionPreference = 'Stop'

	$branchName = "feature/$IssueNumber"

	Write-Host "Creating feature branch: $branchName"

	# Check if branch already exists locally
	$existingBranch = & git branch --list $branchName
	if ($existingBranch) {
		Write-Warning "Branch '$branchName' already exists locally. Switching to it."
		& git switch $branchName
		if ($LASTEXITCODE -ne 0) {
			throw "ERROR: Failed to switch to existing branch '$branchName'."
		}
		return $branchName
	}

	# Create new branch from develop
	& git switch -c $branchName develop
	if ($LASTEXITCODE -ne 0) {
		throw "ERROR: Failed to create branch '$branchName' from develop."
	}

	Write-Host "✓ Feature branch created: $branchName"
	return $branchName
}

function New-Commit {
	<#
	.SYNOPSIS
	Create a commit with structured message: type(scope): summary

	.PARAMETER Type
	Commit type: feat, fix, test, docs, refactor, chore, ci, perf

	.PARAMETER Scope
	Affected area: api, launchpad, infra, skills, etc.

	.PARAMETER Summary
	Commit message (lowercase, no period).

	.PARAMETER Files
	Files to stage (optional; stages all if omitted).

	.EXAMPLE
	New-Commit -Type "feat" -Scope "skills" -Summary "implement shared infrastructure helpers" -Files @("*.ps1", ".kiro/ticket-*.json")
	#>
	param(
		[Parameter(Mandatory)]
		[ValidateSet("feat", "fix", "test", "docs", "refactor", "chore", "ci", "perf")]
		[string]$Type,

		[Parameter(Mandatory)]
		[string]$Scope,

		[Parameter(Mandatory)]
		[string]$Summary,

		[string[]]$Files
	)

	$ErrorActionPreference = 'Stop'

	# Validate summary (lowercase, no period)
	if ($Summary -match '\.\.?$' -or $Summary -match '[A-Z]') {
		Write-Warning "Summary should be lowercase with no period. Proceeding anyway."
	}

	$message = "$Type($scope): $Summary"

	# Stage files
	if ($Files) {
		Write-Host "Staging files: $($Files -join ', ')"
		foreach ($file in $Files) {
			& git add $file
			if ($LASTEXITCODE -ne 0) {
				throw "ERROR: Failed to stage '$file'."
			}
		}
	}

	# Check if there are staged changes
	$staged = & git diff --cached --stat
	if (-not $staged) {
		throw "ERROR: No staged changes. Stage files with 'git add' before committing."
	}

	# Create commit
	Write-Host "Creating commit: $message"
	& git commit -m $message
	if ($LASTEXITCODE -ne 0) {
		throw "ERROR: Failed to create commit."
	}

	Write-Host "✓ Commit created: $message"
	return $message
}

function Push-FeatureBranch {
	<#
	.SYNOPSIS
	Push feature branch to origin with upstream tracking.

	.PARAMETER BranchName
	Branch name (optional; uses current branch if omitted).

	.PARAMETER Force
	Force push (use with caution; default: false).

	.EXAMPLE
	Push-FeatureBranch
	#>
	param(
		[string]$BranchName,

		[switch]$Force
	)

	$ErrorActionPreference = 'Stop'

	# Get current branch if not specified
	if (-not $BranchName) {
		$BranchName = & git rev-parse --abbrev-ref HEAD
	}

	Write-Host "Pushing branch '$BranchName' to origin..."

	$pushArgs = @("push", "-u", "origin", $BranchName)
	if ($Force) {
		Write-Warning "Using force push. Ensure no one else is using this branch."
		$pushArgs += "--force"
	}

	& git @pushArgs
	if ($LASTEXITCODE -ne 0) {
		throw "ERROR: Failed to push branch '$BranchName'."
	}

	Write-Host "✓ Branch pushed: $BranchName"
	return $BranchName
}

function Get-ChangedFiles {
	<#
	.SYNOPSIS
	Get list of files changed since develop.

	.PARAMETER Relative
	Return relative paths (default: true).

	.EXAMPLE
	$files = Get-ChangedFiles
	#>
	param(
		[bool]$Relative = $true
	)

	$ErrorActionPreference = 'Stop'

	# Get diff against develop
	$files = & git diff --name-only origin/develop...HEAD

	if ($Relative) {
		return $files
	}
	else {
		$repoRoot = & git rev-parse --show-toplevel
		return $files | ForEach-Object { Join-Path $repoRoot $_ }
	}
}

function Get-CurrentBranch {
	<#
	.SYNOPSIS
	Get current branch name.

	.EXAMPLE
	$branch = Get-CurrentBranch
	#>
	$branch = & git rev-parse --abbrev-ref HEAD
	return $branch
}

function Test-IssueNumberInBranch {
	<#
	.SYNOPSIS
	Verify that the current branch contains issue number.

	.PARAMETER IssueNumber
	Expected issue number.

	.EXAMPLE
	Test-IssueNumberInBranch -IssueNumber 455  # Returns $true if on feature/455
	#>
	param(
		[Parameter(Mandatory)]
		[int]$IssueNumber
	)

	$currentBranch = Get-CurrentBranch
	return $currentBranch -eq "feature/$IssueNumber"
}

# Export public functions
Export-ModuleMember -Function @(
	'Test-RepositoryClean',
	'Update-DevelopBranch',
	'New-FeatureBranch',
	'New-Commit',
	'Push-FeatureBranch',
	'Get-ChangedFiles',
	'Get-CurrentBranch',
	'Test-IssueNumberInBranch'
)
