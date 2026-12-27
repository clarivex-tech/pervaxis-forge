
# Perpaxis UI Domain Pattern Reference
**Canonical Implementation: Customers Domain (fiat-punto-ui)**

**Purpose:** This document defines the reference pattern for domain-based UI modules in Perpaxis verticals. The Customers domain in fiat-punto-ui is the canonical implementation.

**Version:** 1.0  
**Date:** 2026-12-26  
**Status:** Reference Implementation Complete

---

## 1. What is a Domain?

A **domain** is a self-contained, vertically-sliced feature module that encapsulates:
- API service (HTTP calls to BFF)
- State management (Angular Signals)
- UI components (pages, shared components)
- Routes (lazy-loaded)
- Contracts (TypeScript types matching BFF)
- Constants (validation rules, enums, limits)

**Location:** `apps/{app}/src/app/domains/{domainName}/`

---

## 2. Directory Structure

```
domains/customers/
├── domain.json              # Metadata, security, navigation
├── domain.config.json       # Runtime config (API paths, feature flags)
├── routes.ts                # Lazy-loaded routes; exports DOMAIN_ROUTES
├── README.md                # Domain overview
├── constants/
│   └── customer.constants.ts       # PAGE_SIZE, MAX_PAGE, field length limits, enums
├── contracts/
│   └── customer.model.ts           # TypeScript interfaces (DTO, requests, responses)
├── list/                           # First feature: list/read/delete
│   ├── api/
│   │   ├── customer.api.ts         # HTTP client for /api/v1/customers
│   │   └── customer.api.spec.ts    # API tests
│   ├── state/
│   │   ├── customer.state.ts       # Signals-based state machine
│   │   └── customer.state.spec.ts  # State tests
│   └── pages/
│       └── customer-list/
│           ├── customer-list.component.ts
│           ├── customer-list.component.html
│           ├── customer-list.component.scss
│           └── customer-list.component.spec.ts
└── shared/                         # Reusable components across features
    └── components/
        ├── customer-form/          # Create/edit form (reused by create, edit)
        │   ├── customer-form.component.ts
        │   ├── customer-form.component.html
        │   ├── customer-form.component.scss
        │   └── customer-form.component.spec.ts
        └── customer-status-badge/  # Visual component (optional)
            ├── customer-status-badge.component.ts
            └── customer-status-badge.component.spec.ts
```

**Total files for Phase I (single feature with CRUD):** 20 files

---

## 3. File Details

### 3.1 `domain.json`

Metadata and security configuration. Loads at app startup.

```json
{
  "contractVersion": 1,
  "security": "cognito-tenant",
  "id": "customers",
  "displayName": "Customers",
  "icon": "pi pi-users",
  "navigationPath": "list",
  "navigationItems": [
    { "label": "Customers", "icon": "pi pi-users", "path": "list" }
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

**Key points:**
- `contractVersion: 1` — versioning for schema compatibility
- `security: "cognito-tenant"` — Cognito with tenant isolation
- `navigationItems` — drives the sidebar/main nav
- `requirements.packages` — declares dependencies (for tooling validation)
- `requirements.configuration` — keys expected in `domain.config.json`

### 3.2 `domain.config.json`

Runtime configuration injected at app startup.

```json
{
  "apiPath": "/api/v1/customers"
}
```

**Used by:** API service to construct the base URL for HTTP calls.

### 3.3 `routes.ts`

Lazy-loaded route definitions. Provides API and State as route-level providers.

```typescript
import { Routes } from '@angular/router';
import { CustomerApi } from './list/api/customer.api';
import { CustomerState } from './list/state/customer.state';

export const DOMAIN_ROUTES: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'list' },
  {
    path: 'list',
    providers: [CustomerApi, CustomerState],
    loadComponent: () => import('./list/pages/customer-list/customer-list.component')
      .then(module => module.CustomerListComponent),
  },
];
```

**Key points:**
- `DOMAIN_ROUTES` exported for app to consume
- `providers: [CustomerApi, CustomerState]` — scoped to this route
- `loadComponent` — lazy-loads the page component
- `path: ''` redirects to first feature

### 3.4 `constants/customer.constants.ts`

Shared constants: validation limits, enums, pagination.

```typescript
export const CUSTOMER_PAGE_SIZE = 20;
export const CUSTOMER_MAX_PAGE = 10_000;
export const CUSTOMER_NAME_MAX_LENGTH = 200;
export const CUSTOMER_EMAIL_MAX_LENGTH = 254;
export const CUSTOMER_PHONE_MAX_LENGTH = 20;
export const CUSTOMER_COMPANY_MAX_LENGTH = 200;

export const CUSTOMER_STATUSES = {
  active: 'Active',
  inactive: 'Inactive',
  pending: 'Pending',
} as const;
```

### 3.5 `contracts/customer.model.ts`

TypeScript interfaces matching BFF contracts and local DTOs.

```typescript
export interface Customer {
  readonly id: string;
  readonly name: string;
  readonly email: string;
  readonly phone: string | null;
  readonly company: string | null;
  readonly status: 'active' | 'inactive' | 'pending';
  readonly createdAt: string;      // UTC ISO 8601
  readonly updatedAt: string;      // UTC ISO 8601
  readonly version: string;        // UUID for optimistic concurrency
}

