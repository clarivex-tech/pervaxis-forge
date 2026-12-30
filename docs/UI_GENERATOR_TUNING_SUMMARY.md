
# UI Generator Tuning Summary
**Minimum Changes to Support Perpaxis Domain-Based Vertical UI Modules**

**Date:** 2026-12-26  
**Scope:** Enable print-ui-module-generator to scaffold Perpaxis domain modules  
**Reference Implementation:** Customers domain in fiat-punto-ui  
**Status:** Ready for implementation

---

## 1. What Changed

The print-ui-module-generator was designed for **Forge Launchpad** (a monolithic Angular app with features in `/features/`).

We're extending it to also generate **vertical domains** (like `/domains/customers/` in fiat-punto-ui).

**Key differences:**

| Aspect | Launchpad (Current) | Vertical Domain (New) |
|--------|-------------------|---------------------|
| **Folder** | `src/app/features/` | `src/app/domains/{entity}/` |
| **Config** | No domain config | `domain.json`, `domain.config.json` |
| **Routing** | Root `app.routes.ts` | `routes.ts` with `DOMAIN_ROUTES` |
| **API services** | `core/api/` | Feature-scoped `list/api/` |
| **UI library** | Angular Material | PrimeNG |
| **State** | Signals ✅ (same) | Signals ✅ (same) |
| **Forms** | Reactive ✅ (same) | Reactive ✅ (same) |
| **Components** | Standalone ✅ (same) | Standalone ✅ (same) |

---

## 2. What to Update

### Update 1: Generator Context / System Prompt

**Add to generator instructions:**

```
You now support two modes:

1. LAUNCHPAD MODE (existing):
   - Generate monolithic feature-based Angular apps (like Forge Launchpad)
   - Use Angular Material
   - Target: /src/app/features/
   - API services in /core/api/

2. VERTICAL DOMAIN MODE (new):
   - Generate domain-based UI modules for Perpaxis verticals (like fiat-punto-ui)
   - Use PrimeNG
   - Target: /src/app/domains/{entity}/
   - API services in feature folder
   - Include domain.json and domain.config.json
   - Export DOMAIN_ROUTES from routes.ts

When called, check if request mentions:
- A vertical name (fiat-punto-ui, fit-vertical, etc.) → VERTICAL DOMAIN MODE
- Forge Launchpad, main app, etc. → LAUNCHPAD MODE

Reference: UI_DOMAIN_PATTERN_REFERENCE.md for domain structure
```

### Update 2: Add Skills References

**Point generator to these new docs:**

1. **UI_DOMAIN_PATTERN_REFERENCE.md** — Canonical domain structure (the reference)
2. **UI_GENERATOR_INSTRUCTIONS.md** — Step-by-step generation rules
3. **UI_GENERATOR_GAP_ANALYSIS.md** — Why these changes were needed

### Update 3: Add Domain Naming Validation

**Generator should validate:**

- [ ] Domain folder: lowercase plural (`customers`, `invoices`)
- [ ] Entity reference: lowercase singular (`customer`, `invoice`)
- [ ] 20 files in correct structure
- [ ] All `.ts` files have license headers
- [ ] `domain.json` valid and has required keys
- [ ] `domain.config.json` has `apiPath`
- [ ] `routes.ts` exports `DOMAIN_ROUTES`
- [ ] All relative import paths correct
- [ ] No Material imports (PrimeNG only)
- [ ] No `any` types
- [ ] Tests present (.spec.ts files)

### Update 4: Component Templates (If Generator Uses Templates)

**If generator has templates, add PrimeNG versions:**

- Button → `primeng/button` (not `@angular/material/button`)
- Input → `primeng/inputtext` (not `@angular/material/input`)
- Dropdown → `primeng/dropdown` (not `@angular/material/select`)
- Form → Keep Reactive Forms (same as Material version)

---

## 3. How the Generator Will Be Called

**Scenario 1: Vertical Domain (New)**

```
User: "Generate a Customers UI domain for fiat-punto-ui"
↓
Generator recognizes: "fiat-punto-ui" = vertical project
↓
Generator mode: VERTICAL DOMAIN
↓
Generator checks: Does /fiat-punto-ui/apps/fiat-punto-ui/src/app/domains/ exist?
↓
Generator plan:
  - Create /domains/customers/
  - 20 files: domain.json, routes.ts, api, state, page, form, badge
  - PrimeNG components
  - Signals state machine
  - Error handling (401, 403, 404, 412, 428, 500+)
↓
User approves
↓
Generator implements + validates + tests
```

**Scenario 2: Launchpad (Existing)**

