# Full-Stack Generation - Simple 4-Parameter Prompt

**Purpose**: Ultra-simple, 4-input full-stack module generation  
**Version**: 2.0  
**Status**: Updated with path placeholders  
**Last Updated**: 2026-12-28

---

## ⚠️ IMPORTANT: Path Substitution

This template uses **placeholder paths**. You MUST replace them with your actual repository locations before using.

---

## STEP 1: DEFINE YOUR 4 PARAMETERS

Identify your repository paths, then fill in these 4 values:

```
{UI_REPO_PATH}      = <your-ui-repository-path>
{BFF_REPO_PATH}     = <your-bff-repository-path>
{MODULE_NAME}       = <your-entity-name>
{FIELDS_SPEC}       = <your-field-specifications>
```

**What each means:**
- `{UI_REPO_PATH}`: Full path to your Angular/UI project root
- `{BFF_REPO_PATH}`: Full path to your .NET/BFF project root
- `{MODULE_NAME}`: Entity name (e.g., Employee, Invoice, Product)
- `{FIELDS_SPEC}`: Field definitions with types and constraints

**Example values (replace with yours):**
```
{UI_REPO_PATH}      = C:\Users\YourName\Projects\fiat-punto-ui
{BFF_REPO_PATH}     = C:\Users\YourName\Projects\fiat-punto-bff
{MODULE_NAME}       = Employee
{FIELDS_SPEC}       = firstName (string, required), lastName (string, required), email (string, required, email validation), phone (string, required), department (enum: HR|Sales|Engineering|Finance|Admin, required), salary (decimal, optional)
```

---

## STEP 2: COPY & USE THIS PROMPT

Replace the 4 `{VARIABLE}` placeholders above, then copy-paste this entire prompt to the sub-agent:

---

```
Generate a complete full-stack {MODULE_NAME} module for the vertical.

**INPUT PARAMETERS:**

UI Repository Path: {UI_REPO_PATH}
BFF Repository Path: {BFF_REPO_PATH}
Module Name: {MODULE_NAME}
Fields: {FIELDS_SPEC}

**INSTRUCTIONS FOR SUB-AGENT:**

1. AUTO-DISCOVER from paths:
   - Scan {UI_REPO_PATH} to detect vertical name, app structure
   - Scan {BFF_REPO_PATH} to detect project name, namespace, database config from appsettings.Development.json
   - Extract: DB host, port, database name, schema

2. AUTO-DERIVE from module name:
   - Singular: {MODULE_NAME}
   - Plural: {MODULE_NAME}s (or appropriate plural)
   - Lowercase: {lowercase MODULE_NAME}
   - Kebab-case: {lowercase MODULE_NAME}
   - Route: /api/v1/{vertical}/{lowercase MODULE_NAME_plural}
   - Namespaces: {BFF_NAMESPACE}.Domains.{MODULE_NAME_PLURAL}.Core.*

3. GENERATE FULL-STACK:

**UI LAYER (20 files):**
   - Target: {UI_REPO_PATH}/apps/{VERTICAL}-ui/src/app/domains/{MODULE_NAME_LOWER_PLURAL}/
   - Framework: Angular 21, PrimeNG, Signals only
   - Structure: domain.json, routes.ts, constants, contracts, list feature (8 files), form component (4 files), status-badge (2 files)
   - All .ts files: Clarivex license header
   - All components: standalone: true
   - API: Inject DOMAIN_HTTP token
   - Errors: Handle 401, 403, 404, 412, 428, 500
   - Build: npm run domains:prepare && npm build
   - Test: npm test

**BFF LAYER:**
   - Target Domain: {BFF_REPO_PATH}/src/{BFF_PROJECT_NAME}/Domains/{MODULE_NAME_PLURAL}/
   - Target Core: {BFF_REPO_PATH}/src/{BFF_PROJECT_NAME}/Domains/{MODULE_NAME_PLURAL}/Core/
   - Framework: .NET 10, C#
   
   MANDATORY FILES (at domain root):
   - {MODULE_NAME_PLURAL}Module.cs
     * Implements: IDomainModule
     * Registers: I{MODULE_NAME}Service, I{MODULE_NAME}Repository, all validators
     * Namespace: {BFF_NAMESPACE}.Domains.{MODULE_NAME_PLURAL}
     * Location: Domain root (NOT inside Core/)
   
   CORE SUB-MODULE FILES (inside Core/):
   - Controllers/{MODULE_NAME_PLURAL}Controller.cs
   - Services/I{MODULE_NAME}Service.cs + {MODULE_NAME}Service.cs
   - Data/Repositories/I{MODULE_NAME}Repository.cs + {MODULE_NAME}Repository.cs
   - Data/Entities/{MODULE_NAME}.cs
   - Data/Configurations/{MODULE_NAME}Configuration.cs
   - Contracts: Create{MODULE_NAME}Request.cs, Update{MODULE_NAME}Request.cs, {MODULE_NAME}Response.cs, {MODULE_NAME}PageResponse.cs
   - Validators: Create{MODULE_NAME}Validator.cs, Update{MODULE_NAME}Validator.cs
   
   Code Style:
   - All .cs files: Clarivex license header
   - DTOs: record + required pattern
   - Methods: async Task<T>
   - Namespaces: {BFF_NAMESPACE}.Domains.{MODULE_NAME_PLURAL}.Core.*
   - Validation: FluentValidation
   - CORS: http://localhost:4203
   - Auth: [AllowAnonymous] for dev
   - Build: dotnet build {BFF_PROJECT_NAME}.slnx
   - Test: dotnet test

**DATABASE LAYER:**
   - Engine: PostgreSQL
   - Connection: Read from appsettings.Development.json
   - Migration: {TIMESTAMP}_Create{MODULE_NAME_PLURAL}Table.cs
   - Table: {MODULE_NAME_LOWER_PLURAL} in schema {DB_SCHEMA}
   - EF Core: Entity configuration, DbSet mapping

4. VALIDATION BEFORE DELIVERY:
   ✅ {MODULE_NAME_PLURAL}Module.cs at domain root
   ✅ Core/ subfolder with all files inside
   ✅ Namespaces use .Core. pattern
   ✅ 20 UI files generated
   ✅ All license headers present
   ✅ Database migration created
   ✅ Build succeeds: npm build, dotnet build
   ✅ Tests run: npm test, dotnet test

5. DELIVERABLES:
   - All generated source files (UI + BFF + DB)
   - Build logs
   - Test logs
   - File manifest
   - Validation status

**EXECUTION:**

Generate all files now. Report results with file count, build status, and any errors.
```