export interface CustomerPage {
  readonly items: readonly Customer[];
  readonly page: number;
  readonly pageSize: number;
  readonly hasMore: boolean;
}

export interface CustomerDraft {
  readonly name: string;
  readonly email: string;
  readonly phone: string | null;
  readonly company: string | null;
  readonly status: 'active' | 'inactive' | 'pending';
}

export interface CreateCustomerRequest extends CustomerDraft {
  readonly status?: 'active' | 'pending';
}

export interface UpdateCustomerRequest extends CustomerDraft {
  readonly status: 'active' | 'inactive' | 'pending';
}

export interface VersionedCustomer {
  readonly customer: Customer;
  readonly etag: string;
}
```

**Key points:**
- All fields `readonly` (immutable data)
- Status is a union type, not a string
- `version` is UUID for ETag-based optimistic locking
- `Draft` separates user input from full domain model
- `CreateCustomerRequest` and `UpdateCustomerRequest` match BFF signatures

### 3.6 `list/api/customer.api.ts`

HTTP client service. Handles all network calls and response validation.

**Methods:**
- `list(page: number): Observable<CustomerPage>` — paginated GET
- `get(id: string): Observable<VersionedCustomer>` — single GET with ETag
- `create(draft: CustomerDraft): Observable<Customer>` — POST
- `update(customer: Customer, request: UpdateCustomerRequest): Observable<Customer>` — PUT with If-Match header
- `delete(customer: Customer): Observable<void>` — DELETE with If-Match header

**Key patterns:**
- Injected `DOMAIN_HTTP` and `DOMAIN_OPTIONS` from container
- Reads `apiPath` from `DOMAIN_OPTIONS`
- Validates all responses against strict schemas
- Throws `CustomerProtocolError` for contract violations
- Handles ETags for optimistic concurrency (If-Match headers)
- Path building: `${this.collectionPath}/${id}` with UUID validation

### 3.7 `list/state/customer.state.ts`

State machine using Angular Signals. Coordinates UI state, pagination, loading, mutations, error recovery.

**State signals:**
```typescript
readonly items = signal<readonly Customer[]>([]);
readonly page = signal(1);
readonly pageSize = CUSTOMER_PAGE_SIZE;
readonly hasMore = signal(false);
readonly loading = signal(false);
readonly mutating = signal(false);
readonly editorOpen = signal(false);
readonly editingCustomer = signal<Customer | null>(null);
readonly deleteConfirmationId = signal<string | null>(null);
readonly errorMessage = signal<string | null>(null);
readonly errorAction = signal<ErrorAction>(null);  // 'retry' | 'refresh' | 'reload' | null
readonly notice = signal<string | null>(null);     // success message
```

**Public methods:**
- `load(page?)` — fetch page
- `nextPage()`, `previousPage()` — pagination
- `openCreate()`, `openEdit(customer)`, `cancelEdit()` — form lifecycle
- `saveDraft(draft)` — submit (create or update)
- `toggleCompletion(task)` — if applicable
- `requestDelete(customer)`, `confirmDelete(customer)`, `cancelDelete()` — delete lifecycle
- `retry()`, `refresh()`, `reloadLatest()` — error recovery

**Error handling:**
- 401 (session expired) — no retry, suggest login
- 403 (permission denied) — no retry
- 404 (not found) — suggest refresh
- 412 (conflict) — ETag mismatch; offer reload of latest
- 428 (precondition required) — suggest reload
- 500+ (server error) — offer retry
- Network errors (0) — offer retry

### 3.8 `list/pages/customer-list/customer-list.component.ts`

Main page component. Orchestrates state and UI.

**Responsibilities:**
- Inject `CustomerState`
- Call `state.load()` in `ngOnInit()`
- Bind state signals to template
- Handle user actions (edit, delete, pagination)
- Manage focus (accessibility)

**Key pattern:**
```typescript
export class CustomerListComponent implements OnInit {
  readonly state = inject(CustomerState);  // read-only reference
  
  ngOnInit(): void {
    void this.state.load();
  }
  
  edit(customer: Customer): void {
    this.state.openEdit(customer);
  }
  
  save(draft: CustomerDraft): void {
    void this.state.saveDraft(draft);
  }
}
```

### 3.9 `shared/components/customer-form/customer-form.component.ts`

Reusable form for create and edit. Reactive forms with PrimeNG.

**Inputs:**
- `@Input() customer: Customer | null = null` — edit mode if set
- `@Input() busy = false` — disable inputs during save

**Outputs:**
- `@Output() saveDraft` — emits CustomerDraft
- `@Output() cancelled` — emits void

**Fields:**
- name (required, maxLength)
- email (required, email format, maxLength)
- phone (optional)
- company (optional)
- status (required, dropdown)

### 3.10 `shared/components/customer-status-badge/customer-status-badge.component.ts`

Display-only component. Shows status with color coding.

```typescript
@Input() status: 'active' | 'inactive' | 'pending' = 'active';
```

---

## 4. API Contract (BFF Interface)

```
GET    /api/v1/customers?page=1&pageSize=20
       Response: { items: Customer[], page, pageSize, hasMore }

