# Full-Stack Generation Prompt - Generic Template

**Purpose**: Universal prompt for any entity full-stack generation  
**Version**: 1.0  
**Status**: Ready for parameterization

---

## INSTRUCTIONS: How to Use

1. **Copy the PROMPT TEMPLATE below** (entire section)
2. **Replace ALL `{VARIABLE}` placeholders** with your values
3. **Paste into sub-agent invocation**
4. **Execute**

---

## VARIABLES TO REPLACE

| Placeholder | Example | Description |
|---|---|---|
| `{ENTITY_SINGULAR}` | Employee | Singular noun, PascalCase |
| `{ENTITY_PLURAL}` | Employees | Plural noun, PascalCase |
| `{ENTITY_LOWER}` | employee | Singular noun, lowercase |
| `{ENTITY_LOWER_PLURAL}` | employees | Plural noun, lowercase |
| `{ENTITY_KEBAB}` | employee | kebab-case (for files/routes) |
| `{VERTICAL}` | fiat-punto | Vertical project name (kebab-case) |
| `{VERTICAL_SHORT}` | fit | 3-letter abbreviation |
| `{UI_REPO_PATH}` | C:\...\punto-frontend | Full Windows path to UI repo |
| `{BFF_REPO_PATH}` | C:\...\print-repos | Full Windows path to BFF repo |
| `{BFF_PROJECT}` | Perpaxis.Fit.FiatPuntoApi | .NET project name |
| `{BFF_NAMESPACE}` | Perpaxis.Fit.FiatPuntoApi | .NET namespace (usually same as project) |
| `{DB_HOST}` | fiat-punto-dev-db.cs5ma4k2ms5d.us-east-1.rds.amazonaws.com | RDS hostname |
| `{DB_PORT}` | 15432 | RDS port |
| `{DB_NAME}` | fiatpunto | Database name |
| `{DB_SCHEMA}` | fiat_punto | Schema name |
| `{FIELDS_SPEC}` | firstName (string), lastName (string), email (string) | Comma-separated field list |
| `{ENDPOINT}` | /api/v1/fiat/employees | API endpoint (kebab-case plural) |
| `{PREFIX}` | fit | Angular component prefix |
| `{PAGINATION_SIZE}` | 20 | Items per page |
| `{CORS_ORIGIN}` | http://localhost:4203 | UI origin for CORS |
| `{HTTP_ERRORS}` | 401, 403, 404, 412, 428, 500 | Error codes to handle |

---

## PROMPT TEMPLATE (Copy & Replace Variables)

