
# UI Domain Generator Tuning
**Steering for print-ui-module-generator Agent in Perpaxis Workspace**

**Purpose:** Enable the UI generator to scaffold Perpaxis domain-based modules for verticals  
**Status:** Reference implementation ready; generator tuning in progress  
**Reference:** Customers domain in `C:\Anand\Practices\Play Around\frappe\fiat-punto-ui\apps\fiat-punto-ui\src\app\domains\customers\`

---

## When This Applies

You are being asked to:
- Generate a **new UI domain** for a Perpaxis vertical (e.g., fiat-punto-ui, fit-vertical, etc.)
- Not: Generate features for Forge Launchpad (use existing Launchpad mode for that)

**Signal phrases:**
- "Generate a {Entity} UI domain for {verticalProject}"
- "Create a {Entity} module for the Fit vertical"
- "Scaffold a {Entity} feature following Perpaxis domain pattern"

---

## Essential Docs (Read in Order)

1. **docs/UI_DOMAIN_PATTERN_REFERENCE.md** ← Start here (the reference)
   - Learn the structure
   - See all 20 files
   - Understand naming rules

2. **docs/UI_GENERATOR_INSTRUCTIONS.md** ← Then this (step-by-step)
   - File content specs
   - Naming conventions
   - Validation checklist

3. **docs/UI_GENERATOR_GAP_ANALYSIS.md** ← Understand why
   - What changed from Launchpad
   - 10 essential changes
   - Why each matters

4. **docs/UI_GENERATOR_TUNING_SUMMARY.md** ← High-level overview
   - What to update
   - Success criteria
   - Next steps

---

## The 20-File Blueprint (Universal Pattern)

You must generate exactly 20 files in this structure (single-entity example):

```
domains/{domain}/
├── [4 config files at root]
│   ├── domain.json
│   ├── domain.config.json
│   ├── routes.ts
│   └── README.md
├── {entity}/                           ← Entity folder (singular)
│   ├── api/
│   │   ├── {entity}.api.ts [1]
│   │   └── {entity}.api.spec.ts [1]
│   ├── components/
│   │   ├── {entity}-form/
│   │   │   ├── {entity}-form.component.ts [1]
│   │   │   ├── {entity}-form.component.html [1]
│   │   │   ├── {entity}-form.component.scss [1]
│   │   │   └── {entity}-form.component.spec.ts [1]
│   │   └── {entity}-status-badge/
│   │       ├── {entity}-status-badge.component.ts [1]
│   │       └── {entity}-status-badge.component.spec.ts [1]
│   ├── constants/
│   │   └── {entity}.constants.ts [1]
│   ├── contracts/
│   │   └── {entity}.model.ts [1]
│   ├── pages/
│   │   └── {entity}-list/
│   │       ├── {entity}-list.component.ts [1]
│   │       ├── {entity}-list.component.html [1]
│   │       ├── {entity}-list.component.scss [1]
│   │       └── {entity}-list.component.spec.ts [1]
│   └── state/
│       ├── {entity}.state.ts [1]
│       └── {entity}.state.spec.ts [1]
└── shared/
    └── components/                     ← Placeholder for cross-entity components

