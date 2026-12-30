
# UI Generator Gap Analysis
**Current vs. Target: Domain-Based Vertical UI Module Generation**

**Date:** 2026-12-26  
**Status:** Phase I validation complete; learnings documented in `UI_GENERATOR_PHASE_I_LEARNINGS.md`  
**Purpose:** Identify minimal changes to enable print-ui-module-generator to scaffold Perpaxis domain modules (like Customers in fiat-punto-ui)

---

## 1. Current State

### 1.1 What print-ui-module-generator Currently Does

The agent is **Forge Launchpad–focused** and generates:
- Monolithic Angular 21 feature-based architecture (not domains)
- **Angular Material** components (not PrimeNG)
- Root routing via `app.routes.ts` (not domain-scoped)
- API services in `core/api/` (not feature-scoped)

**Example current output:** Feature pages like `GenerationWizardComponent`, `VerticalEnrollmentComponent`

### 1.2 Supported Technologies

✅ Angular 21  
✅ Signals (no NgRx)  
✅ Standalone components  
✅ Lazy-loaded routes  
✅ Reactive Forms  
✅ License headers  
❌ **PrimeNG** (uses Material instead)  
❌ **Domain structure** (uses feature folders, not domain folders)  
❌ **Domain config files** (domain.json, domain.config.json)  
❌ **Domain-scoped routing** (routes.ts with DOMAIN_ROUTES export)

---

## 2. Target State (Perpaxis Vertical Domain)

### 2.1 What We Need It to Generate

**Reference:** Customers domain in fiat-punto-ui

✅ **Domain-based folder structure** (`domains/{entity}/`)  
✅ **Domain configuration** (`domain.json`, `domain.config.json`)  
✅ **Domain-scoped routes** (`routes.ts` exporting `DOMAIN_ROUTES`)  
✅ **Feature subfolder** (`list/` with api, state, pages)  
✅ **Shared components** (`shared/components/`)  
✅ **Constants and contracts** (typed, centralized)  
✅ **PrimeNG components** (Buttons, Inputs, Dropdowns)  
✅ **API service** (HTTP client for `/api/v1/{entity}`)  
✅ **State service** (Signals-based, error handling, pagination)  
✅ **Page component** (connects state to UI)  
✅ **Form component** (create/edit, reactive forms)  
✅ **Status badge** (optional display component)

---

## 3. Gap Summary

| Capability | Current | Gap | Priority |
|-----------|---------|-----|----------|
| **Framework** | Angular 21 ✅ | None | — |
| **State** | Signals ✅ | None | — |
| **Routing** | Lazy-loaded ✅ | Needs domain-scoped routes.ts | **HIGH** |
| **Folder Structure** | Feature-based | Need domain-based | **HIGH** |
| **UI Library** | Material | Need PrimeNG | **HIGH** |
| **Config Files** | No domain config | Need domain.json + domain.config.json | **HIGH** |
| **API Service** | core/api pattern | Need feature-scoped api/ | **MEDIUM** |
| **Contracts** | Loose typing | Need contracts/ folder | **MEDIUM** |
| **Constants** | Scattered | Need constants/ folder | **MEDIUM** |
| **Error Handling** | Basic | Need 401/403/404/412/428 patterns | **MEDIUM** |
| **ETag/Concurrency** | Not standard | Need If-Match headers | **LOW (Phase II)** |
| **Accessibility** | Partial | Need aria-*, role, tabindex | **MEDIUM** |

---

## 4. Essential Changes (Minimal Set)

**Goal:** Make the generator produce a working domain module on first try.

### 4.1 Change 1: Add PrimeNG as Default UI Library

**What:** When generating for a vertical (not Launchpad), use PrimeNG instead of Material.

**Where:** Generator's component template logic.

**Output:**
```typescript
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { DropdownModule } from 'primeng/dropdown';
```

Instead of:
```typescript
import { MatButton, MatInput } from '@angular/material/...';
```

