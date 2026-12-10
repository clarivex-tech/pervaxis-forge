# Run Pervaxis Forge locally: API and launchpad UI, each in its own window.
# Forge API:  https://localhost:64052 (and http://localhost:64053)
# Forge UI:   http://localhost:4200  (open this to generate prints)

$forgeRoot = Split-Path -Parent $PSScriptRoot
$apiRoot = Join-Path $forgeRoot "pervaxis-forge-api"
$uiRoot = Join-Path $forgeRoot "pervaxis-forge-launchpad"

# Terminal 1: Forge API
$apiCommand = @"
Set-Location '$apiRoot'
`$env:ASPNETCORE_ENVIRONMENT = 'Development'
`$env:Forge__LocalMode = 'true'
dotnet run --project src/Pervaxis.Forge.Api --urls 'https://localhost:64052;http://localhost:64053'
"@
Start-Process powershell -ArgumentList '-NoExit', '-Command', $apiCommand

# Terminal 2: Forge UI
$uiCommand = @"
Set-Location '$uiRoot'
npm install
npm start
"@
Start-Process powershell -ArgumentList '-NoExit', '-Command', $uiCommand