---

## EXAMPLES

> **Important**: These examples still use `<placeholders>`. Replace with your actual paths before executing.

### Example 1: Employee Module

Substitute your paths:
```
{UI_REPO_PATH}      = <your-ui-repo-path>
{BFF_REPO_PATH}     = <your-bff-repo-path>
{MODULE_NAME}       = Employee
{FIELDS_SPEC}       = firstName (string, required), lastName (string, required), email (string, required, email validation), phone (string, required), department (enum: HR|Sales|Engineering|Finance|Admin, required), salary (decimal, optional)
```

**Real example (Linux):**
```
{UI_REPO_PATH}      = /home/developer/projects/fiat-punto-ui
{BFF_REPO_PATH}     = /home/developer/projects/fiat-punto-bff
{MODULE_NAME}       = Employee
{FIELDS_SPEC}       = firstName (string, required), lastName (string, required), email (string, required, email validation), phone (string, required), department (enum: HR|Sales|Engineering|Finance|Admin, required), salary (decimal, optional)
```

**Real example (Windows):**
```
{UI_REPO_PATH}      = C:\Users\Developer\repos\fiat-punto-ui
{BFF_REPO_PATH}     = C:\Users\Developer\repos\fiat-punto-bff
{MODULE_NAME}       = Employee
{FIELDS_SPEC}       = firstName (string, required), lastName (string, required), email (string, required, email validation), phone (string, required), department (enum: HR|Sales|Engineering|Finance|Admin, required), salary (decimal, optional)
```

### Example 2: Invoice Module

Substitute your paths:
```
{UI_REPO_PATH}      = <your-ui-repo-path>
{BFF_REPO_PATH}     = <your-bff-repo-path>
{MODULE_NAME}       = Invoice
{FIELDS_SPEC}       = amount (decimal, required), description (string, optional), status (enum: pending|paid|overdue, required), dueDate (date, required), clientId (uuid, required)
```

### Example 3: Product Module

Substitute your paths:
```
{UI_REPO_PATH}      = <your-ui-repo-path>
{BFF_REPO_PATH}     = <your-bff-repo-path>
{MODULE_NAME}       = Product
{FIELDS_SPEC}       = name (string, required), sku (string, required, unique), description (string, optional), price (decimal, required), category (enum: Electronics|Clothing|Food|Other, required), stock (int, required)
```

---

## HOW TO USE

1. **Identify your repository paths** (ask your team or check your filesystem)
2. **Choose your entity** (Employee, Invoice, Product, etc.)
3. **Fill in the 4 parameters** with your actual values (not placeholders)
4. **Copy the PROMPT** (the code block above)
5. **Replace all `{VARIABLE}` placeholders** with your filled values
6. **Paste into sub-agent invocation**
7. **Execute**

---

## ✅ CHECKLIST BEFORE EXECUTING

- [ ] `{UI_REPO_PATH}` is replaced with your actual UI repo path (not `<placeholder>`)
- [ ] `{BFF_REPO_PATH}` is replaced with your actual BFF repo path (not `<placeholder>`)
- [ ] `{MODULE_NAME}` is replaced with your entity name (not `<placeholder>`)
- [ ] `{FIELDS_SPEC}` is replaced with your field definitions (not `<placeholder>`)
- [ ] Paths exist and are accessible on your machine
- [ ] Paths use the same path style as your OS (backslashes on Windows, forward slashes on Linux/Mac)

---

## PATH REFERENCE

| Placeholder | What It Is | Windows Example | Linux Example |
|---|---|---|---|
| `{UI_REPO_PATH}` | Frontend repository root | `C:\Users\Dev\repos\fiat-punto-ui` | `/home/dev/repos/fiat-punto-ui` |
| `{BFF_REPO_PATH}` | Backend repository root | `C:\Users\Dev\repos\fiat-punto-bff` | `/home/dev/repos/fiat-punto-bff` |
| `{MODULE_NAME}` | Entity name (singular) | `Employee` | `Employee` |
| `{FIELDS_SPEC}` | Field definitions | `name (string, required)...` | `name (string, required)...` |

---

## THAT'S IT!

Just 4 parameters. Everything else is auto-detected or standard Forge conventions.

Simple. Powerful. Reusable.

---

## TROUBLESHOOTING

**Q: I get "path not found" error**  
A: Check that your `{UI_REPO_PATH}` and `{BFF_REPO_PATH}` are correct and exist on your machine.

**Q: Sub-agent can't find repository files**  
A: Make sure paths use correct separators for your OS (backslash `\` on Windows, forward slash `/` on Linux/Mac).

**Q: Which path should I use?**  
A: The root directory of each repository. For UI, it should contain `src/`, `package.json`, etc. For BFF, it should contain `src/`, `.sln` or `.slnx` files, etc.
