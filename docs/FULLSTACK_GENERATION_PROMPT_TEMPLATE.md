# Full-Stack Generation Prompt Template

**Purpose**: Parameterized prompt for full-stack module generation (UI + BFF + Database)  
**Version**: 1.0  
**Updated**: 2026-01-26

---

## How to Use This Template

1. **Define variables** at the top (see section below)
2. **Copy-paste entire prompt** into sub-agent invocation
3. **Replace all `{VARIABLE}` placeholders** with actual values
4. **Execute generation**

---

## VARIABLES (Define These First)

```
# ENTITY & NAMING
{ENTITY_SINGULAR}       = Employee
{ENTITY_PLURAL}         = Employees
{ENTITY_PASCAL}         = Employee
{ENTITY_CAMEL}          = employee
{ENTITY_KEBAB}          = employee
{ENTITY_UPPER}          = EMPLOYEE
{ENTITY_ROUTE}          = /api/v1/fiat/employees

# FIELD SPECIFICATIONS
{FIELDS_LIST}           = firstName, lastName, email, phone, department, salary
{FIELD_SPEC}            = (see detailed field list below)

# WORKSPACE CONFIGURATION
{VERTICAL_NAME}         = fiat-punto
{VERTICAL_SHORT}        = fit
{UI_REPO_PATH}          = C:\Anand\Clarivex\Perpaxis\Forge\punto-frontend
{BFF_REPO_PATH}         = C:\Anand\Clarivex\Pervaxis\Forge\print-repos
{BFF_PROJECT_NAME}      = Perpaxis.Fit.FiatPuntoApi
{BFF_PROJECT_NAMESPACE} = Perpaxis.Fit.FiatPuntoApi
{DB_HOST}               = fiat-punto-dev-db.cs5ma4k2ms5d.us-east-1.rds.amazonaws.com
{DB_PORT}               = 15432
{DB_NAME}               = fiatpunto
{DB_SCHEMA}             = fiat_punto

# UI LAYER PATHS
{UI_DOMAIN_PATH}        = punto-frontend/apps/fiat-punto-ui/src/app/domains/{ENTITY_PLURAL}/
{UI_FRAMEWORK}          = Angular 21
{UI_LIBRARY}            = PrimeNG
{UI_STATE_MGMT}         = Signals
{UI_COMPONENT_PREFIX}   = fit
{UI_FILES_COUNT}        = 20

# BFF LAYER PATHS
{BFF_DOMAIN_PATH}       = {BFF_REPO_PATH}/src/{BFF_PROJECT_NAME}/Domains/{ENTITY_PLURAL}/
{BFF_CORE_PATH}         = {BFF_DOMAIN_PATH}Core/
{BFF_MODULE_FILE}       = {BFF_DOMAIN_PATH}{ENTITY_PLURAL}Module.cs
{BFF_FRAMEWORK}         = .NET 10
{BFF_LANGUAGE}          = C#

# DATABASE PATHS
{DB_MIGRATION_PATH}     = {BFF_REPO_PATH}/src/{BFF_PROJECT_NAME}/Migrations/
{DB_TABLE_NAME}         = {ENTITY_PLURAL_LOWER}
{DB_ENGINE}             = PostgreSQL

# FEATURE FLAGS
{AUTH_ENABLED}          = true
{MULTITENANCY_ENABLED}  = true
{PAGINATION_SIZE}       = 20
{PAGINATION_ENABLED}    = true

# BUILD & TEST COMMANDS
{UI_BUILD_CMD}          = npm run domains:prepare && npm build
{UI_TEST_CMD}           = npm test
{BFF_BUILD_CMD}         = dotnet build Perpaxis.Forge.slnx
{BFF_TEST_CMD}          = dotnet test tests/Perpaxis.Forge.Api.Tests/Perpaxis.Forge.Api.Tests.csproj

# STATUS CODES & VALIDATIONS
{HTTP_ERRORS}           = 401, 403, 404, 412, 428, 500
{CORS_ORIGIN}           = http://localhost:4203
{EMAIL_VALIDATION}      = true
```

---

## EXAMPLE: Fill Variables for Employee Module

