# Setup Guide for UI, BFF, and Database

> **IMPORTANT**: This guide uses path placeholders. Replace `<UI_REPO_PATH>` and `<BFF_REPO_PATH>` with your actual repository locations.

After cloning the repositories, here's what you need to do to get everything running.

---

## Configuration

### Your Repository Paths

Before starting, identify where your repositories are located:

```bash
# UI Repository (Angular 21 frontend)
UI_REPO_PATH: <your-ui-repo-location>

# BFF Repository (.NET 10 backend)
BFF_REPO_PATH: <your-bff-repo-location>

# Database: AWS RDS (no local path needed)
DATABASE: AWS-hosted
```

**Example:**
```bash
UI_REPO_PATH: C:\Anand\deletenow\ui
BFF_REPO_PATH: C:\Anand\deletenow\bff
```

---

## 1. **Frontend (UI) - Angular 21**

### After cloning:

```bash
cd <UI_REPO_PATH>

# Install dependencies (one time)
npm install

# Start the development server
npm start
```

**Result:** UI runs on `http://localhost:4203`

**Keep it running by:**
- Never delete `node_modules/` or `package-lock.json`
- If you add new npm packages, run `npm install` again
- Restart with `npm start` if you change config files

---

## 2. **Backend API (BFF) - .NET 10**

### Before running (IMPORTANT - Only do this ONCE after cloning):

**Update the database configuration file:**

File: `<BFF_REPO_PATH>\src\{YourProject}\appsettings.Development.json`

Find this section:

```json
"ConnectionStrings": {
  "Default": "Host=localhost;Database=local_db;Username=postgres;Password=postgres"
}
```

Replace with your actual AWS database credentials:

```json
"ConnectionStrings": {
  "Default": "Host=<your-db-host>;Port=<your-db-port>;Database=<your-db-name>;Username=<your-db-user>;Password=<your-db-password>;SSL Mode=Prefer"
}
```

Also update CORS to allow the UI port:

```json
"Cors": {
  "AllowedOrigins": ["http://localhost:4203"]
}
```

**Enable AI Chat (Optional):**

Add this to the same `appsettings.Development.json` file:

```json
"Chat": {
  "Enabled": true
}
```

This enables the AI chat backend. The UI will automatically connect to it.

### Running the API:

```bash
cd <BFF_REPO_PATH>

# Set environment variables
$env:DOTNET_ENVIRONMENT = 'Development'
$env:ASPNETCORE_ENVIRONMENT = 'Development'

# Restore and build (first time only)
dotnet restore './src/{YourProject}/{YourProject}.csproj'
dotnet build './src/{YourProject}/{YourProject}.csproj' --no-restore

# Run the API
dotnet run --project './src/{YourProject}/{YourProject}.csproj' --no-launch-profile --urls 'http://localhost:5080'
```

**Result:** BFF runs on `http://localhost:5080/api`

**Keep it running by:**
- Don't change the connection string unless DB credentials change
- If NuGet packages are updated, run `dotnet restore` again
- Restart with `dotnet run` if you change code

---

## 3. **Database - AWS RDS**

### No setup needed!

The database is **already hosted on AWS** and running.

**You need:**
- Host address
- Port number
- Database name
- Username
- Password

Contact your administrator if you need these credentials.

**Keep it running by:**
- Nothing! AWS manages it
- If the connection fails, check your internet connection
- Verify credentials are correct in `appsettings.Development.json`

---

## **Quick Checklist After Cloning**

| Step | Action | UI | BFF | DB |
|------|--------|----|----|-----|
| 1 | Clone repo to your location | ✓ | ✓ | - |
| 2 | Note repository paths | ✓ | ✓ | - |
| 3 | Update config file | - | ✓ (appsettings.Development.json) | - |
| 4 | Install dependencies | `npm install` | `dotnet restore` | - |
| 5 | Start server | `npm start` (port 4203) | `dotnet run` (port 5080) | Auto |
| 6 | Test connection | http://localhost:4203 | http://localhost:5080/health | Auto |

---

## **What to Remember**

✅ **UI** - Simple. Just `npm install` then `npm start`

✅ **BFF** - Update config file once, then `dotnet run`

✅ **Database** - Already running on AWS, nothing to do locally

✅ **Connection** - UI talks to BFF at `http://localhost:5080/api`

✅ **CORS** - Already configured for port 4203 (after config update)

✅ **Chat** - Add `"Chat": { "Enabled": true }` to BFF config to enable AI assistant (optional)

✅ **Paths** - Replace all `<placeholder>` values with your actual repository locations

---

## **Troubleshooting**

### UI won't start
- Check npm version: `npm --version` (should be 10+)
- Clear cache: `npm cache clean --force`
- Delete `node_modules` and reinstall: `rm -r node_modules; npm install`

### BFF connection fails
- Verify database credentials in `appsettings.Development.json`
- Check database host is reachable: `ping <your-db-host>`
- Verify .NET SDK installed: `dotnet --version`

### Database connection errors
- Double-check connection string format
- Verify network access to AWS RDS
- Ask administrator to confirm credentials

---

## **4. AI Chat (Optional)**

### Enable Chat:

**BFF File:** `<BFF_REPO_PATH>\src\{YourProject}\appsettings.Development.json`

Add this section:

```json
"Chat": {
  "Enabled": true
}
```

### What it does:

- Enables AI chat on the backend
- UI automatically shows chat bubble in bottom-right corner
- Chat connects to BFF at `http://localhost:5080/api/v1/chat/`
- Messages are processed by the backend

### To use:

1. Enable chat in BFF config (above)
2. Start both UI and BFF
3. Click the chat bubble icon in the UI
4. Start chatting!

---

**That's it! Everything should work after these simple steps.**

---

## **Path Reference**

For quick reference, here are all the placeholders used in this guide:

| Placeholder | Description | Example |
|-------------|-------------|---------|
| `<UI_REPO_PATH>` | Frontend repository location | `C:\Anand\deletenow\ui` |
| `<BFF_REPO_PATH>` | Backend repository location | `C:\Anand\deletenow\bff` |
| `<your-db-host>` | AWS RDS hostname | `fiat-punto-dev-db.cs5ma4k2ms5d.us-east-1.rds.amazonaws.com` |
| `<your-db-port>` | Database port | `15432` |
| `<your-db-name>` | Database name | `fiatpunto` |
| `<your-db-user>` | Database username | `forgeadmin` |
| `<your-db-password>` | Database password | `••••••••` (ask admin) |
| `{YourProject}` | Your .NET project name | `Pervaxis.Fit.FiatPuntoApi` |