```
Generate a complete full-stack {ENTITY_SINGULAR} module for the {VERTICAL} vertical.

**ENTITY SPECIFICATION:**

Name: {ENTITY_SINGULAR}
Plural: {ENTITY_PLURAL}

Fields:
{FIELDS_SPEC}

---

**WORKSPACE CONFIGURATION:**

Vertical: {VERTICAL}
Vertical Short: {VERTICAL_SHORT}

Repositories:
  - UI: {UI_REPO_PATH}
  - BFF: {BFF_REPO_PATH}

BFF Configuration:
  - Project: {BFF_PROJECT}
  - Namespace: {BFF_NAMESPACE}

Database:
  - Engine: PostgreSQL
  - Host: {DB_HOST}
  - Port: {DB_PORT}
  - Database: {DB_NAME}
  - Schema: {DB_SCHEMA}

---

**UI LAYER GENERATION:**

Target Path: {UI_REPO_PATH}/apps/{VERTICAL}-ui/src/app/domains/{ENTITY_LOWER_PLURAL}/

Framework: Angular 21
UI Library: PrimeNG (not Material)
State Management: Signals only (no NgRx)
Component Prefix: {PREFIX}

Structure (20 files):
  - Config (4 files): domain.json, domain.config.json, routes.ts, README.md
  - Constants (1 file): {ENTITY_LOWER}.constants.ts
  - Contracts (1 file): {ENTITY_LOWER}.model.ts
  - List Feature (8 files):
    * api/{ENTITY_LOWER}.api.ts
    * api/{ENTITY_LOWER}.api.spec.ts
    * state/{ENTITY_LOWER}.state.ts
    * state/{ENTITY_LOWER}.state.spec.ts
    * pages/{ENTITY_KEBAB}-list/{ENTITY_KEBAB}-list.component.ts
    * pages/{ENTITY_KEBAB}-list/{ENTITY_KEBAB}-list.component.html
    * pages/{ENTITY_KEBAB}-list/{ENTITY_KEBAB}-list.component.scss
    * pages/{ENTITY_KEBAB}-list/{ENTITY_KEBAB}-list.component.spec.ts
  - Shared Components (6 files):
    * shared/components/{ENTITY_KEBAB}-form/{ENTITY_KEBAB}-form.component.ts
    * shared/components/{ENTITY_KEBAB}-form/{ENTITY_KEBAB}-form.component.html
    * shared/components/{ENTITY_KEBAB}-form/{ENTITY_KEBAB}-form.component.scss
    * shared/components/{ENTITY_KEBAB}-form/{ENTITY_KEBAB}-form.component.spec.ts
    * shared/components/{ENTITY_KEBAB}-status-badge/{ENTITY_KEBAB}-status-badge.component.ts
    * shared/components/{ENTITY_KEBAB}-status-badge/{ENTITY_KEBAB}-status-badge.component.spec.ts

Requirements:
  - All .ts files: Clarivex license header
  - All components: standalone: true
  - Forms: Reactive Forms with validators
  - HTTP: Inject DOMAIN_HTTP token
  - Error handling: Catch {HTTP_ERRORS}
  - Styling: SCSS with CSS custom properties
  - No Material imports (all PrimeNG)
  - No 'any' types
  - Relative imports only (no absolute paths)

Build: npm run domains:prepare && npm build
Test: npm test

---

**BFF LAYER GENERATION:**

Target Paths:
  - Domain Root: {BFF_REPO_PATH}/src/{BFF_PROJECT}/Domains/{ENTITY_PLURAL}/
  - Core Module: {BFF_REPO_PATH}/src/{BFF_PROJECT}/Domains/{ENTITY_PLURAL}/Core/
  - Module File: {BFF_REPO_PATH}/src/{BFF_PROJECT}/Domains/{ENTITY_PLURAL}/{ENTITY_PLURAL}Module.cs

Framework: .NET 10 (C#)
API Endpoint: {ENDPOINT}

MANDATORY: Domain Module File
  - File: {ENTITY_PLURAL}Module.cs
  - Location: Domain root (NOT inside Core/)
  - Namespace: {BFF_NAMESPACE}.Domains.{ENTITY_PLURAL}
  - Implements: IDomainModule interface
  - Registers:
    * I{ENTITY_SINGULAR}Service, {ENTITY_SINGULAR}Service (AddScoped)
    * I{ENTITY_SINGULAR}Repository, {ENTITY_SINGULAR}Repository (AddScoped)
    * All validators (AddScoped)
    * Chat tools if applicable (TryAddEnumerable)
    * TimeProvider.System (TryAddSingleton)

Core Sub-Module Files (inside Core/):
  - Controllers/{ENTITY_PLURAL}Controller.cs
    * GET /{ENTITY_KEBAB} → List all
    * GET /{ENTITY_KEBAB}/{id} → Get by ID
    * POST /{ENTITY_KEBAB} → Create
    * PUT /{ENTITY_KEBAB}/{id} → Update
    * DELETE /{ENTITY_KEBAB}/{id} → Delete
  - Services/I{ENTITY_SINGULAR}Service.cs + {ENTITY_SINGULAR}Service.cs
    * async Task<{ENTITY_SINGULAR}Response> GetAsync(Guid id, CancellationToken)
    * async Task<{ENTITY_SINGULAR}PageResponse> ListAsync({ENTITY_SINGULAR}ListRequest, CancellationToken)
    * async Task<{ENTITY_SINGULAR}Response> CreateAsync(Create{ENTITY_SINGULAR}Request, CancellationToken)
    * async Task<{ENTITY_SINGULAR}Response> UpdateAsync(Guid id, Guid version, Update{ENTITY_SINGULAR}Request, CancellationToken)
  - Data/Repositories/I{ENTITY_SINGULAR}Repository.cs + {ENTITY_SINGULAR}Repository.cs
    * Task<{ENTITY_SINGULAR}?> GetByIdAsync(Guid id, CancellationToken)
    * Task<IReadOnlyList<{ENTITY_SINGULAR}>> ListAsync(int skip, int take, CancellationToken)
    * Task<int> CountAsync(CancellationToken)
    * Task AddAsync({ENTITY_SINGULAR} entity, CancellationToken)
    * Task UpdateAsync({ENTITY_SINGULAR} entity, CancellationToken)
  - Data/Entities/{ENTITY_SINGULAR}.cs
    * record or class with required/? properties
    * Id, CreatedAt, UpdatedAt, TenantId (init)
    * Other fields (set allowed)
  - Data/Configurations/{ENTITY_SINGULAR}Configuration.cs
    * Implements IEntityTypeConfiguration<{ENTITY_SINGULAR}>
    * Table: {ENTITY_LOWER_PLURAL} in schema {DB_SCHEMA}
    * Primary key, indexes, field mappings
  - Contracts/Create{ENTITY_SINGULAR}Request.cs
  - Contracts/Update{ENTITY_SINGULAR}Request.cs
  - Contracts/{ENTITY_SINGULAR}Response.cs
  - Contracts/{ENTITY_SINGULAR}PageResponse.cs
  - Validators/Create{ENTITY_SINGULAR}Validator.cs
  - Validators/Update{ENTITY_SINGULAR}Validator.cs

Namespaces: All files use {BFF_NAMESPACE}.Domains.{ENTITY_PLURAL}.Core.*

Code Style:
  - DTOs: record + required pattern
  - All methods: async Task<T>
  - License header: Clarivex (all files)
  - EF Core: DbSet<{ENTITY_SINGULAR}> integration
  - Validation: FluentValidation
  - Error responses: Appropriate HTTP status codes
  - CORS: Configured for {CORS_ORIGIN}
  - Auth: [AllowAnonymous] for dev (bypass Authorize)

Build: dotnet build {BFF_PROJECT}.slnx
Test: dotnet test tests/{BFF_PROJECT}.Tests/{BFF_PROJECT}.Tests.csproj

---

**DATABASE LAYER GENERATION:**

Engine: PostgreSQL
Migration Path: {BFF_REPO_PATH}/src/{BFF_PROJECT}/Migrations/

Migration File:
  - Naming: YYYYMMDDHHMMSS_Create{ENTITY_PLURAL}Table.cs
  - Create table: {ENTITY_LOWER_PLURAL}
  - Schema: {DB_SCHEMA}

Table Structure:
  - id: UUID, primary key
  - firstName: VARCHAR(255), not null
  - lastName: VARCHAR(255), not null
  - email: VARCHAR(255), not null, unique
  - phone: VARCHAR(20), not null
  - department: VARCHAR(50), not null
  - salary: DECIMAL(18,2), nullable
  - createdAt: TIMESTAMP, default current_timestamp
  - updatedAt: TIMESTAMP, default current_timestamp
  - tenantId: UUID, not null (multi-tenant)

EF Core Configuration:
  - Configure in {ENTITY_SINGULAR}Configuration.cs
  - Add to DbContext.OnModelCreating()
  - Indexes: (tenantId, id), (email), (department), (createdAt)

---

**VALIDATION BEFORE DELIVERY (CRITICAL):**

**BFF Structure:**
  ✅ {ENTITY_PLURAL}Module.cs exists at domain root
  ✅ {ENTITY_PLURAL}Module.cs implements IDomainModule
  ✅ Core/ subfolder exists with all files inside
  ✅ All namespaces use .Core. pattern
  ✅ Module.cs registers all services

**UI Layer (20 files):**
  ✅ All files in correct path: {UI_REPO_PATH}/apps/{VERTICAL}-ui/src/app/domains/{ENTITY_LOWER_PLURAL}/
  ✅ License headers on all .ts files
  ✅ domain.json valid, has apiPath key
  ✅ routes.ts exports DOMAIN_ROUTES
  ✅ API service injects DOMAIN_HTTP
  ✅ State uses signal() only
  ✅ All components standalone: true
  ✅ Zero Material imports (all PrimeNG)
  ✅ Zero 'any' types
  ✅ Error handling catches {HTTP_ERRORS}
  ✅ .spec.ts files present
  ✅ Build succeeds: npm run domains:prepare && npm build
  ✅ Tests pass: npm test

**BFF Layer:**
  ✅ 10+ files in {BFF_REPO_PATH}/src/{BFF_PROJECT}/Domains/{ENTITY_PLURAL}/Core/
  ✅ License headers on all .cs files
  ✅ DTOs use record + required
  ✅ Controller has [HttpGet], [HttpPost], [HttpPut], [HttpDelete]
  ✅ Service has async Task<T> methods
  ✅ DbSet<{ENTITY_SINGULAR}> in DbContext
  ✅ Migration file created
  ✅ Build succeeds: dotnet build {BFF_PROJECT}.slnx
  ✅ Tests run: dotnet test

**Integration:**
  ✅ UI endpoint matches BFF: {ENDPOINT}
  ✅ CORS configured: {CORS_ORIGIN}
  ✅ Error codes handled: {HTTP_ERRORS}

---

**DELIVERABLES:**

1. {ENTITY_PLURAL}Module.cs at domain root
2. All Core/ files (10+ .cs files)
3. Database migration file
4. All 20 UI files with correct structure
5. Build output logs
6. Test output logs
7. File manifest (count and list)
8. Validation checklist status
9. Any errors or blockers

---

**EXECUTION:**

Generate all files now. Apply database migration. Run builds and tests. Report results.
```

