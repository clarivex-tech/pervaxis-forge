# {{ model.names.dot_net_class_name }} API - Local Development Startup Script
#
# This script spins up the {{ model.names.dot_net_class_name }} API on http://localhost:5081
# with development configuration and optional AWS profile support.
#
# Usage:
#   .\run-api.ps1                              # Run with default settings
#   .\run-api.ps1 -AWSProfile myprofile        # Specify AWS profile
#   .\run-api.ps1 -Port 5090                   # Run on custom port
#   .\run-api.ps1 -AWSProfile myprofile -Port 5090

param(
    [string]$AWSProfile = "default",
    [int]$Port = 5081,
    [switch]$EnableSwagger = $true
)

# Color codes for output
$ColorInfo = "Green"
$ColorWarning = "Yellow"
$ColorError = "Red"

function Write-Header {
    param([string]$Message)
    Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor Cyan
    Write-Host "  $Message" -ForegroundColor Cyan
    Write-Host "════════════════════════════════════════════════════════════" -ForegroundColor Cyan
}

function Write-Info {
    param([string]$Message)
    Write-Host "ℹ $Message" -ForegroundColor $ColorInfo
}

function Write-Warn {
    param([string]$Message)
    Write-Host "⚠ $Message" -ForegroundColor $ColorWarning
}

function Write-Error {
    param([string]$Message)
    Write-Host "✗ $Message" -ForegroundColor $ColorError
}

function Write-Success {
    param([string]$Message)
    Write-Host "✓ $Message" -ForegroundColor Green
}

# Validate PowerShell version
if ($PSVersionTable.PSVersion.Major -lt 7) {
    Write-Warn "PowerShell 7+ recommended. You are running $($PSVersionTable.PSVersion)."
}

Write-Header "{{ model.names.dot_net_class_name }} API - Local Startup"

# Check if dotnet is installed
Write-Info "Checking .NET installation..."
try {
    $dotnetVersion = dotnet --version
    Write-Success ".NET $dotnetVersion found"
}
catch {
    Write-Error ".NET SDK not found. Please install .NET 8.0 or later."
    exit 1
}

# Set environment variables
Write-Info "Configuring environment..."
$env:DOTNET_ENVIRONMENT = "Development"
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:AWS_PROFILE = $AWSProfile
$env:AWS_REGION = "us-east-1"
$env:AWS__Region = $env:AWS_REGION
$env:Forge__Cors__AllowedOrigins__0 = "http://localhost:4200"
$env:Forge__Cors__AllowedOrigins__1 = "http://localhost:4202"
{{- if model.manifest.tenant_ready }}
$env:Forge__Provisioning__Enabled = "true"
$env:Forge__Tenant__Mode = "MultiTenant"
$env:Forge__Tenant__ClaimType = "tenant_id"
$env:Forge__Tenant__EnableDirectoryChecks = "true"
{{- end }}
$env:Forge__EnableSwagger = if ($EnableSwagger) { "true" } else { "false" }

Write-Success "Environment configured"

# Display startup info
Write-Info ""
Write-Info "Startup Configuration:"
Write-Info "  Port:              $Port"
Write-Info "  AWS Profile:       $AWSProfile"
Write-Info "  Swagger Enabled:   $EnableSwagger"
Write-Info "  ASPNETCORE_Env:    $env:ASPNETCORE_ENVIRONMENT"
Write-Info ""

# Change to project directory
$projectDir = "{{ if model.manifest.has_separate_src_layout }}src/{{ end }}{{ model.names.dot_net_class_name }}"
if (-not (Test-Path $projectDir)) {
    Write-Error "Project directory not found: $projectDir"
    Write-Info "Make sure you're running this script from the workspace root."
    exit 1
}

Write-Info "Starting {{ model.names.dot_net_class_name }} API..."
Write-Info "  Project:           $projectDir"
Write-Info "  Endpoints:"
Write-Info "    API:             http://localhost:$Port"
Write-Info "    Health:          http://localhost:$Port/health"
Write-Info "    Readiness:       http://localhost:$Port/health/ready"
{{- if model.manifest.has_chat }}
Write-Info "    Swagger:         http://localhost:$Port/swagger"
{{- end }}
Write-Info ""
Write-Info "Press Ctrl+C to stop the server."
Write-Info ""

# Run the API
try {
    Push-Location $projectDir
    dotnet run --no-launch-profile --urls "http://localhost:$Port"
}
catch {
    Write-Error "Failed to start the API: $_"
    exit 1
}
finally {
    Pop-Location
}
