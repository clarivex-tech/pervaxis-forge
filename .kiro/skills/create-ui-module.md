/*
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

# Skill: create-ui-module – Generate Angular CRUDA Modules

**How to ask:**
```
Create a UI module for entity "Product" with fields: id, sku, name, price, stock, isActive
```

**Example:**
```
Create a UI CRUDA module:
- Entity: Workspace
- Fields: id (guid, readonly), code (string, unique), name (string), description (text), status (enum: active|suspended), plan (enum: free|pro|enterprise)
- Mock data: include 5 sample workspaces
- Features: search by name, filter by status and plan, bulk suspend/delete, export
```

---

## Overview

The `create-ui-module` skill generates production-ready Angular CRUDA (Create, Read, Update, Delete, Audit) modules. It creates a complete domain module following the **Workspace CRUDA reference pattern**, with mock data support, AG Grid integration, Angular Material UI, and comprehensive state management using Signals.

**Generated Output:**
- Contracts (record types, draft, view state, mock data)
- Constants (field limits, page sizes, statuses)
- Data sources (mock + unconfigured provider)
- Signal-based state management (list, filters, drawer, delete, toasts)
- Components (grid, drawer, delete dialog, form, detail tabs)
- Pages (main CRUDA page)
- Routes and route providers
- Unit tests (Jest)
- Mock preview controls

**Tech Stack:**
- Angular 21.2.9
- Angular Material
- AG Grid Community 36.3.0
- Angular Signals (no NgRx)
- Jest (Nx test runner)
- TypeScript strict mode

**Conventions:**
- Lazy-loaded routes with `loadComponent()`
- All HTTP calls through `core/api/` services
- Mock mode controlled by `domain.config.json`
- Responsive design down to 390px
- Full keyboard navigation and accessibility

---

## Workflow

### 1. Understand Module Requirements

User provides:
- Entity name (e.g., `Product`, `Workspace`)
- Fields with types, validation, and visibility rules
- Optional mock data sample
- Optional audit/timeline requirements
- Optional member management
- Custom bulk actions

### 2. Validate Using module-properties Skill

Skill validates:
- Entity name (PascalCase, singular)
- Field names (camelCase)
- Field types (string, number, guid, enum, date, text)
- Readonly vs editable status
- Relationships and collections

### 3. Generate CRUDA Structure

**Contracts** (`contracts/`):
```typescript
// record.ts
export record Product {
  id: string;
  sku: string;
  name: string;
  price: number;
  stock: number;
  isActive: boolean;
  createdAt: Date;
  updatedAt: Date;
}

// draft.ts (form state during create/edit)
export interface ProductDraft {
  id?: string;
  sku: string;
  name: string;
  price: number;
  stock: number;
  isActive: boolean;
}

// view-state.ts
export interface ProductViewState {
  records: Product[];
  drafts: Map<string, ProductDraft>;
  selected: Set<string>;
  filters: ProductFilters;
  page: number;
  pageSize: number;
  search: string;
  loading: boolean;
  error?: string;
}

// audit.ts (if audit logging enabled)
export interface ProductAuditEntry {
  timestamp: Date;
  action: 'created' | 'updated' | 'deleted';
  changedBy: string;
  changes: Record<string, { old: any; new: any }>;
}
```

**Constants** (`constants/`):
```typescript
// field-limits.ts
export const PRODUCT_FIELD_LIMITS = {
  SKU: { min: 1, max: 50 },
  NAME: { min: 1, max: 100 },
  PRICE: { min: 0, max: 999999.99 },
  STOCK: { min: 0, max: 999999 },
};

// page.ts
export const PRODUCT_PAGE = {
  TITLE: 'Products',
  DESCRIPTION: 'Manage product catalog',
  PAGE_SIZES: [10, 25, 50, 100],
  DEFAULT_PAGE_SIZE: 25,
};

// statuses.ts
export const PRODUCT_STATUS = {
  ACTIVE: 'active',
  INACTIVE: 'inactive',
} as const;
```

**Data Sources** (`sources/`):
```typescript
// product-records.data.ts (port/interface)
export abstract class ProductRecordsData {
  abstract list(): Promise<Product[]>;
  abstract create(draft: ProductDraft): Promise<Product>;
  abstract read(id: string): Promise<Product>;
  abstract update(id: string, draft: ProductDraft): Promise<Product>;
  abstract delete(id: string): Promise<void>;
  abstract export(): Promise<Blob>;
  abstract audit(id: string): Promise<ProductAuditEntry[]>;
}

// product-records.mock.ts
export class ProductRecordsMock extends ProductRecordsData {
  private records = [
    { id: '1', sku: 'PROD-001', name: 'Widget A', price: 29.99, stock: 100, isActive: true, ... },
    { id: '2', sku: 'PROD-002', name: 'Widget B', price: 39.99, stock: 50, isActive: true, ... },
    // ... 5 sample records
  ];

  async list() { return this.records; }
  async create(draft) { ... }
  async update(id, draft) { ... }
  async delete(id) { ... }
}

// product-records.providers.ts
export const PRODUCT_RECORDS_PROVIDERS = [
  {
    provide: ProductRecordsData,
    useClass: (config from domain.config.json).productRecordsMode === 'mock'
      ? ProductRecordsMock
      : ProductRecordsUnconfigured,
  },
];
```

**State Management** (`state/`):
```typescript
// product-list.state.ts
export const productRecords = signal<Product[]>([]);
export const productDrafts = signal<Map<string, ProductDraft>>(new Map());
export const selectedProducts = signal<Set<string>>(new Set());

export const productFilters = signal({
  search: '',
  status: null as string | null,
  page: 0,
  pageSize: 25,
});

export const filteredProducts = computed(() => {
  const records = productRecords();
  const filters = productFilters();
  return records
    .filter(r => r.name.includes(filters.search))
    .filter(r => !filters.status || r.status === filters.status)
    .slice(filters.page * filters.pageSize, (filters.page + 1) * filters.pageSize);
});

export const selectedCount = computed(() => selectedProducts().size);
export const totalCount = computed(() => productRecords().length);

// drawer.state.ts
export const drawerOpen = signal(false);
export const drawerMode = signal<'create' | 'read' | 'edit'>('create');
export const drawerProduct = signal<Product | null>(null);
export const drawerDraft = signal<ProductDraft>({ sku: '', name: '', price: 0, stock: 0, isActive: true });

// delete.state.ts
export const deleteDialog = signal(false);
export const deleteMode = signal<'single' | 'bulk'>('single');
export const toDelete = signal<Product[]>([]);

// toasts.state.ts
export const toasts = signal<Toast[]>([]);
export function showToast(message: string, severity: 'info' | 'success' | 'error') { ... }
```

**Components** (`components/`):
```
grid.component.ts              AG Grid list with sorting, selection, pagination
row-actions.component.ts       Edit, Delete, View buttons per row
status-badge.component.ts      Status display with styling
drawer.component.ts            Create/Edit form drawer with tabs
form.component.ts              Grouped fieldsets with validation
detail-tabs.component.ts       Overview, Members (if applicable), Audit tabs
delete-dialog.component.ts     Confirmation dialog for single/bulk delete
mock-preview.component.ts      Mock controls (data/loading/empty/error states)
error-state.component.ts       Error display with reference code
empty-state.component.ts       No results fallback
```

**Pages** (`pages/`):
```typescript
// products.page.ts
export const ProductsPage = {
  selector: 'app-products-page',
  template: `
    <app-page-header 
      [title]="'Products'"
      [description]="'Manage product catalog'">
    </app-page-header>

    <div class="toolbar">
      <mat-form-field appearance="outline">
        <input matInput placeholder="Search" [ngModel]="productFilters().search" />
      </mat-form-field>
      <mat-select [(ngModel)]="productFilters().status">
        <mat-option value="">All</mat-option>
        <mat-option value="active">Active</mat-option>
        <mat-option value="inactive">Inactive</mat-option>
      </mat-select>
      <button mat-raised-button color="primary" (click)="openCreateDrawer()">
        New Product
      </button>
    </div>

    <app-product-grid 
      [records]="filteredProducts()"
      [loading]="loading()"
      (rowClicked)="openReadDrawer($event)"
      (editClicked)="openEditDrawer($event)"
      (deleteClicked)="confirmDelete($event)">
    </app-product-grid>

    <app-product-drawer 
      [open]="drawerOpen()"
      [mode]="drawerMode()"
      [product]="drawerProduct()"
      [draft]="drawerDraft()">
    </app-product-drawer>

    <app-delete-dialog 
      [open]="deleteDialog()"
      [mode]="deleteMode()"
      [items]="toDelete()">
    </app-delete-dialog>

    <app-toast-container [toasts]="toasts()"></app-toast-container>
  `,
};
```

**Routes** (`routes/`):
```typescript
// product-routes.ts
export const PRODUCT_ROUTES = [
  {
    path: 'products',
    loadComponent: () => import('./pages/products.page').then(m => m.ProductsPage),
    providers: [PRODUCT_RECORDS_PROVIDERS],
  },
];
```

### 4. Mock Data Strategy

Mock data is **never a fallback** — it is explicitly selected via `domain.config.json`:

```json
{
  "domainName": "product",
  "productRecordsMode": "mock"
}
```

When mock mode is active:
- All CRUD operations happen in memory (sessionStorage for persistence across page refreshes)
- No network calls are made
- A mock banner displays at the top of the page with controls to simulate states
- User can switch between data, loading, empty, error, and access-denied states
- The next mutation can be forced to fail

### 5. Accessibility & Responsive Design

**Keyboard Navigation:**
- Grid: Arrow keys, Enter to open, Ctrl+Shift to select all, Ctrl+Spacebar to select row
- Drawer: Esc to close, Tab through fields
- Delete dialog: Esc to dismiss

**Focus Management:**
- Focus moves to opened drawer
- After drawer closes, focus returns to the opener (Edit button)
- After delete, focus moves to page heading
- Error messages take focus

**Responsive:**
- Desktop (1440px+): Full grid with all columns
- Tablet (768-1440px): Hide non-essential columns, show column toggle
- Mobile (390-768px): Card layout instead of grid, inline actions
- Ultra-mobile (< 390px): Supported with single-column layout

**Reduced Motion:**
- Drawer animations are skipped when `prefers-reduced-motion` is active
- No auto-scroll, no decorative transitions

### 6. Verification

**Build:**
```powershell
cd pervaxis-forge-launchpad
npm ci
npx nx build launchpad
```

**Lint:**
```powershell
npx nx lint launchpad
```

**Tests:**
```powershell
npx nx test launchpad
```

Verify:
- ✓ Build succeeds
- ✓ No lint errors
- ✓ All tests pass (80%+ coverage)
- ✓ No console warnings

**Browser Testing:**
- Mock data loads correctly
- Create/Read/Update/Delete cycle works
- Grid sorting, filtering, pagination work
- Drawer form validation works
- Delete confirmation and undo work
- Toasts appear and auto-dismiss
- Keyboard navigation works
- Responsive layout works at 390px+
- Dark/light theme applied correctly

### 7. Create Feature Branch

```powershell
cd pervaxis-forge-launchpad
git checkout -b feature/module-{entity-name}
git add .
git commit -m "feat({entity}): add {entity} CRUDA module with grid, drawer, mock data, tests"
git push -u origin feature/module-{entity-name}
```

---

## File Structure Example (Product Module)

```
pervaxis-forge-launchpad/apps/launchpad/src/app/domains/
└── product/
    ├── contracts/
    │   ├── product.ts              (record type)
    │   ├── product-draft.ts        (form state)
    │   ├── product-view-state.ts   (component state)
    │   ├── product-audit.ts        (audit entries)
    │   └── index.ts                (barrel export)
    ├── constants/
    │   ├── field-limits.ts
    │   ├── page.ts
    │   ├── statuses.ts
    │   └── index.ts
    ├── sources/
    │   ├── product-records.data.ts (abstract)
    │   ├── product-records.mock.ts
    │   ├── product-records.unconfigured.ts
    │   ├── product-records.providers.ts
    │   └── index.ts
    ├── state/
    │   ├── product-list.state.ts   (Signals)
    │   ├── product-drawer.state.ts
    │   ├── product-delete.state.ts
    │   ├── product-toasts.state.ts
    │   └── index.ts
    ├── components/
    │   ├── product-grid.component.ts
    │   ├── product-grid.component.spec.ts
    │   ├── product-row-actions.component.ts
    │   ├── product-status-badge.component.ts
    │   ├── product-drawer.component.ts
    │   ├── product-form.component.ts
    │   ├── product-detail-tabs.component.ts
    │   ├── product-delete-dialog.component.ts
    │   ├── product-delete-dialog.component.spec.ts
    │   └── index.ts
    ├── pages/
    │   ├── products.page.ts
    │   ├── products.page.spec.ts
    │   └── index.ts
    ├── routes/
    │   ├── product-routes.ts
    │   └── index.ts
    └── README.md                    (domain documentation)
```

---

## Tips & Gotchas

1. **Mock data persistence:** Use `sessionStorage` to persist mock data across page refreshes — do not store in Signals alone.

2. **Service injection:** Data source is injected at route level, not component level — use `inject()` in component constructors.

3. **Enum fields:** Use TypeScript `as const` for status enums, never string unions directly in the template.

4. **Form validation:** Validate both on change (Signals) and on blur (Material input events) — do not wait for submit.

5. **Bulk actions:** Always require confirmation before bulk operations — use delete dialog for all bulk deletes.

6. **Export format:** Export as CSV or JSON — do not use the word "Download" in the UI (use "Export" per Material guidelines).

7. **Error handling:** Always show a reference code (e.g., `ERR-PROD-001`) — never show raw API error messages.

8. **Accessibility:** Test with keyboard-only navigation and screen readers — Cypress/Playwright E2E tests must include `role` assertions.

9. **Testing:** Mock the data source at component level, not globally — use `TestBed.overrideProvider()`.

10. **Route guards:** If the domain requires authentication, inject `AuthGuard` into the route — do not add guards inside the page component.

---

## Related Skills

- **module-properties** – Validate entity structure before code generation
- **create-bff-module** – Generate matching REST API for this UI module
- **ticket-manage** – Create tickets for domain module features

---

## Examples

### Example 1: Product Catalog Module

**Request:**
```
Create a UI CRUDA module for Product with:
- Fields: id (guid, readonly), sku (string, unique), name (string), description (text), 
  price (decimal), stock (int), category (string, enum: electronics|furniture|clothing), 
  isActive (bool)
- Mock data: 5 products across all categories
- Features: search, filter by category and status, bulk suspend/delete, export
- Audit: track all changes (created, modified by, timestamp)
```

**Generated:**
- `contracts/product.ts`, `product-draft.ts`, `product-view-state.ts`, `product-audit.ts`
- `constants/field-limits.ts`, `page.ts`, `product-status.ts`
- `sources/product-records.data.ts`, `product-records.mock.ts`, `product-records.providers.ts`
- `state/product-list.state.ts`, `product-drawer.state.ts`, `product-delete.state.ts`, `product-toasts.state.ts`
- `components/product-grid.component.ts`, `product-form.component.ts`, `product-delete-dialog.component.ts`
- `pages/products.page.ts`
- `routes/product-routes.ts`
- Full test suite (Jest)
- Mock data with 5 products

### Example 2: Team Members Module

**Request:**
```
Create a UI CRUDA module for TeamMember with:
- Fields: id (guid), email (string, unique), firstName (string), lastName (string), 
  role (enum: admin|editor|viewer), isActive (bool), joinedAt (date, readonly)
- Mock data: 8 team members
- Member management: invite new, resend invite, revoke access
- Bulk actions: change role, deactivate, remove
- No audit (members-only view)
```

**Generated:**
- Similar structure, but with custom bulk actions for role changes
- Modal for invite/resend workflow
- Simplified state (no audit tab)
- Mock data with 8 realistic team members

