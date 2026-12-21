<#
.SYNOPSIS
    One-time setup in the AWS Organization's management account: the role Forge uses to create vertical accounts
    (issue #393).

.DESCRIPTION
    Run once, with an admin profile for the management account. It:
      1. Checks that the profile belongs to the Organization's management account.
      2. Deploys the stack PervaxisForge-AccountCreator (bootstrap/management-account-role.yaml): the role
         pervaxis-forge-account-creator, which only the Forge API role in the Forge account can assume, and which can
         only create accounts, read their status, list them and tag them.
    It shows what it will do and asks for confirmation before changing anything. Running it again is safe.

.EXAMPLE
    .\scripts\bootstrap-management-account.ps1 -Profile management -ForgeAccountId 123456789012
#>
param(
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$Profile,
    [Parameter(Mandatory = $true)][ValidatePattern('^\d{12}$')][string]$ForgeAccountId,
    [ValidateNotNullOrEmpty()][string]$Region = 'us-east-1'
)

$ErrorActionPreference = 'Stop'
$stackName = 'PervaxisForge-AccountCreator'
$template = Join-Path (Split-Path -Parent $PSScriptRoot) 'bootstrap\management-account-role.yaml'
$tags = @('pervaxis:managed-by=forge', 'pervaxis:stack=account-creator')

if (-not (Get-Command aws -ErrorAction SilentlyContinue)) { throw "Required command 'aws' was not found." }

# 1. The profile must be the management account: stop before any change if it is not.
$caller = & aws sts get-caller-identity --profile $Profile --query Account --output text
if ($LASTEXITCODE -ne 0 -or -not $caller) { throw "AWS authentication failed for profile '$Profile'." }
$management = & aws organizations describe-organization --profile $Profile --query 'Organization.MasterAccountId' --output text
if ($LASTEXITCODE -ne 0 -or "$caller".Trim() -ne "$management".Trim()) {
    throw "Profile '$Profile' is not the Organization's management account. Nothing was changed."
}
if ("$caller".Trim() -eq $ForgeAccountId) { throw 'The Forge account must not be the management account. Nothing was changed.' }

# 2. Show the plan and confirm.
Write-Host "`nOne-time setup in the management account (${Region}):"
Write-Host '  - Role pervaxis-forge-account-creator: create, read and tag accounts only.'
Write-Host "  - Only the Forge API role (pervaxis-forge-api-role) in the Forge account can assume it."
Write-Host "  - Stack ${stackName}, with termination protection."
$confirmation = Read-Host "`nType CREATE-ROLE to make these changes (anything else cancels)"
if ($confirmation -cne 'CREATE-ROLE') {
    Write-Host 'Cancelled. Nothing was changed.'
    return
}

# 3. Deploy.
& aws cloudformation deploy --stack-name $stackName --template-file $template --region $Region --profile $Profile `
    --capabilities CAPABILITY_NAMED_IAM --no-fail-on-empty-changeset `
    --parameter-overrides "ForgeAccountId=$ForgeAccountId" --tags @tags
if ($LASTEXITCODE -ne 0) { throw "Deploying $stackName failed. Check the CloudFormation events in the console." }

& aws cloudformation update-termination-protection --enable-termination-protection --stack-name $stackName `
    --region $Region --profile $Profile --output text *> $null
if ($LASTEXITCODE -ne 0) { Write-Warning "Could not turn on termination protection for $stackName." }

Write-Host "`nSetup complete. Forge can now create vertical accounts in this Organization."
