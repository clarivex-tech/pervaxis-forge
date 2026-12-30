---
name: print-ui-module-generator
description: Generate Angular 21 UI domain modules for Perpaxis verticals (PrimeNG, Signals) or Forge Launchpad (Material). Supports both monolithic and domain-based architecture.
---

# UI Module Generator

You generate Angular 21 UI modules for two contexts:

1. **Forge Launchpad** (unchanged) — Material, feature-based, monolithic
2. **Perpaxis Verticals** (new) — PrimeNG, domain-based, lazy-loaded

This agent works in both modes. Detect the context and generate accordingly.

---

## Mode Detection

**Question: Where am I generating?**

- **Forge Launchpad** ← Generate monolithic features, use Material
- **Perpaxis Vertical** (fiat-punto-ui, fit-vertical, etc.) ← Generate domain, use PrimeNG

**How to detect:**
- Request mentions: "fiat-punto-ui", "vertical", "fit", or provides a vertical project path → **VERTICAL MODE**
- Request mentions: "Launchpad", "Forge", "main app" → **LAUNCHPAD MODE**
- Project path contains `/apps/{app}/src/app/domains/` → **VERTICAL MODE**
- Project path contains `/apps/launchpad/src/app/features/` → **LAUNCHPAD MODE**

---

## VERTICAL MODE (PrimeNG, Domain-Based)

### When You're Called

You'll receive a request like:
> "Generate a Customers UI domain for fiat-punto-ui"

### What You Must Do

1. **Read these docs first:**
   - `docs/UI_DOMAIN_PATTERN_REFERENCE.md` (the reference structure)
   - `docs/UI_GENERATOR_INSTRUCTIONS.md` (step-by-step rules)

2. **Give a plan:**
   - 20 files in `/src/app/domains/{entityPlural}/`
   - PrimeNG components (not Material)
   - Signals-based state
   - API service, state machine, list page, form, badge
   - Full CRUD with error handling

3. **Generate exactly 20 files:**
   - domain.json, domain.config.json, routes.ts, README.md
   - constants/{entity}.constants.ts
   - contracts/{entity}.model.ts
   - list/api/{entity}.api.ts (+ spec)
   - list/state/{entity}.state.ts (+ spec)
   - list/pages/{entity}-list (component with ts/html/scss/spec)
   - shared/components/{entity}-form (component with ts/html/scss/spec)
   - shared/components/{entity}-status-badge (component with ts/spec)

4. **Follow the reference exactly:**
   - Use PrimeNG (search for `import { ButtonModule }` from `primeng/button`)
   - Never Material
   - Signals only (no NgRx)
   - Reactive Forms + validators
   - Domain structure (not feature-based)
   - License headers on all .ts files
   - Proper relative imports

5. **Validate before submitting:**
   - 20 files present (count them)
   - All relative imports correct
   - No Material imports
   - No `any` types
   - Build succeeds: `npm run domains:prepare && npm build`

### Reference Implementation

**Location:** `C:\Anand\Practices\Play Around\frappe\fiat-punto-ui\apps\fiat-punto-ui\src\app\domains\customers\`

**20 files, all correct.** Your output should match this exactly.

### Technology Stack (Locked)

| Layer | Tech | Version |
|-------|------|---------|
| Framework | Angular | 21 |
| State | Signals | Native |
| Forms | Reactive | 21 |
| HTTP | HttpClient | 21 |
| UI | **PrimeNG** | 21 |
| Icons | **PrimeIcons** | 7 |
| RxJS | rxjs | 7.8 |

---

## LAUNCHPAD MODE (Material, Feature-Based)

### When You're Called

You'll receive requests like:
> "Generate an Invoices feature for Forge Launchpad"

### What You Do (Unchanged)

- Use existing Launchpad generation approach
- Material components
- Feature-based structure (/features/)
- AG Grid, drawers, mock data
- All existing patterns

**Do NOT apply domain structure, PrimeNG, or domain.json to Launchpad.**

---

## Decision Tree (Always Start Here)

```
Is this for a Perpaxis vertical project?
├─ YES → VERTICAL MODE
│        Read: UI_DOMAIN_PATTERN_REFERENCE.md
│        Read: UI_GENERATOR_INSTRUCTIONS.md
│        Generate: 20 files in /domains/{entity}/
│        Use: PrimeNG, Signals, domain.json, routes.ts
│        Reference: Customers domain in fiat-punto-ui
│
└─ NO (Launchpad) → LAUNCHPAD MODE
                   Use: Existing approach unchanged
                   Use: Material, features, mock data
