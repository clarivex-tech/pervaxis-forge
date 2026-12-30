# Universal UI/BFF Pattern Summary

**Status**: Complete - Ready for Invoice Module Test  
**Last Updated**: 2026-01-26  
**Next Step**: Test Invoice generation with 4 parameters

---

## What Changed

### Before (Employee Module Issues)
- UI: Flat `list/` structure (not scalable to multi-entity)
- BFF: No clear domain orchestration (no Module.cs)
- UI/BFF patterns inconsistent and undocumented
- Validation: 11 known issues causing failures

### After (Universal Pattern)
- **UI**: Universal pattern for 1+ entities (`{entity}/` folders + `shared/components/`)
- **BFF**: Clear Module.cs + Core/ pattern for all domains
- **Consistency**: Single-entity CRUD and multi-entity complex use same structure
- **Validation**: 11 prevention checks + UI-specific validation
- **Scalability**: Add entities without restructuring

---

## Pattern Rules (TL;DR)

### UI Domain Structure (Universal)
```
domains/{domain}/
├── [4 config files: domain.json, domain.config.json, routes.ts, README.md]
├── {entity1}/                          ← Entity folder (required)
│   ├── api/        [2: service + spec]
│   ├── components/ [5+: form, badge, etc]
│   ├── constants/  [1]
│   ├── contracts/  [1: model]
│   ├── pages/      [1+: list page]
│   ├── state/      [2: state + spec]
│   └── [optional: sources/, utils/]
├── {entity2}/                          ← Entity folder (if multi-entity)
│   └── [same structure as entity1]
└── shared/components/                  ← Domain-wide (created even if empty)
```

**Key principle**: Each entity is self-contained. Shared components live in `shared/`.

### BFF Domain Structure (Already Established)
```
Domains/{Domain}/
├── {Domain}Module.cs                   ← Orchestrator (IDomainModule)
└── Core/                               ← All features here (not flat)
    ├── Controllers/
    ├── Services/
    ├── Data/
    ├── Contracts/
    ├── Constants/
    └── Validators/
```

---

## File References

| Document | Purpose |
|----------|---------|
| `docs/UI_DOMAIN_PATTERN_REFERENCE.md` | UI universal pattern (single & multi-entity) |
| `docs/BFF_DOMAIN_PATTERN_REFERENCE.md` | BFF Module.cs + Core/ pattern |
| `docs/FULLSTACK_GENERATOR_VALIDATION_CHECKLIST.md` | 11 validation checks (11 issues prevented) |
| `.kiro/steering/print-full-stack-generator.md` | Steering file (enforces patterns) |
| `.kiro/prompts/FULLSTACK_GENERATION_UNIVERSAL_PROMPT.md` | 4-parameter prompt template |
| `.kiro/prompts/INVOICE_MODULE_GENERATION.md` | Pre-filled Invoice example |

---

## Quick Validation

After generation, run these:

**UI:**
```bash
npm run domains:prepare && npm run build
# Should succeed with 0 errors
```

**BFF:**
```bash
dotnet build
# Should succeed with 0 errors
```

**Checks:**
- 20 files for single-entity (count them)
- Module.cs present in BFF
- Core/ subfolder in BFF
- domain.json + routes.ts in UI root
- All `.ts` have license headers

---

## Parameters for Invoice Test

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

---

## Examples (Both Patterns)

### Single-Entity (Invoices - 20 files)
```
domains/invoices/
├── domain.json
├── domain.config.json
├── routes.ts
├── README.md
├── invoices/                    ← One entity folder
│   ├── api/
│   │   ├── invoice.api.ts
│   │   └── invoice.api.spec.ts
│   ├── components/
│   │   ├── invoice-form/
│   │   └── invoice-status-badge/
│   ├── constants/
│   │   └── invoice.constants.ts
│   ├── contracts/
│   │   └── invoice.model.ts
│   ├── pages/
│   │   └── invoice-list/
│   └── state/
│       ├── invoice.state.ts
│       └── invoice.state.spec.ts
└── shared/components/           ← Empty for now
```

### Multi-Entity (Workspace - 50+ files)
```
domains/workspace/
├── domain.json
├── domain.config.json
├── routes.ts
├── README.md
├── tasks/                       ← Entity 1
│   ├── api/, components/, ...
├── workspaces/                  ← Entity 2
│   ├── api/, components/, ...
│   ├── sources/                 ← Mock data
│   └── utils/                   ← Helper functions
└── shared/components/           ← Cross-entity components
    └── workspace-mock-controls/
```

---

## 11 Validation Checks (Issues Prevented)

| # | Issue | Layer | Fixed By |
|---|-------|-------|----------|
| 0 | BFF domain structure missing | BFF | Module.cs + Core/ pattern |
| 1 | Template literals escaping | UI | ${} → no escaping |
| 2 | HTML self-closing tags | UI | <tag></tag> → valid syntax |
| 3 | HttpClient wrong interface | UI | DomainHttpV1 injection |
| 4 | C# string escaping | BFF | $" → no escaping |
| 5 | DbContext namespace | BFF | Platform.Data reference |
| 6 | Entity config missing | BFF | IEntityTypeConfiguration class |
| 7 | Headers.Add vs Append | BFF | Response.Headers.Append() |
| 8 | DI services missing | BFF | ServiceCollectionExtensions |
| 9 | CORS not configured | BFF | appsettings AllowedOrigins |
| 10 | Missing using statements | BFF | Complete imports |

---

## Next: Invoice Test

Ready to generate Invoice module?

```bash
# Sub-agent will:
1. Detect namespace from BFF .csproj
2. Detect DB context from actual file
3. Detect CORS origin from appsettings
4. Detect NuGet versions from project
5. Create UI: 20 files in universal pattern
6. Create BFF: Module.cs + Core/ structure
7. Create DB: Migration with IEntityTypeConfiguration
8. Run validation: All 11 checks PASS
9. Run builds: Both pass 0 errors
10. Return ready-to-use code
```

**Command:**
```
Invoke print-full-stack-generator with:
- UI_REPO_PATH: C:\Anand\Clarivex\Pervaxis\Forge\punto-frontend
- BFF_REPO_PATH: C:\Anand\Clarivex\Pervaxis\Forge\print-repos
- MODULE_NAME: invoices
- FIELDS_SPEC: [Invoice fields as above]
```

---

**Status**: ✅ Ready to Test  
**Confidence**: High (patterns proven with Workspaces + Employees)  
**Risk**: Low (validation prevents all 11 known issues)
