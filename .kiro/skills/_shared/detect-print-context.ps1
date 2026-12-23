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
Detect repository context: owner, name, tech stack, build commands, Print type.

.DESCRIPTION
Auto-detects the current repository's identity and configuration from Git remote,
folder structure, and .kiro/ticket-config.json. Returns a context object with
repository info, tech stack, build/test commands, and Print type.

Works identically in Forge repo, generated Prints, or any GitHub repository.
No hardcoded references; all configuration from .kiro/ticket-config.json.

.EXAMPLE
$context = Detect-PrintContext
if ($context.IsForgeRepo) { Write-Host "In Forge repo" }
Write-Host "Repository: $($context.RepositoryName)"
Write-Host "Tech: $($context.TechStack -join ', ')"

.NOTES
Requires: Git CLI, PowerShell 5.1+, .kiro/ticket-config.json in repo root
#>

function Detect-PrintContext {
	[CmdletBinding()]
	param()

	$ErrorActionPreference = 'Stop'

	# Verify we're in a Git repository
	$gitDir = & git rev-parse --git-dir 2>&1
	if ($LASTEXITCODE -ne 0) {
		throw "ERROR: Not in a Git repository. Run this from a repository root."
	}

	# Get repository remote URL
	$remoteUrl = & git config --get remote.origin.url
	if ($LASTEXITCODE -ne 0) {
		throw "ERROR: No remote origin configured. This helper requires a GitHub repository."
	}

	# Parse remote URL to extract owner and name
	# Handle both HTTPS and SSH URLs
	$owner, $repoName = Parse-GitHubRemote -RemoteUrl $remoteUrl
	if (-not $owner -or -not $repoName) {
		throw "ERROR: Could not parse repository owner and name from remote: $remoteUrl"
	}

	# Load ticket configuration
	$ticketConfigPath = Join-Path (Get-GitRepositoryRoot) ".kiro" "ticket-config.json"
	if (-not (Test-Path $ticketConfigPath)) {
		throw "ERROR: .kiro/ticket-config.json not found at $ticketConfigPath"
	}

	$ticketConfig = Get-Content -Path $ticketConfigPath -Raw | ConvertFrom-Json
	if (-not $ticketConfig) {
		throw "ERROR: Failed to parse .kiro/ticket-config.json"
	}

	# Load ticket properties schema
	$propertiesPath = Join-Path (Get-GitRepositoryRoot) ".kiro" "ticket-properties.json"
	if (-not (Test-Path $propertiesPath)) {
		throw "ERROR: .kiro/ticket-properties.json not found at $propertiesPath"
	}

	$properties = Get-Content -Path $propertiesPath -Raw | ConvertFrom-Json
	if (-not $properties) {
		throw "ERROR: Failed to parse .kiro/ticket-properties.json"
	}

	# Detect tech stack from folder presence
	$techStack = Detect-TechStack

	# Detect Print type (api, ui, infra, token, etc.)
	$printType = Detect-PrintType -TechStack $techStack -RepositoryName $repoName

	# Get build commands for affected folders
	$buildCommands = Get-BuildCommands -PrintType $printType -TicketConfig $ticketConfig

	# Determine if this is the Forge repo
	$isForgeRepo = ($owner -eq "clarivex-tech" -and $repoName -eq "pervaxis-forge")

	# Build context object
	$context = @{
		RepositoryOwner        = $owner
		RepositoryName         = $repoName
		RepositoryUrl          = $remoteUrl
		IsForgeRepo            = $isForgeRepo
		TechStack              = $techStack
		PrintType              = $printType
		BuildCommands          = $buildCommands
		TicketConfigPath       = $ticketConfigPath
		PropertiesPath         = $propertiesPath
		RepositoryRoot         = Get-GitRepositoryRoot
		ConfigObject           = $ticketConfig
		PropertiesObject       = $properties
		DetectedAt             = Get-Date -Format "o"
	}

	return $context
}

function Parse-GitHubRemote {
	param(
		[string]$RemoteUrl
	)

	# Handle HTTPS: https://github.com/clarivex-tech/pervaxis-forge.git
	if ($RemoteUrl -match 'https://github\.com/([^/]+)/([^/]+?)(?:\.git)?$') {
		return $matches[1], $matches[2]
	}

	# Handle SSH: git@github.com:clarivex-tech/pervaxis-forge.git
	if ($RemoteUrl -match 'git@github\.com:([^/]+)/([^/]+?)(?:\.git)?$') {
		return $matches[1], $matches[2]
	}

	# Handle SSH with colon at the end
	if ($RemoteUrl -match 'git@github\.com:([^/]+)/([^\.]+)\.git') {
		return $matches[1], $matches[2]
	}

	return $null, $null
}

