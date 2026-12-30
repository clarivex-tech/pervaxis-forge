# UI Domain Pattern Reference (Universal)

**Purpose**: Define the canonical folder structure for UI domains in Perpaxis verticals  
**Applies to**: Single-entity CRUD modules and multi-entity complex domains  
**Reference implementation**: `workspace` domain (multi-entity) + `employees` domain (single-entity)  
**Last updated**: 2026-01-26

---

## Universal Structure

Every UI domain follows this structure, regardless of complexity (CRUD or multi-entity):

```
domains/{domain}/
├── [4 config files at root]
│   ├── domain.json
│   ├── domain.config.json
│   ├── routes.ts
│   └── README.md
├── api/
│   ├── {domain}.api.ts
│   └── {domain}.api.spec.ts
├── components/
│   ├── {domain}-form/
│   │   ├── {domain}-form.component.ts
│   │   ├── {domain}-form.component.html
│   │   ├── {domain}-form.component.scss
│   │   └── {domain}-form.component.spec.ts
│   ├── {domain}-status-badge/
│   │   ├── {domain}-status-badge.component.ts
│   │   └── {domain}-status-badge.component.spec.ts
│   └── [other domain-specific components as needed]
├── constants/
│   └── {domain}.constants.ts
├── contracts/
│   └── {domain}.model.ts
├── pages/
│   └── {domain}-list/
│       ├── {domain}-list.component.ts
│       ├── {domain}-list.component.html
│       ├── {domain}-list.component.scss
│       └── {domain}-list.component.spec.ts
├── state/
│   ├── {domain}.state.ts
│   └── {domain}.state.spec.ts
├── [optional: sources/, utils/]
└── shared/
    └── components/
```

**All modules follow the same flat structure under the domain folder name. No nested entity subfolders.**

---

## File Descriptions

### Root Config Files (4 files)

| File | Purpose | Notes |
|------|---------|-------|
| `domain.json` | Domain metadata (name, description, version) | JSON format; parsed by build system |
| `domain.config.json` | API and runtime configuration | Contains `apiPath`, port, feature flags |
| `routes.ts` | Domain route definition | Exports `DOMAIN_ROUTES` constant |
| `README.md` | Domain documentation | Setup instructions, entity overview |

### Per-Entity Structure

#### `{entity}/api/` (2 files)
- **`{entity}.api.ts`** — HTTP service using `DomainHttpV1`; methods for CRUD operations
- **`{entity}.api.spec.ts`** — Unit tests for API service

#### `{entity}/components/` (5+ files, 2 required, others optional)
**Required:**
- `{entity}-form/` — Reactive form for create/edit
  - `.ts`, `.html`, `.scss`, `.spec.ts`
- `{entity}-status-badge/` — Status display component
  - `.ts`, `.spec.ts` (no template; uses PrimeNG badge)

**Optional (based on domain needs):**
- Other components: detail view, grid, drawer, delete dialog, etc.

#### `{entity}/constants/` (1 file)
- **`{entity}.constants.ts`** — Enum values, field limits, pagination size, status options, etc.

#### `{entity}/contracts/` (1 file)
- **`{entity}.model.ts`** — TypeScript interfaces for entity, DTOs, response shapes
- Example:
  ```typescript
  export interface Invoice {
    id: string;
    amount: number;
    dueDate: Date;
    status: 'pending' | 'paid' | 'overdue';
  }
  ```

#### `{entity}/pages/` (1+ folder, usually 1)
- **`{entity}-list/`** — List/grid page component
  - `.ts`, `.html`, `.scss`, `.spec.ts`
  - Displays paginated entity records; triggers actions (create, edit, delete)

**Optional pages:**
- `{entity}-detail/` — Detail view page (if needed)
- `{entity}-dashboard/` — Analytics/summary page (if needed)

#### `{entity}/state/` (2 files)
- **`{entity}.state.ts`** — Signal-based state manager for CRUD operations
  - Methods: `loadAll()`, `create()`, `update()`, `delete()`, etc.
  - Properties: records, loading, error, pagination state
- **`{entity}.state.spec.ts`** — Unit tests for state

#### `{entity}/sources/` (optional, 1-3 files)
- Mock data providers for development/testing
- Example: `mock-invoices.data.ts`, `invoices.providers.ts`

#### `{entity}/utils/` (optional, 1+ files)
- Domain-specific utility functions
- Example: `date-formatter.ts`, `status-mapper.ts`

### Shared Components (`shared/components/`)

Holds components reused across entities within the domain:
- If **single-entity domain** (like Employees): can hold entity-specific components OR be empty (ready for future)
- If **multi-entity domain** (like Workspace): holds truly cross-entity components (layout wrappers, common modals, etc.)