### 4.2 Change 2: Generate Domain Structure Instead of Feature Structure

**Current output:**
```
src/app/
├── core/
├── features/
│   └── enrollment/
└── app.routes.ts
```

**Target output:**
```
src/app/
├── domains/
│   └── {entity}/
│       ├── domain.json
│       ├── domain.config.json
│       ├── routes.ts
│       ├── constants/
│       ├── contracts/
│       ├── list/
│       ├── shared/
│       └── README.md
```

### 4.3 Change 3: Generate Domain Configuration Files

**Files to generate:**

#### `domain.json`
```json
{
  "contractVersion": 1,
  "security": "cognito-tenant",
  "id": "{entityPlural}",
  "displayName": "{EntityDisplay}",
  "icon": "pi pi-users",
  "navigationPath": "list",
  "navigationItems": [
    { "label": "{EntityDisplay}", "icon": "pi pi-users", "path": "list" }
  ],
  "supportedTargets": ["web"],
  "permissions": [],
  "requirements": {
    "packages": {
      "@angular/common": "^21.0.0",
      "@angular/core": "^21.0.0",
      "@angular/forms": "^21.0.0",
      "@angular/router": "^21.0.0",
      "ag-grid-angular": "~36.3.0",
      "ag-grid-community": "~36.3.0",
      "primeng": "^21.0.0",
      "rxjs": "^7.8.0"
    },
    "configuration": ["apiPath"]
  }
}
```

#### `domain.config.json`
```json
{
  "apiPath": "/api/v1/{entityPlural}"
}
```

### 4.4 Change 4: Generate Domain Routes File

**File:** `routes.ts`

```typescript
import { Routes } from '@angular/router';
import { {Entity}Api } from './list/api/{entity}.api';
import { {Entity}State } from './list/state/{entity}.state';

export const DOMAIN_ROUTES: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'list' },
  {
    path: 'list',
    providers: [{Entity}Api, {Entity}State],
    loadComponent: () => import('./list/pages/{entity}-list/{entity}-list.component')
      .then(module => module.{Entity}ListComponent),
  },
];
```

### 4.5 Change 5: Generate API Service with Proper Error Handling

**File:** `list/api/{entity}.api.ts`

Must include:
- Inject `DOMAIN_HTTP` and `DOMAIN_OPTIONS`
- Read `apiPath` from options
- Methods: `list(page)`, `get(id)`, `create(draft)`, `update(item, request)`, `delete(item)`
- Response validation (strict schema checking)
- Error class: `{Entity}ProtocolError`
- UUID validation pattern
- ETag handling (If-Match headers)
- HTTP status checking (200, 201, 204)

### 4.6 Change 6: Generate State Service with Signals

**File:** `list/state/{entity}.state.ts`

Must include:
- Signal definitions: `items`, `page`, `pageSize`, `hasMore`, `loading`, `mutating`, `editorOpen`, `editingItem`, `deleteConfirmationId`, `errorMessage`, `errorAction`, `notice`
- Methods: `load(page?)`, `nextPage()`, `previousPage()`, `openCreate()`, `openEdit()`, `saveDraft()`, `requestDelete()`, `confirmDelete()`, `retry()`, `refresh()`
- Error handling: 401, 403, 404, 412, 428, 500+
- Conflict resolution (ETag mismatch)
- Generation tracking (cancellation, state reset on session change)

### 4.7 Change 7: Generate Page Component (List View)

**File:** `list/pages/{entity}-list/{entity}-list.component.ts`

Must include:
- Inject `{Entity}State`
- Call `state.load()` in `ngOnInit()`
- Methods for CRUD actions (edit, delete, pagination)
- Focus management (accessibility)

### 4.8 Change 8: Generate Shared Form Component

**File:** `shared/components/{entity}-form/{entity}-form.component.ts`