```
User: "Generate an Invoices feature for Forge Launchpad"
↓
Generator recognizes: "Launchpad" = main Forge app
↓
Generator mode: LAUNCHPAD MODE (unchanged)
↓
Generator continues as before...
```

---

## 4. Implementation Steps

**What needs to be done (in order):**

### Step 1: Document the Pattern (✅ DONE)
- [x] UI_DOMAIN_PATTERN_REFERENCE.md → Reference implementation (Customers)
- [x] UI_GENERATOR_GAP_ANALYSIS.md → Gap analysis
- [x] UI_GENERATOR_INSTRUCTIONS.md → Step-by-step rules
- [x] This file → Summary and next steps

### Step 2: Update Generator (TODO)
- [ ] Read these 4 docs into generator context
- [ ] Add mode detection logic (Launchpad vs. Vertical)
- [ ] Update component templates to use PrimeNG
- [ ] Add domain-specific naming validation
- [ ] Add success checklist (20 files, license headers, etc.)

### Step 3: Test Generator (TODO)
- [ ] Ask generator to produce a test domain (e.g., "Products")
- [ ] Validate output against reference
- [ ] Check imports, file count, structure
- [ ] Run build: `npm run domains:prepare && npm build`
- [ ] Run tests: `npm test`

### Step 4: Integration (TODO)
- [ ] Wire generator into print-full-stack-generator for Phase II
- [ ] Update orchestrator to call generator with vertical mode

### Step 5: Documentation (TODO)
- [ ] Update AGENTS.md to mention generator capabilities
- [ ] Add quick-start guide for engineers
- [ ] Link docs in .kiro/steering or project README

---

## 5. Files You Need to Read (Generator)

**When generator is asked to generate a domain:**

1. **UI_DOMAIN_PATTERN_REFERENCE.md** (This IS the reference)
   - Learn the structure
   - See example files
   - Understand naming rules

2. **UI_GENERATOR_INSTRUCTIONS.md** (Step-by-step rules)
   - 20-file checklist
   - Naming conventions
   - File content specs
   - Validation checklist

3. **UI_GENERATOR_GAP_ANALYSIS.md** (Understand the gaps)
   - Why domain structure instead of features
   - Why PrimeNG instead of Material
   - Why 20 files for Phase I

4. **This file** (High-level summary)
   - Quick reference
   - Implementation steps
   - What changed from Launchpad

---

## 6. Quick Reference for Generator

**When you see this request:**

> "Generate a {Entity} UI domain for {verticalProject}"

**Follow this checklist:**

1. ✅ Recognize vertical project (not Launchpad)
2. ✅ Switch to VERTICAL DOMAIN mode
3. ✅ Create `/src/app/domains/{entityPlural}/`
4. ✅ Generate 20 files (see UI_GENERATOR_INSTRUCTIONS.md)
5. ✅ Use PrimeNG (not Material)
6. ✅ Create domain.json and domain.config.json
7. ✅ Create routes.ts with DOMAIN_ROUTES export
8. ✅ Create API service (HTTP calls)
9. ✅ Create State service (Signals)
10. ✅ Create List page component
11. ✅ Create Form component (Reactive Forms)
12. ✅ Create Status badge component
13. ✅ All `.ts` files have license headers
14. ✅ All imports use correct relative paths
15. ✅ Validate build: `npm run domains:prepare && npm build`
16. ✅ Run tests: `npm test`

---

## 7. Success Criteria

A correctly tuned generator passes all these:

- ✅ Generates exactly 20 files for Phase I
- ✅ All files are in correct folder structure
- ✅ All imports use correct relative paths
- ✅ domain.json and domain.config.json are valid
- ✅ routes.ts exports DOMAIN_ROUTES
- ✅ All components use PrimeNG (no Material)
- ✅ All components are standalone
- ✅ State uses Signals only (no NgRx)
- ✅ Forms use Reactive Forms + Validators
- ✅ API service uses DOMAIN_HTTP + DOMAIN_OPTIONS
- ✅ Error handling covers 401, 403, 404, 412, 428, 500+
- ✅ All `.ts` files have license headers
- ✅ No `any` types
- ✅ Tests present (.spec.ts files)
- ✅ Build succeeds without errors
- ✅ Tests pass or are properly stubbed
- ✅ Output matches Customers domain reference exactly

---

## 8. The 10 Essential Changes (Minimal Set)

What the generator **must** support:

