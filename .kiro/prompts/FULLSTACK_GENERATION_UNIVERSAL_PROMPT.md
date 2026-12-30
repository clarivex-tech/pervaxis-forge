# Full-Stack Module Generation Prompt (Universal)

**Purpose**: Generate complete full-stack module with universal UI pattern + BFF + Database  
**Parameters**: Only 4 required (sub-agent auto-detects everything else)  
**Pattern**: Works for single-entity CRUD and multi-entity complex domains  
**Reference**: `docs/UI_DOMAIN_PATTERN_REFERENCE.md` + `docs/BFF_DOMAIN_PATTERN_REFERENCE.md`

---

## Parameters (4 Required)

| Parameter | Example | Notes |
|-----------|---------|-------|
| `{UI_REPO_PATH}` | `C:\Anand\Clarivex\Pervaxis\Forge\punto-frontend` | Root of UI monorepo |
| `{BFF_REPO_PATH}` | `C:\Anand\Clarivex\Pervaxis\Forge\print-repos` | Root of BFF repository |
| `{MODULE_NAME}` | `invoices`, `workspace` | Domain name (singular or plural) |
| `{FIELDS_SPEC}` | (see below) | Entity fields + types |

---

## Field Specification Format

Describe each entity in the module. Single-entity example:

```
Entity: Invoice
Fields:
  - id: string (readonly, auto-generated)
  - amount: number (required, >0)
  - description: string (required, max 500)
  - status: enum['pending','paid','overdue'] (required)
  - dueDate: Date (required)
  - clientName: string (required)
  - notes: string (optional)
Features: list, create, edit, delete, pagination
```

Multi-entity example:

```
Entity 1: Workspace
Fields:
  - id: string (readonly)
  - name: string (required, unique)
  - status: enum['active','archived'] (required)
  - owner: string (required)

Entity 2: Task
Fields:
  - id: string (readonly)
  - title: string (required)
  - workspaceId: string (required, FK->Workspace.id)
  - status: enum['open','in-progress','completed'] (required)
  - priority: enum['low','medium','high'] (required)

Features: list, create, edit, delete, pagination, cross-entity linking
```

---

## Prompt Template (Copy & Customize)

```markdown
Generate a full-stack module for Perpaxis Forge following universal patterns.

**Parameters:**
- UI Repo: {UI_REPO_PATH}
- BFF Repo: {BFF_REPO_PATH}
- Module: {MODULE_NAME}
- Fields:
{FIELDS_SPEC}

**Requirements:**
1. UI: Create domain in `domains/{MODULE_NAME}/` with universal pattern
   - Single entity: 20 files
   - Multiple entities: 1 folder per entity + shared/components
   - See `docs/UI_DOMAIN_PATTERN_REFERENCE.md`

2. BFF: Create domain in `Domains/{ModuleName}/` with Core/ pattern
   - Module.cs at root implementing IDomainModule
   - All features in Core/ subfolders
   - See `docs/BFF_DOMAIN_PATTERN_REFERENCE.md`

3. Database: Create migration with EF Core entity configuration

**Validation:**
- Run pre-delivery checks from `docs/FULLSTACK_GENERATOR_VALIDATION_CHECKLIST.md`
- UI builds: `npm run domains:prepare && npm run build`
- BFF builds: `dotnet build`
- Do NOT return code that fails any validation check
```

---

## Examples

### Example 1: Invoice Module (Single-Entity)

**Parameters:**
```
UI_REPO_PATH: C:\Anand\Clarivex\Pervaxis\Forge\punto-frontend
BFF_REPO_PATH: C:\Anand\Clarivex\Pervaxis\Forge\print-repos
MODULE_NAME: invoices
FIELDS_SPEC:
Entity: Invoice
Fields:
  - id: string (readonly, auto-generated)
  - amount: number (required, >0)
  - description: string (required, max 500)
  - status: enum['pending','paid','overdue'] (required)
  - dueDate: Date (required)
  - clientName: string (required)
  - notes: string (optional)
Features: list, create, edit, delete, pagination
```

**Expected output:**
- UI: 20 files in `domains/invoices/` → invoices/ entity folder + shared/
- BFF: `Domains/Invoices/` → InvoicesModule.cs + Core/ subfolders
- DB: Migration for invoices table

---

### Example 2: Workspace Module (Multi-Entity)