Must include:
- `@Input() item: {Entity} | null` (edit mode if set)
- `@Input() busy: boolean` (disable during save)
- `@Output() saveDraft` (emit draft)
- `@Output() cancelled` (emit void)
- Reactive form with validation
- PrimeNG components (not Material)

### 4.9 Change 9: Generate Constants File

**File:** `constants/{entity}.constants.ts`

Must include:
- `{ENTITY}_PAGE_SIZE = 20`
- `{ENTITY}_MAX_PAGE = 10_000`
- Field length constants (NAME_MAX_LENGTH, EMAIL_MAX_LENGTH, etc.)
- Status/enum constants (if applicable)

### 4.10 Change 10: Generate Contracts File

**File:** `contracts/{entity}.model.ts`

Must include:
- `{Entity}` interface (readonly fields, proper types)
- `{Entity}Page` interface
- `{Entity}Draft` interface (user input shape)
- `Create{Entity}Request` interface
- `Update{Entity}Request` interface
- `Versioned{Entity}` interface (with ETag)

---

## 5. What NOT to Change

**Keep existing:**
- Angular 21 framework
- Signals as state primitive
- Lazy-loaded routes pattern
- Standalone components
- Reactive Forms
- License headers on all `.ts` files
- RxJS operators (map, takeUntil)
- Proper typing (no `any`)

---

## 6. Implementation Priority (Phases)

### Phase 1: Essential (Blocking)
1. Domain folder structure
2. domain.json + domain.config.json
3. routes.ts with DOMAIN_ROUTES
4. PrimeNG components
5. API service (basic CRUD, no ETag yet)
6. State service (basic)
7. List page + form component

### Phase 2: Hardening (Validation)
1. ETag/If-Match handling
2. Full error handling (401/403/404/412/428)
3. Accessibility (aria-*, role, tabindex)
4. Edge cases (empty lists, pagination edges)
5. Comprehensive tests

### Phase 3: Polish
1. Advanced filtering
2. Bulk operations
3. Audit logging
4. Status workflows

---

## 7. Files to Modify (Generator Instructions)

**What needs to be updated:**

1. **Generator system prompt** — Add context about Perpaxis verticals (fiat-punto-ui pattern)
2. **Generator skills reference** — Point to `UI_DOMAIN_PATTERN_REFERENCE.md`
3. **Generator templates** (if stored) — Add PrimeNG versions of components
4. **Generator naming rules** — Domain structure, entity pluralization
5. **Generator validation** — Check for domain.json, routes.ts, 20 files

---

## 8. Success Criteria

A correctly generated domain module meets **ALL** of these:

✅ Generates 20 files (Phase I count)  
✅ All `.ts` files have license headers  
✅ Folder structure matches reference exactly  
✅ `domain.json` and `domain.config.json` present and valid  
✅ `routes.ts` exports `DOMAIN_ROUTES` with lazy loading  
✅ API service uses `DOMAIN_HTTP` and `DOMAIN_OPTIONS`  
✅ State service uses Signals only (no NgRx)  
✅ All components are standalone  
✅ All components use PrimeNG (no Material)  
✅ Forms use Reactive Forms + Validators  
✅ Error handling covers 401, 403, 404, 412, 428, 500+  
✅ Imports use correct relative paths  
✅ No external state libraries  
✅ Accessibility attributes present (aria-*, role, tabindex)  
✅ Tests present (.spec.ts files)  
✅ Module builds without errors  
✅ Module builds without warnings  

---

## 9. How to Validate Output

**Test command:**
```bash
npm run domains:prepare
npm run build
npm run test
```

**Manual validation:**
1. Check file count (should be 20 for Phase I)
2. Check imports (all relative paths correct)
3. Check component selectors (should be `domain-{entity}-{feature}`)
4. Check form validation (email, maxLength)
5. Check error messages (401, 403, 404 cases)
6. Run app in browser, navigate to domain
7. Test CRUD operations (create, read, update, delete)
8. Test pagination
9. Test error states