```
ENTITY_SINGULAR       = Employee
ENTITY_PLURAL         = Employees
ENTITY_PASCAL         = Employee
ENTITY_CAMEL          = employee
ENTITY_KEBAB          = employee
ENTITY_UPPER          = EMPLOYEE
ENTITY_ROUTE          = /api/v1/fiat/employees

VERTICAL_NAME         = fiat-punto
VERTICAL_SHORT        = fit
UI_REPO_PATH          = C:\Anand\Clarivex\Perpaxis\Forge\punto-frontend
BFF_REPO_PATH         = C:\Anand\Clarivex\Pervaxis\Forge\print-repos
BFF_PROJECT_NAME      = Perpaxis.Fit.FiatPuntoApi
BFF_PROJECT_NAMESPACE = Perpaxis.Fit.FiatPuntoApi
DB_HOST               = fiat-punto-dev-db.cs5ma4k2ms5d.us-east-1.rds.amazonaws.com
DB_PORT               = 15432
DB_NAME               = fiatpunto
DB_SCHEMA             = fiat_punto

UI_DOMAIN_PATH        = punto-frontend/apps/fiat-punto-ui/src/app/domains/employees/
BFF_DOMAIN_PATH       = C:\Anand\Clarivex\Perpaxis\Forge\print-repos\src\Perpaxis.Fit.FiatPuntoApi\Domains\Employees\
BFF_CORE_PATH         = C:\Anand\Clarivex\Perpaxis\Forge\print-repos\src\Perpaxis.Fit.FiatPuntoApi\Domains\Employees\Core\
BFF_MODULE_FILE       = C:\Anand\Clarivex\Perpaxis\Forge\print-repos\src\Perpaxis.Fit.FiatPuntoApi\Domains\Employees\EmployeesModule.cs

DB_MIGRATION_PATH     = C:\Anand\Clarivex\Perpaxis\Forge\print-repos\src\Perpaxis.Fit.FiatPuntoApi\Migrations\

FIELDS: firstName (string), lastName (string), email (string), phone (string), 
        department (enum: HR|Sales|Engineering|Finance|Admin), salary (decimal, optional)
```

---

## PROMPT TEMPLATE (Copy & Replace Variables)

