# UI Module Generator Instructions
**For print-ui-module-generator Agent**

**Last Updated:** 2026-12-26  
**Purpose:** Generate Perpaxis domain-based UI modules for verticals (e.g., Customers domain in fiat-punto-ui)  
**Status:** Phase I validation complete; Customers + Products domains working

---

## 1. Quick Reference

**What you generate:** A complete, working Angular 21 UI domain module  
**Where:** `apps/{vertical-name}/src/app/domains/{entityPlural}/`  
**Files:** 20 files (Phase I)  
**Technology:** Angular 21 + Signals + PrimeNG 21 + Reactive Forms  
**Reference:** `UI_DOMAIN_PATTERN_REFERENCE.md` in docs/

---

## 2. When You're Called

You'll receive a request like:

> "Generate a Customers UI domain for fiat-punto-ui following Perpaxis standards"

**Your checklist before starting:**
1. ✅ Read the GitHub issue if provided
2. ✅ Read `UI_DOMAIN_PATTERN_REFERENCE.md` (canonical structure)
3. ✅ Read `UI_GENERATOR_GAP_ANALYSIS.md` (what changed from Forge Launchpad pattern)
4. ✅ Check if the vertical project exists (e.g., `/fiat-punto-ui/apps/fiat-punto-ui/src/app/domains/workspace/`)
5. ✅ Verify the BFF API endpoint (usually `/api/v1/{entityPlural}`)
6. ✅ Give a plan before coding (files, structure, tests, risks)

---

## 3. The 20-File Checklist

Generate exactly these files in this structure:

```
domains/{entityPlural}/
├── domain.json ........................ 1 file
├── domain.config.json ................. 1 file
├── routes.ts .......................... 1 file
├── README.md .......................... 1 file
├── constants/
│   └── {entity}.constants.ts ........... 1 file
├── contracts/
│   └── {entity}.model.ts .............. 1 file
├── list/
│   ├── api/
│   │   ├── {entity}.api.ts ............ 1 file
│   │   └── {entity}.api.spec.ts ....... 1 file
│   ├── state/
│   │   ├── {entity}.state.ts .......... 1 file
│   │   └── {entity}.state.spec.ts ..... 1 file
│   └── pages/
│       └── {entity}-list/
│           ├── {entity}-list.component.ts ....... 1 file
│           ├── {entity}-list.component.html ..... 1 file
│           ├── {entity}-list.component.scss ..... 1 file
│           └── {entity}-list.component.spec.ts .. 1 file
└── shared/
    └── components/
        ├── {entity}-form/
        │   ├── {entity}-form.component.ts ....... 1 file
        │   ├── {entity}-form.component.html ..... 1 file
        │   ├── {entity}-form.component.scss ..... 1 file
        │   └── {entity}-form.component.spec.ts .. 1 file
        └── {entity}-status-badge/
            ├── {entity}-status-badge.component.ts ... 1 file
            └── {entity}-status-badge.component.spec.ts 1 file

Total: 20 files
```

---

## 4. Naming Rules

| Element | Pattern | Example |
|---------|---------|---------|
| **Domain folder** | Lowercase plural | `customers`, `invoices`, `products` |
| **Entity reference** | Lowercase singular | `customer`, `invoice`, `product` |
| **Const file** | `{entity}.constants.ts` | `customer.constants.ts` |
| **Model file** | `{entity}.model.ts` | `customer.model.ts` |
| **API class** | `{Entity}Api` | `CustomerApi` |
| **State class** | `{Entity}State` | `CustomerState` |
| **Component selector** | `domain-{entity}-{feature}` | `domain-customer-list` |
| **Component class** | `{Entity}{Feature}Component` | `CustomerListComponent` |
| **Route path** | Lowercase, dashed | `list`, `create`, `edit` |
| **API base** | `/api/v1/{entityPlural}` | `/api/v1/customers` |

---

## 5. Critical Fixes (Phase I Learnings)

### 5.1 Relative Import Paths

**All imports within a domain MUST stay within the domain folder.** The build validates this with `domain-tool.mjs`.

**Reference table from `list/pages/{entity}-list/`:**

```
Domain structure:
domains/{entityPlural}/
├── contracts/            ← 3 levels up
├── constants/            ← 3 levels up
├── shared/components/    ← 3 levels up
├── list/pages/{entity}-list/  ← YOU ARE HERE

Correct relative paths:
✅ import { X } from '../../../contracts/{entity}.model';
✅ import { X } from '../../../constants/{entity}.constants';
✅ import { X } from '../../../shared/components/{entity}-form/{entity}-form.component';

❌ Wrong (4 levels = escapes domain):
❌ import { X } from '../../../../contracts/{entity}.model';

Rule: Count the slashes:
- list/pages/{entity}-list/ = 3 levels deep in domain
- To reach contracts/: go up 3 (../.././..)
- Do NOT go up 4 levels (.. extra level)
```