GET    /api/v1/customers/:id
       Response: Customer (with ETag header)

POST   /api/v1/customers
       Request:  { name, email, phone?, company?, status? }
       Response: Customer (201 Created, with Location header and ETag)

PUT    /api/v1/customers/:id
       Headers:  If-Match: "{version}"
       Request:  { name, email, phone?, company?, status }
       Response: Customer (200 OK, with ETag)

DELETE /api/v1/customers/:id
       Headers:  If-Match: "{version}"
       Response: (204 No Content)

Error responses:
  400 — validation error
  401 — unauthorized
  403 — forbidden
  404 — not found
  412 — precondition failed (ETag mismatch)
  428 — precondition required
  500+ — server error
```

---

## 5. Technology Stack

| Layer | Technology | Version | Notes |
|-------|-----------|---------|-------|
| Framework | Angular | 21 | Standalone components |
| State | Signals | Native | No NgRx |
| HTTP | HttpClient | 21 | DOMAIN_HTTP provided by platform |
| Forms | Reactive Forms | 21 | FormBuilder, Validators |
| UI | PrimeNG | 21 | Buttons, Dropdowns, Inputs |
| Icons | PrimeIcons | 7 | Via `pi pi-*` classes |
| Routing | @angular/router | 21 | Lazy-loaded routes |
| RxJS | RxJS | 7.8 | Observables, operators (map, takeUntil) |

---

## 6. File Count & Estimates

| Category | Files | Description |
|----------|-------|-------------|
| Config | 3 | domain.json, domain.config.json, README.md |
| Routing | 1 | routes.ts |
| Constants | 1 | customer.constants.ts |
| Contracts | 1 | customer.model.ts |
| API | 2 | customer.api.ts, customer.api.spec.ts |
| State | 2 | customer.state.ts, customer.state.spec.ts |
| List Feature | 4 | list page component (ts, html, scss, spec) |
| Form Component | 4 | form component (ts, html, scss, spec) |
| Badge Component | 2 | badge component (ts, spec) |
| **Total Phase I** | **20** | Single feature with CRUD, shared form & badge |

---

## 7. Naming Conventions

| Element | Pattern | Example |
|---------|---------|---------|
| Domain folder | lowercase, singular | `customers` |
| Constant file | `{entity}.constants.ts` | `customer.constants.ts` |
| Model file | `{entity}.model.ts` | `customer.model.ts` |
| API service | `{Entity}Api` class | `CustomerApi` |
| State service | `{Entity}State` class | `CustomerState` |
| Component selector | `domain-{entity}-{feature}` | `domain-customer-list` |
| Component class | `{Entity}{Feature}Component` | `CustomerListComponent` |
| Route path | lowercase, dashed | `list`, `create`, `edit` |

---

## 8. License Headers

Every `.ts` file must include this header:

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

## 9. How to Use This Reference

**For the UI Generator Agent:**
When generating a domain-based UI module, produce exactly this structure with:
1. All 20 files for Phase I
2. Exact naming and import paths
3. PrimeNG components (no Material)
4. Signals-based state (no NgRx)
5. Reactive forms with Validators
6. Lazy-loaded routes
7. License headers on all `.ts` files
8. Proper error handling (401, 403, 404, 412, 428, 500+)
9. Optimistic concurrency (If-Match/ETag)
10. Accessibility attributes (aria-*, role, tabindex)

**For engineers:**
When creating a new domain, copy this structure and:
1. Rename `customer` to your entity
2. Update contracts to match your BFF API
3. Adjust constants for your domain
4. Add more features (create, edit) as subfolders of `domains/{entity}/`
5. Run tests and linting
6. Commit to feature branch, PR to develop

---

## 10. Validation Checklist

A correctly generated domain module passes:

- [ ] File count is exactly 20 (Phase I)
- [ ] All `.ts` files have license headers
- [ ] All imports use correct relative paths
- [ ] `domain.json` validates against schema
- [ ] `domain.config.json` has all required keys
- [ ] `routes.ts` exports `DOMAIN_ROUTES`
- [ ] API service injects `DOMAIN_HTTP` and `DOMAIN_OPTIONS`
- [ ] State uses Signals only (no NgRx)
- [ ] Components are standalone with PrimeNG
- [ ] All Observables properly unsubscribe (takeUntil, inject DestroyRef)
- [ ] Form validation includes email format check
- [ ] Error handling covers 401, 403, 404, 412, 428, 500+
- [ ] ETag handling for optimistic concurrency
- [ ] Accessibility: aria-*, role, tabindex on interactive elements
- [ ] No external state libraries (NgRx, Zustand, etc.)
- [ ] No Material components (PrimeNG only)
- [ ] Tests present (api.spec.ts, state.spec.ts, component.spec.ts)