TOTAL: 20 files (single-entity) + 1 placeholder
```

**Key Changes from Old Pattern:**
- Entity folder: `{domain}/{entity}/` (not `{domain}/list/`)
- No duplicate folder nesting
- All entity files directly under `{entity}/` subfolder
- `shared/components/` exists even if empty (ready for multi-entity)

---

## Mode Decision (Simple Rule)

**Question: Is this for Forge Launchpad?**

- **Yes** → Use LAUNCHPAD MODE (existing behavior)
- **No** (vertical project like fiat-punto-ui) → Use VERTICAL DOMAIN MODE

**How to detect:**
- Request mentions: "fiat-punto-ui", "fit-vertical", "vertical project" → VERTICAL DOMAIN MODE
- Request mentions: "Launchpad", "Forge main app", "main wizard" → LAUNCHPAD MODE

---

## VERTICAL DOMAIN MODE Checklist

When you're in VERTICAL DOMAIN mode:

### Pre-coding
- [ ] Read all 4 docs above
- [ ] Confirm vertical project path exists
- [ ] Confirm BFF API endpoint (usually `/api/v1/{entityPlural}`)
- [ ] Understand entity fields and types from BFF contract
- [ ] Give user a plan before coding

### During coding
- [ ] Generate 20 files (exact count)
- [ ] All `.ts` files have license header
- [ ] Use PrimeNG (not Material)
- [ ] Use Signals for state (not NgRx)
- [ ] API service uses `DOMAIN_HTTP` and `DOMAIN_OPTIONS`
- [ ] Error handling: 401, 403, 404, 412, 428, 500+
- [ ] Forms use Reactive Forms + email validator
- [ ] Components are standalone
- [ ] Imports use relative paths (no absolute)
- [ ] No `any` types

### After coding
- [ ] Validate: 20 files present
- [ ] Validate: All imports correct
- [ ] Validate: No Material imports
- [ ] Validate: No `any` types
- [ ] Run build: `npm run domains:prepare && npm build`
- [ ] Run tests: `npm test`
- [ ] Show user the output

---

## Key Differences (Vertical Domain vs. Launchpad)

| Aspect | Launchpad | Vertical Domain |
|--------|-----------|-----------------|
| Folder | `/features/` | `/domains/` |
| Config | None | `domain.json`, `domain.config.json` |
| Routing | Root `app.routes.ts` | `routes.ts` with `DOMAIN_ROUTES` |
| UI library | Material | **PrimeNG** |
| API scoping | `core/api/` | Feature-scoped `list/api/` |

---

## Technology Stack (Always)

| Layer | Tech | Version |
|-------|------|---------|
| Framework | Angular | 21 |
| State | Signals | Native |
| Forms | Reactive | 21 |
| HTTP | HttpClient | 21 |
| Routing | @angular/router | 21 |
| UI | **PrimeNG** | 21 |
| Icons | **PrimeIcons** | 7 |
| RxJS | rxjs | 7.8 |

**Never use:** Material, NgRx, Redux, Zustand

---

## Validation = Success

After generating, verify **ALL** of these:

- [ ] 20 files present (count them)
- [ ] All `.ts` files start with license header
- [ ] `domain.json` valid JSON
- [ ] `domain.json` has all required keys
- [ ] `domain.config.json` has `apiPath` key
- [ ] `routes.ts` exports `DOMAIN_ROUTES`
- [ ] API service injects `DOMAIN_HTTP` and `DOMAIN_OPTIONS`
- [ ] State service uses `signal()` only (no `@Input()`, no NgRx)
- [ ] All components standalone
- [ ] All components use PrimeNG (search for `import { ButtonModule }`)
- [ ] No Material imports (should find 0)
- [ ] All relative import paths end with correct depth (no `../../../../../`)
- [ ] Form component has email validator
- [ ] Error handling catches 401, 403, 404, 412, 428
- [ ] No `any` types (search for `: any`)
- [ ] `.spec.ts` files present for api, state, components
- [ ] Build runs clean: `npm run domains:prepare && npm build`

---

## Common Mistakes (Avoid These)

❌ **Wrong:** Generating in `/features/` instead of `/domains/`  
✅ **Right:** Create `/domains/{entityPlural}/`

❌ **Wrong:** Importing Material components (`@angular/material/button`)  
✅ **Right:** Import PrimeNG (`primeng/button`)

❌ **Wrong:** Using NgRx for state  
✅ **Right:** Use native `signal()` from `@angular/core`

❌ **Wrong:** API service not injecting `DOMAIN_HTTP`  
✅ **Right:** `private readonly http = inject(DOMAIN_HTTP)`

❌ **Wrong:** Absolute imports like `src/app/...`  
✅ **Right:** Relative imports like `../../../../constants/`

❌ **Wrong:** Skipping license headers  
✅ **Right:** Every `.ts` file starts with Clarivex header

❌ **Wrong:** No error handling  
✅ **Right:** Handle 401, 403, 404, 412, 428, 500+

---

## Example Request & Response

**User:**
> "Generate an Invoices UI domain for fiat-punto-ui. Fields: id, amount, description, status (pending/paid/overdue), dueDate. Include CRUD, pagination, error handling."

**Your plan:**
> "I'll create:
> - `/src/app/domains/invoices/` (20 files)
> - Config: domain.json, domain.config.json, routes.ts
> - Constants: pagination, field limits, status enum
> - Contracts: Invoice, InvoicePage, InvoiceDraft, etc.
> - API: HttpClient service for `/api/v1/invoices`
> - State: Signals for CRUD, pagination, error recovery
> - List page: Display invoices with actions
> - Form: Create/edit with Reactive Forms, date picker
> - Badge: Status display component
> - Tests: api.spec.ts, state.spec.ts, component.spec.ts
> - Validation: Run build, verify no errors"

**After User Approves:**
1. Create all 20 files
2. Use PrimeNG components
3. Run build
4. Show output

---

## Questions to Ask User

Before you start, clarify:

1. **BFF API endpoint?** (e.g., `/api/v1/invoices`)
2. **Entity fields and types?** (need to match BFF contracts)
3. **Any special status/enums?** (for constants)
4. **Pagination size?** (default: 20 items per page)
5. **Which features in Phase I?** (usually: list, create, edit, delete)
6. **Any specific PrimeNG components needed?** (Dropdown, DatePicker, etc.)

---

## Post-Generation Tasks

After generator produces files:

1. **Verify structure matches universal pattern:**
   ```
   domains/{domain}/
   ├── domain.json, domain.config.json, routes.ts, README.md (4)
   ├── {entity}/ ← SINGLE entity folder (not nested)
   │   ├── api/ (2)
   │   ├── components/ (6)
   │   ├── constants/ (1)
   │   ├── contracts/ (1)
   │   ├── pages/ (4)
   │   └── state/ (2)
   └── shared/components/ (1 placeholder)
   
   TOTAL: 20 files
   ```

2. **User runs build:**
   ```bash
   npm run domains:prepare
   npm run build
   ```

3. **User runs tests:**
   ```bash
   npm test
   ```

4. **User navigates in browser:**
   ```
   http://localhost:4203/{domain}/list
   ```

5. **User tests CRUD:**
   - Create new item
   - Edit item
   - Delete item
   - Check pagination
   - Test error cases (401, 404, etc.)

---

## Reference Implementation

**Location:** `C:\Anand\Practices\Play Around\frappe\fiat-punto-ui\apps\fiat-punto-ui\src\app\domains\customers\`

**What to compare against:**
- 20 files, exact structure
- PrimeNG components (no Material)
- Signals-based state machine
- Reactive forms with validators
- Error handling for HTTP codes
- License headers on all `.ts` files
- Proper relative imports

**If your output looks like this, you're done correctly.**

---

## Success

You succeed when:
1. ✅ 20 files generated
2. ✅ Exact folder structure matches reference
3. ✅ Build succeeds (`npm run build`)
4. ✅ Tests pass or are properly stubbed
5. ✅ App loads and domain is accessible
6. ✅ CRUD operations work (if connected to real BFF)
7. ✅ Error handling is correct
8. ✅ All validation checks pass

---

## Need Help?

**Reference docs:**
- `docs/UI_DOMAIN_PATTERN_REFERENCE.md` — The pattern
- `docs/UI_GENERATOR_INSTRUCTIONS.md` — Step-by-step
- `docs/UI_GENERATOR_GAP_ANALYSIS.md` — Why these changes
- `docs/UI_GENERATOR_TUNING_SUMMARY.md` — Overview

**Reference implementation:**
- `C:\Anand\Practices\Play Around\frappe\fiat-punto-ui\apps\fiat-punto-ui\src\app\domains\customers\` — Working example

---

**Last Updated:** 2026-12-26  
**Agent:** print-ui-module-generator  
**Mode:** VERTICAL DOMAIN (Perpaxis Verticals)