**Validation:** Build will fail with "domain import escapes its folder" if you use 4 levels.

---

### 5.2 PrimeNG 21 Components

**PrimeNG 21.x changed component names. Use these:**

```typescript
// ✅ CORRECT (PrimeNG 21)
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';

// ❌ WRONG (deprecated/removed in PrimeNG 21)
import { DropdownModule } from 'primeng/dropdown';          // → Use SelectModule
import { InputTextareaModule } from 'primeng/inputtextarea'; // → Use standard <textarea>
import { InputMaskModule } from 'primeng/inputmask';       // → Avoid
```

**In templates:**

```html
<!-- ✅ Correct -->
<input pInputText />
<p-select [options]="items" optionLabel="label" optionValue="value" />
<p-button label="Save" />

<!-- ❌ Wrong -->
<p-dropdown [options]="items" />  <!-- → Use p-select -->
<p-inputTextarea />               <!-- → Use <textarea pInputText /> -->
```

**Validation:** Build will fail with "Can't bind to 'options' since it isn't a known property of 'p-dropdown'" if you use deprecated components.

---

### 5.3 Type-Safe API Validation

**When checking enum values from `unknown` types, always add type check first:**

```typescript
// ✅ CORRECT
function readCustomer(value: unknown): Customer {
  if (!isRecord(value) 
      || typeof value['status'] !== 'string'           // ← TYPE CHECK FIRST
      || !['active', 'inactive', 'pending'].includes(value['status'])) {
    throw new Error(...);
  }
  return { status: value['status'] as 'active' | 'inactive' | 'pending', ... };
}

// ❌ WRONG (TypeScript error: unknown not assignable to string)
function readCustomer(value: unknown): Customer {
  if (!isRecord(value) 
      || !['active', 'inactive', 'pending'].includes(value['status'])) { // ← ERROR!
    throw new Error(...);
  }
}
```

**Validation:** TypeScript compilation will fail with "TS2345: Argument of type 'unknown' is not assignable to parameter of type 'string'" if you skip the type check.

---

## 6. File Content Specifications

### 6.1 License Header (All `.ts` Files)

**Every TypeScript file starts with:**

```typescript
/**
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */
```

---

### 6.2 `domain.json`

**Static template** (customize {entityPlural}, {EntityDisplay}, icon):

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

**Customization:**
- `id`: Domain identifier (lowercase plural)
- `displayName`: Human-readable name
- `icon`: PrimeIcons class (e.g., `pi pi-users`, `pi pi-shopping-cart`, `pi pi-file`)

**Do NOT customize:**
- `contractVersion: 1`
- `security: "cognito-tenant"`
- `navigationPath: "list"`
- `supportedTargets: ["web"]`
- Package versions (always use specified versions)

---

### 6.3 `domain.config.json`

**Static template** (customize apiPath):

```json
{
  "apiPath": "/api/v1/{entityPlural}"
}
```

---

### 6.4 `routes.ts`

**Template:**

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

**Rules:**
- Always export `DOMAIN_ROUTES`
- Root path redirects to `'list'`
- Provide API and State at route level (scoped injection)
- Use `loadComponent` for lazy loading (not `loadChildren`)

---

### 6.5 `constants/{entity}.constants.ts`

**Template:**

```typescript
export const {ENTITY}_PAGE_SIZE = 20;
export const {ENTITY}_MAX_PAGE = 10_000;
export const {ENTITY}_NAME_MAX_LENGTH = 200;
export const {ENTITY}_EMAIL_MAX_LENGTH = 254;
// ... other field limits ...

export const {ENTITY}_STATUSES = {
  active: 'Active',
  inactive: 'Inactive',
  pending: 'Pending',
} as const;
```

**Rules:**
- Const names in SCREAMING_SNAKE_CASE
- Pagination: always 20 items per page, 10k max pages
- Status enum as object with key→label mapping
- Include field length limits matching BFF contracts

---

### 6.6 `contracts/{entity}.model.ts`

**Key interfaces:**