**Parameters:**
```
UI_REPO_PATH: C:\Anand\Clarivex\Pervaxis\Forge\punto-frontend
BFF_REPO_PATH: C:\Anand\Clarivex\Pervaxis\Forge\print-repos
MODULE_NAME: workspace
FIELDS_SPEC:
Entity 1: Workspace
Fields:
  - id: string (readonly)
  - name: string (required, unique)
  - description: string (optional)
  - status: enum['active','archived'] (required)
  - owner: string (required)

Entity 2: Task
Fields:
  - id: string (readonly)
  - title: string (required)
  - workspaceId: string (required, FK->Workspace.id)
  - status: enum['open','in-progress','completed'] (required)
  - priority: enum['low','medium','high'] (required)
  - assignee: string (optional)

Features: list, create, edit, delete, pagination, cross-entity linking
```

**Expected output:**
- UI: 50+ files in `domains/workspace/` → workspaces/ + tasks/ + shared/
- BFF: `Domains/Workspace/` → WorkspaceModule.cs + Core/ + models for Workspace + Task
- DB: Migrations for workspaces and tasks tables

---

## Sub-Agent Auto-Detection

The generator **automatically detects** from the repository paths:
- Vertical name (fiat-punto, fit-vertical, etc.)
- BFF namespace (Perpaxis.Fit.FiatPuntoApi, etc.)
- DbContext class name and namespace
- CORS origin from appsettings.Development.json
- NuGet versions from .csproj
- npm versions from package.json
- Entity naming conventions from existing code

**You only provide**: Paths + module name + field specifications.

---

## ⚠️ CRITICAL: Path Handling Rules

**The provided paths MUST be used exactly as given. NO intermediate folder creation.**

### Rule 1: Use Paths Literally
```
Developer provides: BFF_DOMAIN_PATH = C:\...\Domains
Generator creates files at: C:\...\Domains\{MODULE_NAME}\
NOT at: C:\...\Domains\perpaxis*\{MODULE_NAME}\
NOT at: C:\...\Domains\fiat-punto\{MODULE_NAME}\
```

### Rule 2: No Auto-Generated Intermediate Folders
❌ **NEVER create** folders named after:
- Vertical names (fiat-punto, fit-vertical, primeneng, etc.)
- Project names (perpaxis-forge, print-repos, etc.)
- Namespace prefixes (Perpaxis, Perpaxis, etc.)
- Parent directory levels

### Rule 3: Module Root Only
✅ **DO** place modules directly under the provided domain path:
- `{BFF_DOMAIN_PATH}\{MODULE_NAME}\{MODULE_NAME}Module.cs`
- `{UI_DOMAIN_PATH}\{MODULE_NAME}\domain.json`

✅ **Example** (invoices module):
- Path provided: `C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains`
- Module.cs created at: `C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\Invoices\InvoicesModule.cs`
- NO intermediate: `C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\perpaxis-something\Invoices\InvoicesModule.cs` ❌

### Rule 4: Validation Before Delivery
Before returning any code, verify:
```powershell
# Check module files are at DIRECT child path
$domainPath = "C:\...\Domains"
$moduleName = "Invoices"
Test-Path "$domainPath\$moduleName\InvoicesModule.cs" # Must be TRUE

# Check NO intermediate folders exist
$intermediate = Get-ChildItem $domainPath -Directory | 
  Where-Object { $_.Name -notmatch "^[A-Z][a-zA-Z]*$" }
if ($intermediate) { throw "Intermediate folders found!" }
```

---

## Success Criteria

✅ **UI domain** follows universal pattern (20+ files, correct structure)  
✅ **BFF domain** has Module.cs + Core/ (not flat)  
✅ **Database** migration created with entity config  
✅ **All validation checks pass** from `FULLSTACK_GENERATOR_VALIDATION_CHECKLIST.md`  
✅ **UI builds**: `npm run domains:prepare && npm run build` (0 errors)  
✅ **BFF builds**: `dotnet build` (0 errors)  
✅ **Ready for integration** with rest of system

---

## Common Patterns

### Pagination
- Default: 20 items per page
- Customize in constants (e.g., `INVOICE_PAGE_SIZE`)

### Status Enums
- Always use `enum['value1','value2']` syntax
- Match backend enum values exactly

### Foreign Keys
- Use `FK->EntityName.fieldName` for relationships
- Example: `workspaceId: string (required, FK->Workspace.id)`

### Validation Rules
- Include in field spec: `required`, `max 500`, `>0`, `unique`, etc.
- Generator creates validators automatically

---

## Next Steps After Generation

1. Test UI domain in browser
2. Test BFF endpoints with mock data
3. Connect UI to BFF APIs (replace mock with real)
4. Run full integration tests
5. Create PR per DEVELOPER_PROTOCOL

---

**Reference**: `.kiro/prompts/INVOICE_MODULE_GENERATION.md` (pre-filled example)
