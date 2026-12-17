<#
.SYNOPSIS
    Deploys Press Infra for one domain and environment.

.DESCRIPTION
    Checks that the AWS profile belongs to the given account, runs the tests and cdk-nag checks, shows the changes and
    asks for confirmation before deploying. Changes that would replace or delete a data resource need a stronger
    confirmation (spec R8.2). Nothing is deployed when there are no changes.

.EXAMPLE
    .\scripts\deploy.ps1 -Profile loanlytic-dev -AccountId 123456789012 -Domain loanlytic -Environment dev `
        -Owner ops@clarivex.tech -CostCenter CLV-LOAN
#>
param(
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$Profile,
    [Parameter(Mandatory = $true)][ValidatePattern('^\d{12}$')][string]$AccountId,
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$Domain,
    [Parameter(Mandatory = $true)][ValidateSet('dev', 'stage', 'prod')][string]$Environment,
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$Owner,
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$CostCenter,
    [ValidateNotNullOrEmpty()][string]$Region = 'us-east-1',
    [ValidateRange(1024, 65535)][int]$LocalPort = 4201
)

$ErrorActionPreference = 'Stop'
$previousRegion = $env:AWS_REGION
$previousDefaultRegion = $env:AWS_DEFAULT_REGION
$projectRoot = Split-Path -Parent $PSScriptRoot
Push-Location $projectRoot
try {
    foreach ($command in @('node', 'npm', 'aws')) {
        if (-not (Get-Command $command -ErrorAction SilentlyContinue)) {
            throw "Required command '$command' was not found. Install it before running this script."
        }
    }
    $env:AWS_REGION = $Region
    $env:AWS_DEFAULT_REGION = $Region

    # 1. The profile must belong to the target account (spec R2.4): stop before any change if it does not.
    Write-Host "Checking AWS profile '$Profile'..."
    $callerAccount = & aws sts get-caller-identity --profile $Profile --query Account --output text
    if ($LASTEXITCODE -ne 0 -or -not $callerAccount) { throw "AWS authentication failed for profile '$Profile'." }
    $callerAccount = "$callerAccount".Trim()
    if ($callerAccount -ne $AccountId) {
        throw "Profile '$Profile' is for account $callerAccount, not $AccountId. Nothing was changed."
    }

    # 2. The account must be CDK-bootstrapped. Bootstrapping is a one-time, approved step, so it is not done here.
    & aws cloudformation describe-stacks --stack-name CDKToolkit --profile $Profile --output text *> $null
    if ($LASTEXITCODE -ne 0) {
        throw "Account $AccountId is not CDK-bootstrapped in $Region. After approval, run once:`n" +
            "  npx cdk bootstrap aws://$AccountId/$Region --profile $Profile"
    }

    # 3. Dependencies, tests and cdk-nag checks.
    if (-not (Test-Path 'node_modules')) {
        Write-Host 'Installing dependencies...'
        & npm ci
        if ($LASTEXITCODE -ne 0) { throw 'Dependency installation failed.' }
    }
    & npm test
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed. Nothing was deployed.' }

    $context = @(
        '-c', "account=$AccountId", '-c', "region=$Region", '-c', "domain=$Domain",
        '-c', "environment=$Environment", '-c', "owner=$Owner", '-c', "costCenter=$CostCenter",
        '-c', "localPort=$LocalPort"
    )

    # 4. Show the changes.
    Write-Host "`nProposed changes for $Domain ($Environment) in account $AccountId, ${Region}:"
    & npx --no-install cdk diff @context --profile $Profile 2>&1 | Tee-Object -Variable diffOutput
    if ($LASTEXITCODE -ne 0) { throw 'cdk diff failed. Nothing was deployed.' }
    New-Item -ItemType Directory -Force -Path 'outputs' | Out-Null
    $diffFile = "outputs\$Domain-$Environment.diff.txt"
    $planFile = "outputs\$Domain-$Environment.plan.json"
    ($diffOutput | ForEach-Object { "$_" }) -join "`n" | Set-Content -Path $diffFile -Encoding utf8

    # The same check the GitHub workflow uses (lib/plan/plan-check.ts), so both apply one rule.
    & node dist/bin/plan-check.js $diffFile $planFile
    if ($LASTEXITCODE -ne 0) { throw 'Could not read the cdk diff output. Nothing was deployed.' }
    $plan = Get-Content -Raw -Path $planFile | ConvertFrom-Json

    if (-not $plan.hasChanges) {
        Write-Host "`nNo changes. Nothing to deploy."
        return
    }

    # 5. Confirm. Replacing or deleting a data resource needs a stronger confirmation (spec R8.2).
    if ($plan.dataRisk) {
        $expected = "REPLACE $Domain-$Environment"
        Write-Warning 'These changes may replace or delete a data resource. Its data could be lost.'
        $confirmation = Read-Host "Type '$expected' to continue (anything else cancels)"
    }
    else {
        $expected = 'DEPLOY'
        $confirmation = Read-Host "Type DEPLOY to apply these changes (anything else cancels)"
    }
    if ($confirmation -cne $expected) {
        Write-Host 'Cancelled. Nothing was deployed.'
        return
    }

    # 6. Deploy. Approval was given above, so CDK does not ask again.
    $outputsFile = "outputs\$Domain-$Environment.json"
    & npx --no-install cdk deploy --all @context --profile $Profile --require-approval never --outputs-file $outputsFile
    if ($LASTEXITCODE -ne 0) { throw 'cdk deploy failed. Check the CDK and CloudFormation output above.' }

    # 7. Show what Forge will read.
    $parameter = "/pervaxis/$Domain/$Environment/chat/usage-table"
    $value = & aws ssm get-parameter --name $parameter --profile $Profile --query Parameter.Value --output text
    Write-Host "`nDeployment complete."
    Write-Host "  $parameter = $value"
    Write-Host "  Stack outputs: $projectRoot\$outputsFile"
}
finally {
    $env:AWS_REGION = $previousRegion
    $env:AWS_DEFAULT_REGION = $previousDefaultRegion
    Pop-Location
}