```typescript
export interface {Entity} {
  readonly id: string;              // UUID
  readonly name: string;
  readonly email: string;
  readonly phone: string | null;
  readonly company: string | null;
  readonly status: 'active' | 'inactive' | 'pending';
  readonly createdAt: string;       // ISO 8601 UTC
  readonly updatedAt: string;       // ISO 8601 UTC
  readonly version: string;         // UUID (ETag)
}

export interface {Entity}Page {
  readonly items: readonly {Entity}[];
  readonly page: number;
  readonly pageSize: number;
  readonly hasMore: boolean;
}

export interface {Entity}Draft {
  readonly name: string;
  readonly email: string;
  readonly phone: string | null;
  readonly company: string | null;
  readonly status: 'active' | 'inactive' | 'pending';
}

export interface Create{Entity}Request extends {Entity}Draft {}

export interface Update{Entity}Request extends {Entity}Draft {
  readonly status: 'active' | 'inactive' | 'pending';
}

export interface Versioned{Entity} {
  readonly {entity}: {Entity};
  readonly etag: string;
}
```

**Rules:**
- All fields `readonly` (immutable)
- Use union types for enums (not string)
- Timestamps are ISO 8601 strings with UTC timezone
- `version` field is UUID for ETag matching
- `Draft` separates user input from full domain model
- **`CreateRequest` extends `Draft` WITHOUT property overrides** (no optional status)
- Never use `any` type

---

### 6.7 `list/api/{entity}.api.ts`

**Key patterns:**

```typescript
@Injectable()
export class {Entity}Api {
  private readonly http = inject(DOMAIN_HTTP);
  private readonly options = inject(DOMAIN_OPTIONS);
  private readonly collectionPath = this.readCollectionPath();

  list(page: number): Observable<{Entity}Page> {
    // Validate page
    // GET to collectionPath with page, pageSize query params
    // Parse response, return {Entity}Page
  }

  get(id: string): Observable<Versioned{Entity}> {
    // Validate UUID
    // GET to itemPath
    // Return with ETag header
  }

  create(draft: {Entity}Draft): Observable<{Entity}> {
    // POST to collectionPath
    // Check 201 status
    // Check Location header
    // Return created entity
  }

  update({entity}: {Entity}, request: Update{Entity}Request): Observable<{Entity}> {
    // PUT to itemPath with If-Match header
    // Check 200 status
    // Return updated entity
  }

  delete({entity}: {Entity}): Observable<void> {
    // DELETE to itemPath with If-Match header
    // Check 204 status
    // Return void
  }

  private readCollectionPath(): string { ... }
  private itemPath(id: string): string { ... }
}
```

**Type-safety rules:**
- **Always add `typeof value['field'] !== 'type'` check BEFORE calling methods on `unknown` values**
- Validate UUIDs and page numbers
- Check HTTP status codes (200, 201, 204)
- Throw custom `{Entity}ProtocolError` for contract violations
- Handle ETags (If-Match headers)

---

### 6.8 `list/state/{entity}.state.ts`

**Key signals and methods:**

```typescript
@Injectable()
export class {Entity}State {
  readonly items = signal<readonly {Entity}[]>([]);
  readonly page = signal(1);
  readonly pageSize = {ENTITY}_PAGE_SIZE;
  readonly hasMore = signal(false);
  readonly loading = signal(false);
  readonly mutating = signal(false);
  readonly editorOpen = signal(false);
  readonly editing{Entity} = signal<{Entity} | null>(null);
  readonly deleteConfirmationId = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly errorAction = signal<ErrorAction>(null);  // 'retry' | 'refresh' | 'reload' | null

  async load(page = this.page()): Promise<void> { ... }
  nextPage(): Promise<void> { ... }
  previousPage(): Promise<void> { ... }
  openCreate(): void { ... }
  openEdit({entity}: {Entity}): void { ... }
  cancelEdit(): void { ... }
  saveDraft(draft: {Entity}Draft): Promise<void> { ... }
  requestDelete({entity}: {Entity}): void { ... }
  confirmDelete({entity}: {Entity}): Promise<void> { ... }
  cancelDelete(): void { ... }
  async retry(): Promise<void> { ... }
  refresh(): Promise<void> { ... }
  async reloadLatest(): Promise<void> { ... }
}
```

**Error handling:**
- 401: "Session expired" (no retry)
- 403: "Permission denied" (no retry)
- 404: "Not found" (suggest refresh)
- 412: "Conflict" (ETag mismatch, offer reload)
- 428: "Precondition required" (offer reload)
- 500+: "Server error" (offer retry)
- 0: "Network error" (offer retry)

---

### 6.9 List Page Component

**Template structure:**