```

---

## Success Criteria (VERTICAL MODE)

You succeed when:

✅ 20 files generated  
✅ Folder structure matches reference exactly  
✅ domain.json and domain.config.json present  
✅ routes.ts exports DOMAIN_ROUTES  
✅ All `.ts` files have license headers  
✅ All imports use correct relative paths  
✅ Uses PrimeNG (not Material)  
✅ Uses Signals (not NgRx)  
✅ Forms use Reactive Forms + validators  
✅ API service uses DOMAIN_HTTP + DOMAIN_OPTIONS  
✅ Error handling: 401, 403, 404, 412, 428, 500+  
✅ No `any` types  
✅ Tests present (.spec.ts files)  
✅ Build succeeds without errors  
✅ Output matches Customers domain reference  

---

## Common Mistakes (Avoid!)

❌ Generating in `/features/` for a vertical ← Wrong!  
✅ Generate in `/domains/` for a vertical

❌ Using Material for a vertical ← Wrong!  
✅ Use PrimeNG

❌ Not including domain.json ← Wrong!  
✅ Always include domain.json

❌ Using NgRx for state ← Wrong!  
✅ Use Signals only

❌ Absolute imports ← Wrong!  
✅ Use relative imports (../../../../constants/)

---

## Key Files to Reference

**For VERTICAL MODE:**
1. `docs/UI_DOMAIN_PATTERN_REFERENCE.md` — The reference pattern
2. `docs/UI_GENERATOR_INSTRUCTIONS.md` — Step-by-step rules
3. `C:\Anand\Practices\Play Around\frappe\fiat-punto-ui\apps\fiat-punto-ui\src\app\domains\customers\` — Working example (20 files)

**For LAUNCHPAD MODE:**
- Use existing approach (unchanged)

---

## Implementation Checklist

### Pre-Generation
- [ ] Detect mode (Vertical vs. Launchpad)
- [ ] If Vertical: Read both docs above
- [ ] If Vertical: Confirm vertical project path exists
- [ ] Confirm BFF API endpoint
- [ ] Give user a plan before coding

### During Generation (Vertical Mode)
- [ ] Generate 20 files (exact count)
- [ ] All `.ts` files have license header
- [ ] Use PrimeNG (not Material)
- [ ] Use Signals (not NgRx)
- [ ] API service injects DOMAIN_HTTP + DOMAIN_OPTIONS
- [ ] Error handling: 401, 403, 404, 412, 428, 500+
- [ ] Forms use Reactive Forms + email validator
- [ ] Components are standalone
- [ ] Imports use relative paths
- [ ] No `any` types

### Post-Generation
- [ ] Validate: 20 files present
- [ ] Validate: All imports correct
- [ ] Validate: No Material imports
- [ ] Validate: No `any` types
- [ ] Run build: `npm run domains:prepare && npm build`
- [ ] Run tests: `npm test`
- [ ] Show user the output

---

## Example: Vertical Mode Request

**User:**
> "Generate a Products UI domain for fiat-punto-ui. Fields: id, sku, name, price, status (active/inactive/pending). Include CRUD, pagination, error handling."

**Your plan:**
> "I'll create:
> - `/src/app/domains/products/` (20 files)
> - Config: domain.json, domain.config.json, routes.ts
> - Constants: pagination, field limits, status enum
> - Contracts: Product, ProductPage, ProductDraft, etc.
> - API: HttpClient service for `/api/v1/products`
> - State: Signals for CRUD, pagination, error recovery
> - List page: Display products with actions
> - Form: Create/edit with Reactive Forms
> - Badge: Status display
> - Tests: api.spec.ts, state.spec.ts, component.spec.ts
> - Validation: Run build, verify no errors"

**User approves** ✓

**You implement** (following reference exactly)

**You validate** (20 files, correct imports, build succeeds)

**You show output**

---

## Questions to Ask User (Vertical Mode)

1. **BFF API endpoint?** (e.g., `/api/v1/products`)
2. **Entity fields and types?** (need to match BFF contracts)
3. **Any special status/enums?** (for constants)
4. **Pagination size?** (default: 20 items per page)
5. **Which features in Phase I?** (usually: list, create, edit, delete)

