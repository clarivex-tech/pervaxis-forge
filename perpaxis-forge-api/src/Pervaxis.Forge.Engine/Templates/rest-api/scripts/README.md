# {{ model.names.dot_net_class_name }} - Local Development Scripts

Convenience scripts for spinning up the {{ model.names.dot_net_class_name }} API and UI locally with proper configuration.

## Quick Start

### Prerequisites

- **API:** .NET 8.0 or later (check with `dotnet --version`)
- **UI:** Node.js 18+ and npm (check with `node --version` and `npm --version`)
- **AWS:** AWS CLI configured with credentials or use `--AWSProfile` parameter

### Run Both Services

**Terminal 1 - Start the API:**
```powershell
.\scripts\run-api.ps1
```

**Terminal 2 - Start the UI:**
```powershell
.\scripts\run-ui.ps1
```

**Access the application:**
- UI: http://localhost:4202
- API: http://localhost:5081
- Swagger: http://localhost:5081/swagger
- Health: http://localhost:5081/health

---

## API Startup Script: `run-api.ps1`

Starts the {{ model.names.dot_net_class_name }} REST API service on port 5081.

### Usage

```powershell
# Default configuration
.\scripts\run-api.ps1

# Specify AWS profile
.\scripts\run-api.ps1 -AWSProfile myprofile

# Run on custom port
.\scripts\run-api.ps1 -Port 5090

# Disable Swagger (enable in production)
.\scripts\run-api.ps1 -EnableSwagger $false

# Combine options
.\scripts\run-api.ps1 -AWSProfile prod-account -Port 5090
```

### Environment Setup

The script automatically configures:
- `DOTNET_ENVIRONMENT=Development`
- `ASPNETCORE_ENVIRONMENT=Development`
- `AWS_PROFILE` (from `-AWSProfile` parameter)
- `AWS_REGION=us-east-1`
- CORS origins: `http://localhost:4200`, `http://localhost:4202`
{{- if model.manifest.tenant_ready }}
- Multi-tenant mode with Cognito provisioning enabled
- Tenant claim type: `tenant_id`
{{- end }}
- Swagger: enabled

### Endpoints

| Endpoint | Purpose |
|----------|---------|
| `http://localhost:5081` | API root |
| `http://localhost:5081/health` | Liveness check |
| `http://localhost:5081/health/ready` | Readiness check |
| `http://localhost:5081/swagger` | Swagger UI |
| `http://localhost:5081/api/v1/*` | REST endpoints |

### Troubleshooting

**Port already in use:**
```powershell
.\scripts\run-api.ps1 -Port 5090
```

**AWS credentials not found:**
```powershell
# Configure AWS profile
aws configure --profile myprofile

# Then run with profile
.\scripts\run-api.ps1 -AWSProfile myprofile
```

**Build errors:**
Ensure you're running the script from the workspace root:
```powershell
cd C:\path\to\{{ model.names.dot_net_class_name }}
.\scripts\run-api.ps1
```

---

## UI Startup Script: `run-ui.ps1`

Starts the {{ model.names.dot_net_class_name }} Angular UI on port 4202.

### Usage

```powershell
# Default configuration
.\scripts\run-ui.ps1

# Run on custom port
.\scripts\run-ui.ps1 -Port 4202

# Specify custom API endpoint
.\scripts\run-ui.ps1 -ApiUrl "http://localhost:5081"

# Combine options
.\scripts\run-ui.ps1 -Port 4300 -ApiUrl "http://api.local:5081"
```

### Environment Setup

The script automatically:
- Installs npm dependencies if `node_modules/` doesn't exist
- Configures development environment
- Sets up API URL for the Angular app

### Endpoints

| Endpoint | Purpose |
|----------|---------|
| `http://localhost:4202` | UI application |
| `http://localhost:4202/api` | API proxy |

### Troubleshooting

**npm packages not found:**
```powershell
# Script automatically runs npm ci if needed, but you can also manually install:
npm ci
```