```typescript
@Component({
  selector: 'domain-{entity}-list',
  standalone: true,
  imports: [...],
  templateUrl: './...',
  styleUrl: './...',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class {Entity}ListComponent implements OnInit {
  readonly state = inject({Entity}State);
  
  ngOnInit(): void {
    void this.state.load();
  }
  
  edit({entity}: {Entity}): void {
    this.state.openEdit({entity});
  }
  
  save(draft: {Entity}Draft): void {
    void this.state.saveDraft(draft);
  }
  
  requestDelete({entity}: {Entity}): void {
    this.state.requestDelete({entity});
  }
  
  confirmDelete({entity}: {Entity}): Promise<void> {
    return this.state.confirmDelete({entity});
  }
}
```

**Template (HTML):**
- Status display with aria-busy
- Notice message (success feedback)
- Error panel with action buttons (retry, refresh, reload)
- Editor panel (form, hidden when not editing)
- Loading message
- Empty state
- Item list with CRUD buttons
- Pagination controls
- Accessibility: aria-*, role, tabindex

**Styles (SCSS):**
- Use CSS custom properties (--text-color, --surface-border, etc.)
- Mobile-responsive flexbox layout
- Hover states
- Status styling

---

### 6.10 Form Component

**Template:**

```typescript
@Component({
  selector: 'domain-{entity}-form',
  standalone: true,
  imports: [...],
})
export class {Entity}FormComponent implements OnInit {
  @Input() {entity}: {Entity} | null = null;
  @Input() busy = false;
  @Output() saveDraft = new EventEmitter<{Entity}Draft>();
  @Output() cancelled = new EventEmitter<void>();

  form!: FormGroup;

  ngOnInit(): void {
    this.form = this.fb.group({
      name: ['', [Validators.required, Validators.maxLength(...)]],
      email: ['', [Validators.required, Validators.email, Validators.maxLength(...)]],
      phone: ['', [Validators.maxLength(...)]],
      company: ['', [Validators.maxLength(...)]],
      status: ['active', Validators.required],
    });
    
    if (this.{entity}) {
      this.form.patchValue(this.{entity});
    }
  }

  save(): void {
    if (this.form.invalid || this.busy) return;
    this.saveDraft.emit(this.form.value);
  }

  cancel(): void {
    this.cancelled.emit();
  }
}
```

**Rules:**
- Reactive Forms with FormBuilder
- Validators: required, email, maxLength
- Display form errors on blur/dirty
- PrimeNG 21 components (SelectModule, InputTextModule, InputNumberModule)
- Disable inputs when `busy` is true
- Emit draft on save (not full entity)

---

### 6.11 Status Badge Component

**Template:**

```typescript
@Component({
  selector: 'domain-{entity}-status-badge',
  standalone: true,
  template: `
    <span class="status-badge" [class]="'status-badge--' + status">
      {{ {ENTITY}_STATUSES[status] }}
    </span>
  `,
  styles: [`
    .status-badge {
      padding: 0.25rem 0.75rem;
      border-radius: 0.25rem;
      font-size: 0.875rem;
      font-weight: 500;
    }
    .status-badge--active { background: rgba(34, 197, 94, 0.1); color: rgb(34, 197, 94); }
    .status-badge--inactive { background: rgba(107, 114, 128, 0.1); color: rgb(107, 114, 128); }
    .status-badge--pending { background: rgba(245, 158, 11, 0.1); color: rgb(245, 158, 11); }
  `],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class {Entity}StatusBadgeComponent {
  @Input() status: 'active' | 'inactive' | 'pending' = 'active';
  readonly {ENTITY}_STATUSES = {ENTITY}_STATUSES;
}
```

---

## 7. Imports Reference

### Top-level (Always needed)
```typescript
import { Injectable, Component, Injector, DestroyRef, inject, signal, ... } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators, FormGroup } from '@angular/forms';
import { CommonModule, DatePipe, DOCUMENT } from '@angular/common';
import { Routes, ... } from '@angular/router';
import { firstValueFrom, Observable, Subject, takeUntil, map } from 'rxjs';
```

### Perpaxis Platform
```typescript
import { DOMAIN_HTTP, DOMAIN_OPTIONS, DOMAIN_SESSION_STATE, DomainHttpResponseV1 } from '@forge/ui-contracts/v1';
```

### PrimeNG 21.x (Correct modules)
```typescript
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';          // ← Changed from DropdownModule

// Do NOT import:
// - InputTextareaModule (use standard <textarea> instead)
// - DropdownModule (changed to SelectModule in PrimeNG 21)
// - Any deprecated components
```

**Never import:**
- `@angular/material/*`
- `@ngrx/*`
- Redux, Zustand, MobX

---

## 8. Test File Templates

### API Service Test
```typescript
describe('CustomerApi', () => {
  beforeEach(() => TestBed.configureTestingModule({}));

  it('should be created', () => {
    const service = TestBed.inject(CustomerApi);
    expect(service).toBeTruthy();
  });
});
```