function Get-GitRepositoryRoot {
	$root = & git rev-parse --show-toplevel 2>&1
	if ($LASTEXITCODE -eq 0) {
		return $root
	}
	return (Get-Location).Path
}

function Detect-TechStack {
	$repoRoot = Get-GitRepositoryRoot
	$stack = @()

	# Check for .NET projects
	if (Test-Path (Join-Path $repoRoot "*.sln") -PathType Leaf) {
		$stack += "dotnet"
	}
	if (Test-Path (Join-Path $repoRoot "*.csproj") -PathType Leaf -ErrorAction SilentlyContinue) {
		$stack += "dotnet"
	}
	if (Test-Path (Join-Path $repoRoot "Directory.Build.props")) {
		$stack += "dotnet"
	}

	# Check for Node.js/Angular/TypeScript projects
	if (Test-Path (Join-Path $repoRoot "package.json")) {
		$packageJson = Get-Content (Join-Path $repoRoot "package.json") -Raw | ConvertFrom-Json
		if ($packageJson.dependencies.angular -or $packageJson.devDependencies.angular) {
			$stack += "angular"
		}
		if ($packageJson.dependencies.typescript -or $packageJson.devDependencies.typescript) {
			$stack += "typescript"
		}
		if ($packageJson.devDependencies.nx) {
			$stack += "nx"
		}
		if (-not $stack.Contains("javascript")) {
			$stack += "javascript"
		}
	}

	# Check for Python projects
	if (Test-Path (Join-Path $repoRoot "requirements.txt") -or (Test-Path (Join-Path $repoRoot "setup.py"))) {
		$stack += "python"
	}

	# Check for AWS CDK (TypeScript)
	if (Test-Path (Join-Path $repoRoot "cdk.json")) {
		$stack += "cdk"
	}

	# Check for Terraform
	if (Test-Path (Join-Path $repoRoot "*.tf") -PathType Leaf) {
		$stack += "terraform"
	}

	# Remove duplicates and sort
	$stack = $stack | Select-Object -Unique | Sort-Object

	return $stack
}

function Detect-PrintType {
	param(
		[string[]]$TechStack,
		[string]$RepositoryName
	)

	# BFF: Rest API backend (.NET)
	if ($TechStack -contains "dotnet" -and ($RepositoryName -match "-bff$" -or $RepositoryName -eq "pervaxis-forge-api")) {
		return "api"
	}

	# UI: Angular frontend
	if ($TechStack -contains "angular" -and ($RepositoryName -match "-ui$" -or $RepositoryName -eq "pervaxis-forge-launchpad")) {
		return "ui"
	}

	# Infrastructure: CDK/Terraform
	if ($TechStack -contains "cdk" -or $TechStack -contains "terraform") {
		if ($RepositoryName -match "-infra$" -or $RepositoryName -eq "pervaxis-forge-infra") {
			return "infra"
		}
		if ($RepositoryName -eq "pervaxis-forge-platform") {
			return "platform"
		}
	}

	# Token handler: Python Lambda
	if ($TechStack -contains "python" -and $RepositoryName -match "token") {
		return "token"
	}

	# Forge monorepo (multiple stacks)
	if ($RepositoryName -eq "pervaxis-forge") {
		return "forge"
	}

	# Default: unknown
	return "unknown"
}

function Get-BuildCommands {
	param(
		[string]$PrintType,
		[PSObject]$TicketConfig
	)

	$buildCmds = @{}

	# Map print type to build command key(s)
	$commandKeys = switch ($PrintType) {
		"api"      { @("api") }
		"ui"       { @("launchpad") }
		"infra"    { @("infra") }
		"platform" { @("platform") }
		"token"    { @("token") }
		"forge"    { @("api", "launchpad", "infra", "platform", "token") }
		default    { @() }
	}

	foreach ($key in $commandKeys) {
		if ($TicketConfig.build.commands.$key) {
			$buildCmds[$key] = $TicketConfig.build.commands.$key
		}
	}

	return $buildCmds
}

# Export function for public use
Export-ModuleMember -Function Detect-PrintContext