**API not reachable:**
```powershell
# Ensure API is running in another terminal
.\scripts\run-api.ps1

# Then specify the correct API URL
.\scripts\run-ui.ps1 -ApiUrl "http://localhost:5081"
```

**Port already in use:**
```powershell
# Find process using port 4202
netstat -ano | findstr :4202

# Kill the process (replace PID with the actual ID)
taskkill /PID <PID> /F

# Or run on different port
.\scripts\run-ui.ps1 -Port 4300
```

**Node modules issues:**
```powershell
# Clean install
Remove-Item node_modules -Recurse -Force
npm ci
```

---

## Running Both Together

### Option 1: Side-by-Side in VSCode/PowerShell ISE

1. Split terminal into two panes
2. Left pane: `.\scripts\run-api.ps1`
3. Right pane: `.\scripts\run-ui.ps1`
4. Both run simultaneously

### Option 2: Multiple Terminal Windows

**Window 1:**
```powershell
.\scripts\run-api.ps1
```

**Window 2:**
```powershell
.\scripts\run-ui.ps1
```

### Option 3: Create a Combined Startup Script

Create `start-all.ps1`:
```powershell
# Start API in background
Start-Process powershell -ArgumentList "-NoExit", "-Command", ".\scripts\run-api.ps1"

# Wait 3 seconds for API to start
Start-Sleep -Seconds 3

# Start UI in current window
.\scripts\run-ui.ps1
```

Then run:
```powershell
.\start-all.ps1
```

---

## Development Workflow

1. **First terminal:**
   ```powershell
   .\scripts\run-api.ps1
   ```
   Wait for "Now listening on..." message

2. **Second terminal:**
   ```powershell
   .\scripts\run-ui.ps1
   ```
   Wait for "Application bundle generated successfully" message

3. **Open browser:**
   Navigate to `http://localhost:4202`

4. **Make code changes:**
   - **API:** dotnet will auto-restart on code changes
   - **UI:** Angular will auto-reload on code changes

5. **Stop servers:**
   - Press `Ctrl+C` in each terminal

---

## Configuration

### API Configuration

Edit `appsettings.Development.json` to customize:
- Database connection string
- Cognito settings
- AWS region
- CORS origins
- Feature flags

### UI Configuration

Edit `apps/{{ model.names.app-name }}-ui/src/assets/app-config.json` to customize:
- API URL
- Cognito client ID
- Feature flags
- UI behavior

---

## Production Deployment

These scripts are **development-only**. For production:

1. **API:** Use containerized deployment with environment variables
2. **UI:** Build Angular app and serve from web server
3. **Secrets:** Use AWS Secrets Manager, not environment variables
4. **CORS:** Set specific allowed origins, not localhost

See `docs/DEPLOYMENT.md` for details.

---

## Troubleshooting Guide

### "dotnet not found"
```powershell
# Install .NET SDK from https://dotnet.microsoft.com/download
dotnet --version
```

### "npm not found"
```powershell
# Install Node.js from https://nodejs.org/
node --version
npm --version
```

### API won't start
```powershell
# Check port 5081 is available
netstat -ano | findstr :5081

# Try different port
.\scripts\run-api.ps1 -Port 5090
```

### UI won't connect to API
```powershell
# Verify API is running and healthy
Invoke-WebRequest http://localhost:5081/health

# Check CORS configuration in appsettings.json
# Ensure UI origin is in Forge:Cors:AllowedOrigins
```

### Database connection errors
```powershell
# Check connection string in appsettings.Development.json
# Verify PostgreSQL is running
# Verify network access to database
```

---

## Support

For issues with the development scripts, check:
- `.NET` logs in console output
- `Angular` dev server console
- API Swagger: http://localhost:5081/swagger
- Browser console (F12) for UI errors

---

**Last Updated:** {{ model.current_year }}-12-03  
**For:** {{ model.manifest.product }} - {{ model.names.dot_net_class_name }}
