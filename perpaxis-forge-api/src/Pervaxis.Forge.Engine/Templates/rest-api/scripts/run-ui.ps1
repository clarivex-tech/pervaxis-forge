# {{ model.names.dot_net_class_name }} UI - Local Development Startup Script
#
# This script spins up the {{ model.names.dot_net_class_name }} Angular UI on http://localhost:4202
# with development configuration and proper API endpoint setup.
#
# Prerequisites:
#   - Node.js 18+ and npm installed
#   - Run .\run-api.ps1 in another terminal to start the API
#
# Usage:
#   .\run-ui.ps1                              # Run with default settings
#   .\run-ui.ps1 -Port 4202                   # Run on custom port
#   .\run-ui.ps1 -ApiUrl "http://localhost:5081"  # Specify custom API URL

param(
    [int]$Port = 4202,
    [string]$ApiUrl = "http://localhost:5081"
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

Write-Header "{{ model.names.dot_net_class_name }} UI - Local Startup"

# Check if Node.js is installed
Write-Info "Checking Node.js installation..."
try {
    $nodeVersion = node --version
    $npmVersion = npm --version
    Write-Success "Node.js $nodeVersion and npm $npmVersion found"
}
catch {
    Write-Error "Node.js or npm not found. Please install Node.js 18+ from https://nodejs.org/"
    exit 1
}

# Check if API is running
Write-Info "Checking if API is reachable at $ApiUrl..."
try {
    $response = Invoke-WebRequest -Uri "$ApiUrl/health" -TimeoutSec 2 -ErrorAction SilentlyContinue
    if ($response.StatusCode -eq 200) {
        Write-Success "API is running at $ApiUrl"
    }
}
catch {
    Write-Warn "Could not reach API at $ApiUrl"
    Write-Info "Make sure to run .\run-api.ps1 in another terminal first."
}

# Display startup info
Write-Info ""
Write-Info "Startup Configuration:"
Write-Info "  Port:              $Port"
Write-Info "  API URL:           $ApiUrl"
Write-Info ""

# Check if ui project directory exists
$uiDir = "."
if (Test-Path "apps") {
    # Monorepo structure
    $uiDir = "apps/{{ model.names.app_name }}-ui"
}
elseif (-not (Test-Path "package.json")) {
    Write-Error "package.json not found in current directory"
    Write-Info "Make sure you're running this script from the UI project root."
    exit 1
}

# Install dependencies if needed
if (-not (Test-Path "$uiDir/node_modules")) {
    Write-Info "Installing dependencies (this may take a minute)..."
    try {
        Push-Location $uiDir
        npm ci
        Pop-Location
        Write-Success "Dependencies installed"
    }
    catch {
        Write-Error "Failed to install dependencies: $_"
        exit 1
    }
}

# Set up environment
Write-Info "Configuring environment variables..."
$env:NG_ENV = "development"
# API URL will be used by Angular app-config service

Write-Info ""
Write-Info "Starting {{ model.names.dot_net_class_name }} UI..."
Write-Info "  UI URL:            http://localhost:$Port"
Write-Info "  API URL:           $ApiUrl"
Write-Info "  Endpoints:"
Write-Info "    Main:            http://localhost:$Port"
Write-Info "    API:             http://localhost:$Port/api"
Write-Info ""
Write-Info "Press Ctrl+C to stop the server."
Write-Info ""

# Run the UI
try {
    Push-Location $uiDir
    npm start -- --port $Port
}
catch {
    Write-Error "Failed to start the UI: $_"
    exit 1
}
finally {
    Pop-Location
}
