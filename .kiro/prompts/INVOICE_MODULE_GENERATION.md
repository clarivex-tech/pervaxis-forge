# Invoice Module - Full-Stack Generation Ready

**Status**: Parameters pre-filled, ready to invoke sub-agent  
**Date**: 2026-01-26  
**Test Module**: Invoice (new test after Core/ standardization)

---

## PARAMETERS (All 4 Pre-Filled)

```
{UI_REPO_PATH}      = C:\Anand\Clarivex\Perpaxis\Forge\punto-frontend
{BFF_REPO_PATH}     = C:\Anand\Clarivex\Perpaxis\Forge\print-repos
{MODULE_NAME}       = Invoice
{FIELDS_SPEC}       = amount (decimal, required), description (string, optional), status (enum: pending|paid|overdue|cancelled, required), dueDate (date, required), issueDate (date, required), clientId (uuid, required)
```

---

## READY-TO-USE PROMPT

Copy-paste this entire prompt to sub-agent (no replacements needed):

```
Generate a complete full-stack Invoice module for the vertical.

**INPUT PARAMETERS:**

UI Repository Path: C:\Anand\Clarivex\Perpaxis\Forge\punto-frontend
BFF Repository Path: C:\Anand\Clarivex\Perpaxis\Forge\print-repos
Module Name: Invoice
Fields: amount (decimal, required), description (string, optional), status (enum: pending|paid|overdue|cancelled, required), dueDate (date, required), issueDate (date, required), clientId (uuid, required)

**INSTRUCTIONS FOR SUB-AGENT:**

1. AUTO-DISCOVER from paths:
   - Scan C:\Anand\Clarivex\Perpaxis\Forge\punto-frontend to detect vertical name, app structure
   - Scan C:\Anand\Clarivex\Perpaxis\Forge\print-repos to detect project name, namespace, database config from appsettings.Development.json
   - Extract: DB host, port, database name, schema

2. AUTO-DERIVE from module name:
   - Singular: Invoice
   - Plural: Invoices
   - Lowercase: invoice
   - Kebab-case: invoice
   - Route: /api/v1/{vertical}/invoices
   - Namespaces: {BFF_NAMESPACE}.Domains.Invoices.Core.*

3. GENERATE FULL-STACK:

**UI LAYER (20 files):**
   - Target: C:\Anand\Clarivex\Perpaxis\Forge\punto-frontend/apps/{VERTICAL}-ui/src/app/domains/invoices/
   - Framework: Angular 21, PrimeNG, Signals only
   - Structure: domain.json, routes.ts, constants, contracts, list feature (8 files), form component (4 files), status-badge (2 files)
   - All .ts files: Clarivex license header
   - All components: standalone: true
   - API: Inject DOMAIN_HTTP token
   - Errors: Handle 401, 403, 404, 412, 428, 500
   - Build: npm run domains:prepare && npm build
   - Test: npm test

**BFF LAYER:**
   - Target Domain: C:\Anand\Clarivex\Perpaxis\Forge\print-repos/src/{BFF_PROJECT_NAME}/Domains/Invoices/
   - Target Core: C:\Anand\Clarivex\Perpaxis\Forge\print-repos/src/{BFF_PROJECT_NAME}/Domains/Invoices/Core/
   - Framework: .NET 10, C#
   
   MANDATORY FILES (at domain root):
   - InvoicesModule.cs
     * Implements: IDomainModule
     * Registers: IInvoiceService, IInvoiceRepository, all validators
     * Namespace: {BFF_NAMESPACE}.Domains.Invoices
     * Location: Domain root (NOT inside Core/)
   
   CORE SUB-MODULE FILES (inside Core/):
   - Controllers/InvoicesController.cs
   - Services/IInvoiceService.cs + InvoiceService.cs
   - Data/Repositories/IInvoiceRepository.cs + InvoiceRepository.cs
   - Data/Entities/Invoice.cs
   - Data/Configurations/InvoiceConfiguration.cs
   - Contracts: CreateInvoiceRequest.cs, UpdateInvoiceRequest.cs, InvoiceResponse.cs, InvoicePageResponse.cs
   - Validators: CreateInvoiceValidator.cs, UpdateInvoiceValidator.cs
   
   Code Style:
   - All .cs files: Clarivex license header
   - DTOs: record + required pattern
   - Methods: async Task<T>
   - Namespaces: {BFF_NAMESPACE}.Domains.Invoices.Core.*
   - Validation: FluentValidation
   - CORS: http://localhost:4203
   - Auth: [AllowAnonymous] for dev
   - Build: dotnet build {BFF_PROJECT_NAME}.slnx
   - Test: dotnet test

**DATABASE LAYER:**
   - Engine: PostgreSQL
   - Connection: Read from appsettings.Development.json
   - Migration: {TIMESTAMP}_CreateInvoicesTable.cs
   - Table: invoices in schema {DB_SCHEMA}
   - EF Core: Entity configuration, DbSet mapping

4. VALIDATION BEFORE DELIVERY:
   ✅ InvoicesModule.cs at domain root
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

## NEXT STEP

**Ready to generate?** This prompt is **100% ready to invoke**.

Just say "YES" and I will:
1. Invoke the sub-agent with this exact prompt
2. Monitor generation
3. Report results
4. Verify structure matches new standards (Module.cs + Core/)
5. Run builds and tests
6. Confirm success

**Should we test this Invoice module now?** (YES/NO)