```
Generate a complete full-stack {ENTITY_PASCAL} module for the {VERTICAL_NAME} vertical.

**ENTITY SPECIFICATION:**

Name: {ENTITY_PASCAL}
Plural: {ENTITY_PLURAL}

Fields:
  - firstName: string, required
  - lastName: string, required
  - email: string, required, email validation
  - phone: string, required
  - department: enum [HR, Sales, Engineering, Finance, Admin], required
  - salary: decimal, optional

**WORKSPACE CONFIGURATION:**

Vertical: {VERTICAL_NAME}
Vertical Short: {VERTICAL_SHORT}

UI Repository: {UI_REPO_PATH}
BFF Repository: {BFF_REPO_PATH}
BFF Project: {BFF_PROJECT_NAME}
BFF Namespace: {BFF_PROJECT_NAMESPACE}

Database: {DB_ENGINE}
  - Host: {DB_HOST}
  - Port: {DB_PORT}
  - Database: {DB_NAME}
  - Schema: {DB_SCHEMA}

---

**UI LAYER GENERATION:**

Target Path: {UI_DOMAIN_PATH}

Framework: {UI_FRAMEWORK}
UI Library: {UI_LIBRARY} (not Material)
State Management: {UI_STATE_MGMT} only (no NgRx)
Component Prefix: {UI_COMPONENT_PREFIX}
Pattern: {UI_FILES_COUNT}-file domain pattern

Config Files (4):
  - domain.json
  - domain.config.json
  - routes.ts
  - README.md

Feature Files (8):
  - constants/{ENTITY_CAMEL}.constants.ts
  - contracts/{ENTITY_CAMEL}.model.ts
  - list/api/{ENTITY_CAMEL}.api.ts
  - list/api/{ENTITY_CAMEL}.api.spec.ts
  - list/state/{ENTITY_CAMEL}.state.ts
  - list/state/{ENTITY_CAMEL}.state.spec.ts
  - list/pages/{ENTITY_KEBAB}-list/{ENTITY_KEBAB}-list.component.ts (4 files: ts, html, scss, spec)

Shared Components (6):
  - shared/components/{ENTITY_KEBAB}-form/{ENTITY_KEBAB}-form.component.ts (4 files: ts, html, scss, spec)
  - shared/components/{ENTITY_KEBAB}-status-badge/{ENTITY_KEBAB}-status-badge.component.ts (2 files: ts, spec)

Styling: SCSS with CSS custom properties
Forms: Reactive Forms with validators
HTTP: Inject DOMAIN_HTTP token, error handling for {HTTP_ERRORS}

Build: {UI_BUILD_CMD}
Test: {UI_TEST_CMD}

---

**BFF LAYER GENERATION:**

Target Paths:
  - Domain Root: {BFF_DOMAIN_PATH}
  - Core Module: {BFF_CORE_PATH}
  - Module File: {BFF_MODULE_FILE}

Framework: {BFF_FRAMEWORK} ({BFF_LANGUAGE})
API Endpoint: GET/POST/PUT/DELETE {ENTITY_ROUTE}

Module File Structure:
  - File: {ENTITY_PLURAL}Module.cs at domain root
  - Implements: IDomainModule interface
  - Registers: I{ENTITY_PASCAL}Service, I{ENTITY_PASCAL}Repository
  - Registers: All validators
  - Location: {BFF_DOMAIN_PATH} (NOT inside Core/)
  - Namespace: {BFF_PROJECT_NAMESPACE}.Domains.{ENTITY_PLURAL}

Core Sub-Module Files (inside Core/):
  - Controllers/{ENTITY_PLURAL}Controller.cs
  - Services/I{ENTITY_PASCAL}Service.cs
  - Services/{ENTITY_PASCAL}Service.cs
  - Data/Repositories/I{ENTITY_PASCAL}Repository.cs
  - Data/Repositories/{ENTITY_PASCAL}Repository.cs
  - Data/Entities/{ENTITY_PASCAL}.cs
  - Data/Configurations/{ENTITY_PASCAL}Configuration.cs
  - Contracts/Create{ENTITY_PASCAL}Dto.cs
  - Contracts/Update{ENTITY_PASCAL}Dto.cs
  - Contracts/{ENTITY_PASCAL}Dto.cs
  - Validators/Create{ENTITY_PASCAL}Validator.cs
  - Validators/Update{ENTITY_PASCAL}Validator.cs

Namespaces: All files use {BFF_PROJECT_NAMESPACE}.Domains.{ENTITY_PLURAL}.Core.*

DTOs: Use record + required pattern
Controller: [HttpGet], [HttpPost], [HttpPut], [HttpDelete] attributes
Service: async Task<T> methods
Repository: EF Core DbSet<{ENTITY_PASCAL}> integration
Validation: FluentValidation or built-in validators
Error Handling: Proper HTTP status codes (400, 401, 403, 404, 409, 500)

Build: {BFF_BUILD_CMD}
Test: {BFF_TEST_CMD}

---

**DATABASE LAYER GENERATION:**

Engine: {DB_ENGINE}
Migration Path: {DB_MIGRATION_PATH}
Table Name: {DB_TABLE_NAME}
Schema: {DB_SCHEMA}

Migration File:
  - Timestamp naming: YYYYMMDDHHMMSS_Create{ENTITY_PLURAL}Table.cs
  - Create table: {DB_TABLE_NAME}
  - Fields:
    * id: UUID, primary key
    * firstName: VARCHAR(255), not null
    * lastName: VARCHAR(255), not null
    * email: VARCHAR(255), not null, unique
    * phone: VARCHAR(20), not null
    * department: VARCHAR(50), not null
    * salary: DECIMAL(18,2), nullable
    * createdAt: TIMESTAMP, default current
    * updatedAt: TIMESTAMP, default current
    * tenantId: UUID (multi-tenant support)

EF Core: DbContext mapping, shadow properties for audit fields

---

**FEATURES:**

- Full CRUD operations (Create, Read, Update, Delete)
- List view with pagination ({PAGINATION_SIZE} items per page)
- Create/Edit form with field validation (email validation: {EMAIL_VALIDATION})
- Department status badge component
- Error handling for all HTTP error codes: {HTTP_ERRORS}
- Authentication guard (bearer token) - {AUTH_ENABLED}
- Multi-tenant isolation - {MULTITENANCY_ENABLED}

---

**VALIDATION & QUALITY GATES:**

Before delivery, verify:

**BFF STRUCTURE (CRITICAL):**
- {ENTITY_PLURAL}Module.cs exists at {BFF_DOMAIN_PATH}
- {ENTITY_PLURAL}Module.cs implements IDomainModule
- Core/ subfolder exists at {BFF_CORE_PATH}
- All generated files inside Core/ (Controllers, Services, Data, etc.)
- Namespaces use .Core. pattern: {BFF_PROJECT_NAMESPACE}.Domains.{ENTITY_PLURAL}.Core.*
- Module.cs registers all services and validators

**UI LAYER (20 files):**
- {UI_FILES_COUNT} files generated in {UI_DOMAIN_PATH}
- All .ts files have Clarivex license header
- domain.json valid JSON with required keys
- domain.config.json has apiPath key
- routes.ts exports DOMAIN_ROUTES
- API service injects DOMAIN_HTTP and DOMAIN_OPTIONS
- State uses signal() only (no @Input, no NgRx)
- All components standalone: true
- Zero Material imports (all {UI_LIBRARY})
- Zero 'any' types in TypeScript
- Relative imports with correct depth (no absolute paths)
- Form component has email validator
- Error handling catches {HTTP_ERRORS}
- .spec.ts files present for api, state, components
- Build succeeds: {UI_BUILD_CMD}
- Tests pass: {UI_TEST_CMD}

**BFF LAYER:**
- 8-10 files generated inside {BFF_CORE_PATH}
- All .cs files have Clarivex license header
- DTOs use record + required pattern
- Controller has [HttpGet], [HttpPost], [HttpPut], [HttpDelete]
- Service has async Task<T> methods
- DbSet<{ENTITY_PASCAL}> in DbContext
- Migration file created with correct naming
- Validation on all inputs
- Error handling returns appropriate HTTP status codes
- Build succeeds: {BFF_BUILD_CMD}
- Tests run: {BFF_TEST_CMD}

**INTEGRATION:**
- UI API endpoint matches BFF: {ENTITY_ROUTE}
- TypeScript types match C# DTOs
- Error responses match (401=session, 403=permission, 404=not found, 412=conflict, 428=version required, 500=server error)
- Database migration compatible with {DB_HOST}:{DB_PORT}/{DB_NAME}
- CORS configured for {CORS_ORIGIN}

---

**DELIVERABLES:**

1. {ENTITY_PLURAL}Module.cs at domain root ({BFF_DOMAIN_PATH})
2. All generated source files in Core/ subdirectory ({BFF_CORE_PATH})
3. Database migration file ({DB_MIGRATION_PATH})
4. Build log output ({UI_BUILD_CMD}, {BFF_BUILD_CMD})
5. Test output ({UI_TEST_CMD}, {BFF_TEST_CMD})
6. File manifest (list of all {UI_FILES_COUNT}+ files created)
7. Validation checklist completion status
8. Any errors, warnings, or unresolved dependencies
9. Next steps or blockers

---

**EXECUTION:**

Generate all files now. Apply database migration. Run build and tests. Report complete results.
```

