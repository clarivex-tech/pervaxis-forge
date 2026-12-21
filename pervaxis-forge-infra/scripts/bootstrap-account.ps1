<#
.SYNOPSIS
    One-time setup of an AWS account for Press Infra deploys from the Launchpad wizard (spec 3.8, decision D4).

.DESCRIPTION
    Run once per account, with an admin profile for that account. It:
      1. Checks that the profile belongs to the given account.
      2. CDK-bootstraps the account and region, if it is not bootstrapped yet.
      3. Deploys the stack PressInfra-Access (bootstrap/github-deploy-role.yaml): the GitHub sign-in provider and the
         role pervaxis-press-infra-deploy, which only the press-infra-deploy workflow in the GitHub environment
         press-infra-<Environment> can use.
    It shows what it will do and asks for confirmation before changing anything. Running it again is safe.

.EXAMPLE
    .\scripts\bootstrap-account.ps1 -Profile loanlytic-dev -AccountId 123456789012 -Domain loanlytic -Environment dev `
        -Owner ops@clarivex.tech -CostCenter CLV-LOAN
#>
param(
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$Profile,
    [Parameter(Mandatory = $true)][ValidatePattern('^\d{12}$')][string]$AccountId,
    [Parameter(Mandatory = $true)][ValidatePattern('^[a-z][a-z0-9-]{1,28}[a-z0-9]$')][string]$Domain,
    [Parameter(Mandatory = $true)][ValidateSet('dev', 'stage', 'prod')][string]$Environment,
    [Parameter(Mandatory = $true)][ValidateNotNullOrEmpty()][string]$Owner,
    [Parameter(Mandatory = $true)][ValidatePattern('^[A-Za-z0-9][A-Za-z0-9_-]{0,31}$')][string]$CostCenter,
    [ValidateNotNullOrEmpty()][string]$Region = 'us-east-1',
    [ValidateNotNullOrEmpty()][string]$GitHubOwner = 'clarivex-tech',
    [ValidateNotNullOrEmpty()][string]$GitHubRepository = 'pervaxis-forge',
    # For the account-bootstrap workflow (issue #395): BOOTSTRAP here replaces the typed confirmation.
    [string]$Confirmation
)

$ErrorActionPreference = 'Stop'
$stackName = 'PressInfra-Access'
$providerHost = 'token.actions.githubusercontent.com'
$projectRoot = Split-Path -Parent $PSScriptRoot
$template = Join-Path (Join-Path $projectRoot 'bootstrap') 'github-deploy-role.yaml'
$tags = @(
    "pervaxis:domain=$Domain", "pervaxis:environment=$Environment", "pervaxis:owner=$Owner",
    "pervaxis:cost-center=$CostCenter", 'pervaxis:managed-by=press-infra', 'pervaxis:stack=access',
    'pervaxis:contract-version=1'
)

Push-Location $projectRoot
try {
    foreach ($command in @('node', 'npm', 'aws')) {
        if (-not (Get-Command $command -ErrorAction SilentlyContinue)) {
            throw "Required command '$command' was not found. Install it before running this script."
        }
    }

    # 1. The profile must belong to the target account: stop before any change if it does not.
    Write-Host "Checking AWS profile '$Profile'..."
    $callerAccount = & aws sts get-caller-identity --profile $Profile --query Account --output text
    if ($LASTEXITCODE -ne 0 -or -not $callerAccount) { throw "AWS authentication failed for profile '$Profile'." }
    if ("$callerAccount".Trim() -ne $AccountId) {
        throw "Profile '$Profile' is for account $("$callerAccount".Trim()), not $AccountId. Nothing was changed."
    }

    # 2. What exists already.
    # "Stack does not exist" is expected in a new account; Windows PowerShell 5 would otherwise stop on its stderr.
    $ErrorActionPreference = 'Continue'
    & aws cloudformation describe-stacks --stack-name CDKToolkit --region $Region --profile $Profile --output text *> $null
    $needsCdkBootstrap = $LASTEXITCODE -ne 0
    $ErrorActionPreference = 'Stop'

    # "Stack does not exist" is expected on a first run; Windows PowerShell 5 would otherwise stop on its stderr.
    $ErrorActionPreference = 'Continue'
    $existingCreateProvider = & aws cloudformation describe-stacks --stack-name $stackName --region $Region `
        --profile $Profile --query "Stacks[0].Parameters[?ParameterKey=='CreateOidcProvider'].ParameterValue" `
        --output text 2>$null
    $accessStackExists = $LASTEXITCODE -eq 0
    $ErrorActionPreference = 'Stop'
    if ($accessStackExists) {
        # Keep the earlier choice, so a provider this stack created is not deleted on a re-run.
        $createProvider = "$existingCreateProvider".Trim()
    }
    else {
        $providers = & aws iam list-open-id-connect-providers --profile $Profile --query 'OpenIDConnectProviderList[].Arn' --output text
        if ($LASTEXITCODE -ne 0) { throw 'Could not list the IAM identity providers.' }
        $createProvider = if ("$providers" -match [regex]::Escape(":oidc-provider/$providerHost")) { 'false' } else { 'true' }
    }

    # 3. Show the plan and confirm.
    Write-Host "`nOne-time Press Infra setup for account $AccountId ($Domain-$Environment) in ${Region}:"
    if ($needsCdkBootstrap) { Write-Host '  - CDK bootstrap: will run (stack CDKToolkit).' }
    else { Write-Host '  - CDK bootstrap: already done.' }
    Write-Host "  - GitHub sign-in provider ${providerHost}: $(if ($createProvider -eq 'true') { 'created by this setup' } else { 'already exists, reused' })."
    Write-Host "  - Role pervaxis-press-infra-deploy: usable only by $GitHubOwner/$GitHubRepository in GitHub environment press-infra-$Environment."
    Write-Host "  - Stack ${stackName}: $(if ($accessStackExists) { 'update' } else { 'create' }), with termination protection."
    $confirmation = if ($PSBoundParameters.ContainsKey('Confirmation')) { $Confirmation } else { Read-Host "`nType BOOTSTRAP to make these changes (anything else cancels)" }
    if ($confirmation -cne 'BOOTSTRAP') {
        Write-Host 'Cancelled. Nothing was changed.'
        if ($PSBoundParameters.ContainsKey('Confirmation')) { throw 'The confirmation was not BOOTSTRAP. Nothing was changed.' }
        return
    }

    # 4. CDK bootstrap, only when missing.
    if ($needsCdkBootstrap) {
        if (-not (Test-Path 'node_modules')) {
            & npm ci
            if ($LASTEXITCODE -ne 0) { throw 'Dependency installation failed.' }
        }
        $tagArgs = $tags | ForEach-Object { @('--tags', $_) }
        # Run outside the project folder: inside it, cdk loads the Press Infra app, which needs domain inputs.
        # The workflow runs this script on Linux, where the CLI has no .cmd wrapper.
        $cdkFile = if ($IsLinux -or $IsMacOS) { 'cdk' } else { 'cdk.cmd' }
        $cdk = Join-Path (Join-Path (Join-Path $projectRoot 'node_modules') '.bin') $cdkFile
        Push-Location ([IO.Path]::GetTempPath())
        try {
            & $cdk bootstrap "aws://$AccountId/$Region" --profile $Profile @tagArgs
            if ($LASTEXITCODE -ne 0) { throw 'cdk bootstrap failed.' }
        }
        finally {
            Pop-Location
        }
    }

    # 5. The access stack.
    & aws cloudformation deploy --stack-name $stackName --template-file $template --region $Region --profile $Profile `
        --capabilities CAPABILITY_NAMED_IAM --no-fail-on-empty-changeset `
        --parameter-overrides "Environment=$Environment" "GitHubOwner=$GitHubOwner" `
            "GitHubRepository=$GitHubRepository" "CreateOidcProvider=$createProvider" `
        --tags @tags
    if ($LASTEXITCODE -ne 0) { throw "Deploying $stackName failed. Check the CloudFormation events in the console." }

    & aws cloudformation update-termination-protection --enable-termination-protection --stack-name $stackName `
        --region $Region --profile $Profile --output text *> $null
    if ($LASTEXITCODE -ne 0) { Write-Warning "Could not turn on termination protection for $stackName." }

    $roleArn = & aws cloudformation describe-stacks --stack-name $stackName --region $Region --profile $Profile `
        --query "Stacks[0].Outputs[?OutputKey=='DeployRoleArn'].OutputValue" --output text
    $readRoleArn = & aws cloudformation describe-stacks --stack-name $stackName --region $Region --profile $Profile `
        --query "Stacks[0].Outputs[?OutputKey=='ForgeReadRoleArn'].OutputValue" --output text
    Write-Host "`nSetup complete. The wizard can now onboard $Domain-$Environment in this account."
    Write-Host "  Deploy role: $roleArn"
    Write-Host "  Forge read role (set this as the vertical's IAM role ARN): $readRoleArn"
}
finally {
    Pop-Location
}