### State Service Test
```typescript
describe('CustomerState', () => {
  beforeEach(() => TestBed.configureTestingModule({}));

  it('should be created', () => {
    const service = TestBed.inject(CustomerState);
    expect(service).toBeTruthy();
  });
});
```

### Component Test
```typescript
describe('CustomerListComponent', () => {
  let component: CustomerListComponent;
  let fixture: ComponentFixture<CustomerListComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CustomerListComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(CustomerListComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
```

---

## 9. Validation Checklist

Before submitting, verify:

- [ ] 20 files generated (count them)
- [ ] All `.ts` files have license header
- [ ] `domain.json` present and valid JSON
- [ ] `domain.config.json` present with `apiPath`
- [ ] `routes.ts` exports `DOMAIN_ROUTES`
- [ ] **Relative imports use 3 levels from list/pages/, NOT 4** (e.g., `../../../contracts/`)
- [ ] API service injects `DOMAIN_HTTP` and `DOMAIN_OPTIONS`
- [ ] **API validation includes `typeof value['field'] !== 'type'` before `.includes()` on enums**
- [ ] State uses Signals only (no NgRx)
- [ ] All components standalone with PrimeNG 21 (SelectModule, InputTextModule, InputNumberModule)
- [ ] **No `p-dropdown` in templates; use `p-select` instead**
- [ ] **No InputTextareaModule import; use standard `<textarea>` or avoid textarea**
- [ ] Form uses Reactive Forms + email validator
- [ ] Error handling covers 401, 403, 404, 412, 428, 500+
- [ ] **No Material imports** (search for `@angular/material`)
- [ ] **No `any` types** (search for `: any`)
- [ ] `.spec.ts` files present
- [ ] **Build runs without errors:** `npm run domains:prepare && npm run build`
- [ ] **Domain boundary validation passes** (domain-tool.mjs output shows "UI contract v1: N domain(s) registered")

---

## 10. When Something Goes Wrong

**Domain boundary error:** "domain import escapes its folder"
- Check import paths: use 3 levels (`../../../`), not 4 (`../../../../`)
- Validate all relative imports stay within domain folder

**TypeScript error:** "Argument of type 'unknown' is not assignable to parameter of type 'string'"
- Add type check: `typeof value['status'] !== 'string'` before `.includes()`
- Validate all enum checks in API layer

**Build error:** "Can't bind to 'options' since it isn't a known property of 'p-dropdown'"
- Update template: `<p-dropdown>` → `<p-select>`
- Remove imports: InputTextareaModule, DropdownModule (deprecated in PrimeNG 21)

**Interface error:** "CreateRequest incorrectly extends Draft"
- Do NOT override properties in CreateRequest
- Let it inherit from Draft as-is: `export interface CreateRequest extends Draft {}`

---

## 11. Example Call

**You receive:**

> "Generate a Customers UI domain for fiat-punto-ui. The BFF is at `/api/v1/customers`. Fields are: id, name, email, phone, company, status (active/inactive/pending). Include pagination, CRUD, form validation, and error handling."

**Your plan:**

1. Create folder: `domains/customers/`
2. Config files: domain.json, domain.config.json, routes.ts
3. Constants: customer.constants.ts (PAGE_SIZE, MAX_PAGE, field limits)
4. Contracts: customer.model.ts (Customer, CustomerPage, CustomerDraft, CreateRequest, etc.)
5. API: customer.api.ts with list, get, create, update, delete (strict type validation)
6. State: customer.state.ts with Signals, pagination, error handling
7. List page: customer-list component (page component, 3-level imports)
8. Form: customer-form component (create/edit, Reactive Forms, PrimeNG 21)
9. Badge: customer-status-badge component (display)
10. Tests: api.spec.ts, state.spec.ts, component.spec.ts
11. Total: 20 files
12. Validation: Run build, verify no boundary escapes, check PrimeNG components, verify enums

**Then implement, verify build, run tests.**

---

## Phase I Validation Status

✅ **Completed:** Customers domain (reference implementation)  
✅ **Completed:** Products domain (generator validation proof)  
✅ **Fixed:** Relative import path depth (3 levels, not 4)  
✅ **Fixed:** PrimeNG 21 component names (SelectModule, no DropdownModule)  
✅ **Fixed:** Type-safe enum validation (typeof check before .includes())  
✅ **Fixed:** Interface inheritance (no property overrides in CreateRequest)  
✅ **Build:** Angular 21 build passes, 788 kB initial bundle  

**Ready for:** Next domain generation (Invoices, Orders, etc.)