---

## QUICK START: Employee Module Example

**Variables for Employee:**
```
ENTITY_SINGULAR = Employee
ENTITY_PLURAL = Employees
ENTITY_LOWER = employee
ENTITY_LOWER_PLURAL = employees
ENTITY_KEBAB = employee
VERTICAL = fiat-punto
VERTICAL_SHORT = fit
UI_REPO_PATH = C:\Anand\Clarivex\Perpaxis\Forge\punto-frontend
BFF_REPO_PATH = C:\Anand\Clarivex\Perpaxis\Forge\print-repos
BFF_PROJECT = Perpaxis.Fit.FiatPuntoApi
BFF_NAMESPACE = Perpaxis.Fit.FiatPuntoApi
DB_HOST = fiat-punto-dev-db.cs5ma4k2ms5d.us-east-1.rds.amazonaws.com
DB_PORT = 15432
DB_NAME = fiatpunto
DB_SCHEMA = fiat_punto
FIELDS_SPEC = firstName (string, required), lastName (string, required), email (string, required, email validation), phone (string, required), department (enum: HR|Sales|Engineering|Finance|Admin, required), salary (decimal, optional)
ENDPOINT = /api/v1/fiat/employees
PREFIX = fit
PAGINATION_SIZE = 20
CORS_ORIGIN = http://localhost:4203
HTTP_ERRORS = 401, 403, 404, 412, 428, 500
```

---

## QUICK START: Invoice Module Example

**Variables for Invoice:**
```
ENTITY_SINGULAR = Invoice
ENTITY_PLURAL = Invoices
ENTITY_LOWER = invoice
ENTITY_LOWER_PLURAL = invoices
ENTITY_KEBAB = invoice
VERTICAL = fiat-punto
VERTICAL_SHORT = fit
...
FIELDS_SPEC = amount (decimal, required), description (string), status (enum: pending|paid|overdue, required), dueDate (date, required), clientId (uuid, required)
ENDPOINT = /api/v1/fiat/invoices
...
```

---

## Usage Steps

1. **Choose your entity** (Employee, Invoice, Order, etc.)
2. **Fill in all VARIABLES** from the table above
3. **Copy PROMPT TEMPLATE section**
4. **Replace all {VARIABLE} with your values**
5. **Paste into sub-agent invocation**
6. **Execute**

---

**Result**: Universal, reusable, parameter-driven generation prompt. ✅