1. **Mode detection** — Recognize vertical vs. Launchpad
2. **Domain folder structure** — Create /domains/{entity}/ instead of /features/
3. **domain.json generation** — Metadata and config schema
4. **domain.config.json generation** — Runtime config (API paths)
5. **routes.ts generation** — Export DOMAIN_ROUTES with lazy loading
6. **PrimeNG components** — Use instead of Material
7. **API service** — HTTP client with error handling, ETag support
8. **State service** — Signals-based state machine with pagination, CRUD, error recovery
9. **Page component** — List view orchestrating state and UI
10. **Form component** — Reusable create/edit form with validation

---

## 9. No Breaking Changes

**What stays the same:**

- ✅ Angular 21 framework
- ✅ Signals as state primitive
- ✅ Lazy-loaded routes
- ✅ Standalone components
- ✅ Reactive Forms
- ✅ Proper typing (no `any`)
- ✅ License headers
- ✅ RxJS patterns (map, takeUntil)
- ✅ Launchpad mode (unchanged)

---

## 10. Next Steps

### Immediate (This week)
1. **Share these 4 docs** with the person tuning the generator
2. **Have generator read** UI_DOMAIN_PATTERN_REFERENCE.md and UI_GENERATOR_INSTRUCTIONS.md
3. **Have generator produce** a test domain (e.g., "Products")
4. **Validate output** against reference

### Short-term (Next week)
1. **Run build & tests** on generated domain
2. **Fix any issues** (imports, structure, etc.)
3. **Mark generator** as "domain-capable"
4. **Document** in project README

### Medium-term (Before Phase II)
1. **Integrate** with print-full-stack-generator
2. **Test end-to-end** (BFF + UI from same request)
3. **Update** AGENTS.md with new capability

---

## 11. Files to Share with Generator Developer

Send these files to whoever is updating the generator:

1. **docs/UI_DOMAIN_PATTERN_REFERENCE.md** — The canonical structure
2. **docs/UI_GENERATOR_INSTRUCTIONS.md** — Step-by-step rules
3. **docs/UI_GENERATOR_GAP_ANALYSIS.md** — Why these changes
4. **docs/UI_GENERATOR_TUNING_SUMMARY.md** — This file
5. **C:\Anand\Practices\Play Around\frappe\fiat-punto-ui\apps\fiat-punto-ui\src\app\domains\customers\** — The reference implementation (Customers domain)

---

## 12. Contact & Questions

**Reference Implementation Location:**
```
C:\Anand\Practices\Play Around\frappe\fiat-punto-ui\
  apps\fiat-punto-ui\src\app\domains\customers\
```

**20 files total (all present and correct):**
- 1 domain.json
- 1 domain.config.json
- 1 routes.ts
- 1 README.md
- 1 customer.constants.ts
- 1 customer.model.ts
- 2 customer.api.* (ts + spec)
- 2 customer.state.* (ts + spec)
- 4 customer-list.* (ts + html + scss + spec)
- 4 customer-form.* (ts + html + scss + spec)
- 2 customer-status-badge.* (ts + spec)
- **Total: 20 files**

---

## Appendix A: Command Reference

**After generator produces a domain, verify with:**

```bash
# Navigate to vertical project
cd C:\Anand\Practices\Play Around\frappe\fiat-punto-ui

# Install dependencies (if first time)
npm ci

# Prepare domains (validate domain.json, etc.)
npm run domains:prepare

# Build the app
npm run build

# Run tests
npm run test

# Start dev server
npm start

# Navigate to domain in browser
# http://localhost:4200/customers/list
```

---

## Appendix B: Naming Examples

**Input:** "Generate Invoices domain"

| Element | Value |
|---------|-------|
| Domain folder | `domains/invoices/` |
| Entity plural | `invoices` |
| Entity singular | `invoice` |
| API class | `InvoiceApi` |
| State class | `InvoiceState` |
| Component selector | `domain-invoice-list` |
| Component class | `InvoiceListComponent` |
| Form selector | `domain-invoice-form` |
| Constant prefix | `INVOICE_` |
| API base | `/api/v1/invoices` |
| route path | `/invoices/list` |

---

## Appendix C: Common Issues & Fixes

| Issue | Cause | Fix |
|-------|-------|-----|
| "Cannot find module" | Wrong import path | Check relative paths (use `../`, not `./`) |
| "No provider for DOMAIN_HTTP" | Service not injected | Add to route providers in routes.ts |
| "Material component not found" | Using Material instead of PrimeNG | Replace with PrimeNG equivalent |
| "Build fails" | TypeScript errors | Check file for `any` types or missing imports |
| "Domain doesn't load" | domain.json invalid | Validate JSON syntax |
| "Tests fail" | Missing .spec.ts | Ensure spec files are present and compile |
| "ETag not set" | API not returning header | Verify BFF returns ETag header with response |