---

## Naming Conventions

| Element | Pattern | Example |
|---------|---------|---------|
| Domain folder | `{domain}` (singular or plural) | `students`, `workspace`, `invoices` |
| API service files | `{domain}.api.ts` | `students.api.ts` |
| Component folder | `{domain}-{component-type}` (kebab-case) | `students-form`, `students-status-badge` |
| Component files | `{domain}-{component-type}.component.ts` | `students-form.component.ts` |
| Constant file | `{domain}.constants.ts` | `students.constants.ts` |
| Model file | `{domain}.model.ts` | `students.model.ts` |
| State file | `{domain}.state.ts` | `students.state.ts` |
| List page | `{domain}-list.component.ts` | `students-list.component.ts` |

---

## Single-Entity Example: Invoices

```
domains/invoices/
├── domain.json
├── domain.config.json
├── routes.ts
├── README.md
├── api/
│   ├── invoices.api.ts
│   └── invoices.api.spec.ts
├── components/
│   ├── invoices-form/
│   │   ├── invoices-form.component.ts
│   │   ├── invoices-form.component.html
│   │   ├── invoices-form.component.scss
│   │   └── invoices-form.component.spec.ts
│   └── invoices-status-badge/
│       ├── invoices-status-badge.component.ts
│       └── invoices-status-badge.component.spec.ts
├── constants/
│   └── invoices.constants.ts
├── contracts/
│   └── invoices.model.ts
├── pages/
│   └── invoices-list/
│       ├── invoices-list.component.ts
│       ├── invoices-list.component.html
│       ├── invoices-list.component.scss
│       └── invoices-list.component.spec.ts
├── state/
│   ├── invoices.state.ts
│   └── invoices.state.spec.ts
└── shared/
    └── components/
```

**File count:** 20 files

---



## Key Design Principles

1. **Flat domain structure** — All UI layers (api, components, state, pages, etc.) go directly under the domain folder
2. **No redundant nesting** — Domain name is the container; no nested entity subfolders
3. **Shared at the edges** — Only truly reusable components live in `shared/`
4. **Testable in isolation** — Each component and service can be tested independently
5. **Growth-ready** — Structure is consistent whether domain has 1 entity or many
6. **Consistent naming** — Makes code exploration predictable
7. **Lazy-loadable routes** — Domain can be lazy-loaded via routes

---

## Technology Stack (Always)

| Layer | Tech | Notes |
|-------|------|-------|
| Framework | Angular 21 | Standalone components |
| State | Signals | Native `signal()` from `@angular/core` |
| Forms | Reactive Forms | `FormBuilder`, validators |
| HTTP | HttpClient | Via `DomainHttpV1` service |
| UI Components | PrimeNG | Never Material |
| Styling | SCSS | Component-scoped |
| Testing | Jasmine + Karma | Included in Nx |

---

## Validation Checklist

After generating a UI domain, verify:

- [ ] 20+ files present (single-entity) or more (multi-entity)
- [ ] All `.ts` files have license header
- [ ] `domain.json` valid JSON with required keys
- [ ] `domain.config.json` has `apiPath` key
- [ ] `routes.ts` exports `DOMAIN_ROUTES`
- [ ] All entity folders have: `api/`, `components/`, `constants/`, `contracts/`, `pages/`, `state/`
- [ ] `shared/components/` folder exists (even if empty)
- [ ] All `.ts` files compile without errors
- [ ] No Material imports (should find 0)
- [ ] All PrimeNG imports present and correct
- [ ] All relative import paths correct (use correct `../` depth)
- [ ] No `any` types (search result should be 0)
- [ ] Form components have validators (email, required, etc.)
- [ ] Error handling for HTTP codes (401, 403, 404, 412, 428, 500+)
- [ ] All `.spec.ts` files present for api, state, components
- [ ] Build succeeds: `npm run domains:prepare && npm run build`

---

## Reference Locations

**Single-entity example (Employees):**  
`{UI_REPO_PATH}\apps\{vertical}-ui\src\app\domains\employees\`

**Multi-entity example (Workspace):**  
`{UI_REPO_PATH}\apps\{vertical}-ui\src\app\domains\workspace\`

Replace `{UI_REPO_PATH}` with actual workspace path (e.g., `C:\Anand\Clarivex\Pervaxis\Forge\punto-frontend`).

---

## Next Steps

1. Use this pattern for all UI domain generation
2. Generator creates 20+ files for single-entity, more for multi-entity
3. Validation checklist ensures consistency
4. Test with Invoice module generation