---

## Quick Reference: Variable Mapping

| Variable | Example | Purpose |
|----------|---------|---------|
| `{ENTITY_SINGULAR}` | Employee | Singular entity name |
| `{ENTITY_PLURAL}` | Employees | Plural entity name |
| `{ENTITY_CAMEL}` | employee | camelCase version |
| `{ENTITY_KEBAB}` | employee | kebab-case version |
| `{ENTITY_ROUTE}` | /api/v1/fiat/employees | API endpoint |
| `{VERTICAL_NAME}` | fiat-punto | Vertical project name |
| `{UI_REPO_PATH}` | C:\...\punto-frontend | Full path to UI repo |
| `{BFF_REPO_PATH}` | C:\...\print-repos | Full path to BFF repo |
| `{DB_HOST}` | fiat-punto-dev-db.cs5... | RDS hostname |
| `{DB_SCHEMA}` | fiat_punto | Database schema |

---

## Usage Example

```
# 1. Define variables
ENTITY_SINGULAR = Invoice
ENTITY_PLURAL = Invoices
ENTITY_CAMEL = invoice
ENTITY_ROUTE = /api/v1/fiat/invoices
... (fill all variables)

# 2. Copy entire PROMPT TEMPLATE above

# 3. Replace all {VARIABLE} with actual values:
   {ENTITY_SINGULAR} → Invoice
   {ENTITY_PLURAL} → Invoices
   {ENTITY_CAMEL} → invoice
   {ENTITY_ROUTE} → /api/v1/fiat/invoices
   ... etc

# 4. Paste updated prompt into sub-agent invocation

# 5. Execute
```

---

## For Employee Module (Test Generation)

**Copy this prompt** (with all variables replaced):

```
Generate a complete full-stack Employee module for the fiat-punto vertical.

[Rest of prompt with all {VARIABLE} replaced by actual values]
```

---

**Benefits of this template:**

✅ Reusable for any entity (Invoices, Orders, Products, etc.)  
✅ Consistent variable naming across all generations  
✅ Easier to maintain and update  
✅ Clear what values to pass  
✅ Zero ambiguity  
✅ Scalable for future modules  

