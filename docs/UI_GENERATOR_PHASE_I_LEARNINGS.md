# UI Generator Phase I Learnings
**Bugs Fixed During Validation**

**Date:** 2026-12-26  
**Status:** Phase I validation complete  
**Domains:** Customers (reference) + Products (validation proof)

---

## Overview

During Phase I validation of the UI domain generator, we generated two complete domains (Customers and Products) and discovered 4 critical bugs in the generated code that must be prevented in future generations. All bugs have been fixed and the corrections are now baked into `UI_GENERATOR_INSTRUCTIONS.md`.

---

## Bug #1: Domain Import Boundary Violation

**Severity:** Critical (Build fails)  
**Symptom:** Build error: `domain import escapes its folder or is unresolved`  
**Root Cause:** Relative import paths used 4 levels (`../../../../`) instead of 3 (`../../../`)  
**Impact:** Domain boundary validation fails; build stops before TypeScript compilation

### Where It Happened

**File:** `domains/customers/list/pages/customer-list/customer-list.component.ts`  
**Line:** 24-26

```typescript
// ❌ WRONG (4 levels = outside domain)
import { CustomerFormComponent } from '../../../../shared/components/customer-form/customer-form.component';
import { CustomerStatusBadgeComponent } from '../../../../shared/components/customer-status-badge/customer-status-badge.component';
import { Customer } from '../../../../contracts/customer.model';
```

### Directory Structure

```
domains/customers/            ← Domain root
├── shared/components/        ← 3 levels up from list/pages/customer-list/
├── contracts/                ← 3 levels up
├── constants/                ← 3 levels up
└── list/
    └── pages/
        └── customer-list/    ← YOU ARE HERE
```

### The Fix

```typescript
// ✅ CORRECT (3 levels = within domain)
import { CustomerFormComponent } from '../../../shared/components/customer-form/customer-form.component';
import { CustomerStatusBadgeComponent } from '../../../shared/components/customer-status-badge/customer-status-badge.component';
import { Customer } from '../../../contracts/customer.model';
```

### Prevention

- **Updated:** `UI_GENERATOR_INSTRUCTIONS.md` section 5.1 with explicit path counting rules
- **Added:** Reference table showing correct path depths
- **Added:** Build validation note about `domain-tool.mjs` checking this

**Files Affected:**
- `domains/customers/list/pages/customer-list/customer-list.component.ts`
- `domains/products/list/pages/product-list/product-list.component.ts`

---

## Bug #2: PrimeNG 21 Component API Changes

**Severity:** Critical (Build fails)  
**Symptom:** Build error: `Can't bind to 'options' since it isn't a known property of 'p-dropdown'`  
**Root Cause:** PrimeNG 21 renamed/removed several component modules; generated code used old names  
**Impact:** Template compilation fails; component not recognized

### Component Changes in PrimeNG 21

| Old (PrimeNG < 21) | New (PrimeNG 21) | Status |
|------------------|------------------|--------|
| `DropdownModule` | `SelectModule` | Renamed |
| `p-dropdown` | `p-select` | Renamed |
| `InputTextareaModule` | None | Removed |
| `p-inputTextarea` | `<textarea>` | Use native HTML |
| `InputMaskModule` | Deprecated | Avoid |

### Where It Happened

**File:** `domains/customers/shared/components/customer-form/customer-form.component.ts`  
**Lines:** 24-26 (imports), 35 (component decorator)

```typescript
// ❌ WRONG (Old PrimeNG API)
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputTextareaModule } from 'primeng/inputtextarea';      // ← Doesn't exist in 21
import { DropdownModule } from 'primeng/dropdown';               // ← Doesn't exist in 21

@Component({
  imports: [
    CommonModule, ReactiveFormsModule, 
    ButtonModule, InputTextModule, 
    InputTextareaModule,                                          // ← Undefined
    DropdownModule],                                              // ← Undefined
  ...
})
```

**Template:** `customer-form.component.html`

```html
<!-- ❌ WRONG (old component name) -->
<p-dropdown id="status" formControlName="status" [options]="statusOptions"
             optionLabel="label" optionValue="value" ... />
```

### The Fix

**Imports:**
```typescript
// ✅ CORRECT (PrimeNG 21)
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';

@Component({
  imports: [
    CommonModule, ReactiveFormsModule, 
    ButtonModule, InputTextModule, 
    SelectModule],
  ...
})
```

**Template:**
```html
<!-- ✅ CORRECT (new component name) -->
<p-select id="status" formControlName="status" [options]="statusOptions"
          optionLabel="label" optionValue="value" ... />
```

### Prevention

- **Updated:** `UI_GENERATOR_INSTRUCTIONS.md` section 5.2 with PrimeNG 21 component table
- **Added:** Comparison of old vs. new component names
- **Added:** Template examples showing correct usage
- **Added:** Validation checklist items for component names

**Files Affected:**
- `domains/customers/shared/components/customer-form/customer-form.component.ts` (imports + decorator)
- `domains/customers/shared/components/customer-form/customer-form.component.html` (template)
- `domains/products/shared/components/product-form/product-form.component.ts` (imports + decorator)
- `domains/products/shared/components/product-form/product-form.component.html` (template)

---

## Bug #3: Type-Unsafe Enum Validation

**Severity:** Critical (TypeScript compilation fails)  
**Symptom:** Build error: `TS2345: Argument of type 'unknown' is not assignable to parameter of type 'string'`  
**Root Cause:** Calling `.includes()` on `unknown` value without first checking type  
**Impact:** TypeScript compilation fails; type system prevents unsafe enum checking

### Where It Happened

**File:** `domains/customers/list/api/customer.api.ts`  
**Function:** `readCustomer()`, line 154

```typescript
function readCustomer(value: unknown): Customer {
  if (!isRecord(value) || typeof value['id'] !== 'string' || ...
      || !(value['phone'] === null || (typeof value['phone'] === 'string' && ...))
      || !(value['company'] === null || (typeof value['company'] === 'string' && ...))
      || !['active', 'inactive', 'pending'].includes(value['status'])  // ← ERROR! value['status'] is unknown
      || !isUtcTimestamp(value['createdAt'])
      || !isUtcTimestamp(value['updatedAt'])
      || typeof value['version'] !== 'string' || ...) {
    throw new CustomerProtocolError('Invalid customer response');
  }
  return { status: value['status'] as 'active' | 'inactive' | 'pending', ... };
}
```

**Problem:** 
- `value['status']` is of type `unknown`
- `.includes()` is called on an array of strings
- TypeScript requires `value['status']` to be `string` before calling `.includes()`
- Using `as` cast after failing validation is a type safety gap

### The Fix

```typescript
function readCustomer(value: unknown): Customer {
  if (!isRecord(value) || typeof value['id'] !== 'string' || ...
      || !(value['phone'] === null || (typeof value['phone'] === 'string' && ...))
      || !(value['company'] === null || (typeof value['company'] === 'string' && ...))
      || typeof value['status'] !== 'string'                           // ← TYPE CHECK FIRST
      || !['active', 'inactive', 'pending'].includes(value['status'])  // ← Now safe
      || !isUtcTimestamp(value['createdAt'])
      || !isUtcTimestamp(value['updatedAt'])
      || typeof value['version'] !== 'string' || ...) {
    throw new CustomerProtocolError('Invalid customer response');
  }
  return { status: value['status'] as 'active' | 'inactive' | 'pending', ... };
}
```

### Prevention

- **Updated:** `UI_GENERATOR_INSTRUCTIONS.md` section 5.3 with explicit type-checking rule
- **Added:** Code example showing ✅ correct vs ❌ wrong patterns
- **Added:** Validation checklist item: "API validation includes type check before .includes()"

**Pattern:** Always check `typeof value['field'] !== 'type'` BEFORE calling methods on unknown values.

**Files Affected:**
- `domains/customers/list/api/customer.api.ts` (line 154)
- `domains/products/list/api/product.api.ts` (line 152)

---

## Bug #4: Interface Inheritance Violation

**Severity:** High (TypeScript compilation fails)  
**Symptom:** Build error: `TS2430: Interface 'CreateCustomerRequest' incorrectly extends interface 'CustomerDraft'`  
**Root Cause:** `CreateCustomerRequest` extended `CustomerDraft` but then made `status` optional, violating Liskov Substitution Principle  
**Impact:** TypeScript strict mode rejects type variance

### Where It Happened

**File:** `domains/customers/contracts/customer.model.ts`  
**Lines:** 42-45

```typescript
export interface CustomerDraft {
  readonly name: string;
  readonly email: string;
  readonly phone: string | null;
  readonly company: string | null;
  readonly status: 'active' | 'inactive' | 'pending';  // ← REQUIRED
}

export interface CreateCustomerRequest extends CustomerDraft {
  readonly status?: 'active' | 'pending';  // ← OPTIONAL (violates Liskov!)
}
```

**Problem:**
- `CustomerDraft.status` is required: `'active' | 'inactive' | 'pending'`
- `CreateCustomerRequest.status` is optional: `'active' | 'pending' | undefined`
- Subtype cannot make required fields optional (type variance violation)
- Interface is incompatible and confusing for callers

### The Fix

```typescript
export interface CustomerDraft {
  readonly name: string;
  readonly email: string;
  readonly phone: string | null;
  readonly company: string | null;
  readonly status: 'active' | 'inactive' | 'pending';
}

export interface CreateCustomerRequest extends CustomerDraft {
  // ✅ No overrides—inherit status as required
}
```

**Rationale:**
- Clients creating entities MUST provide a status (required by domain logic)
- If default status is desired, apply it in the API layer, not the type system
- Cleaner API: one interface = one contract

### Prevention

- **Updated:** `UI_GENERATOR_INSTRUCTIONS.md` section 6.6 (Contracts)
- **Added:** Explicit rule: "CreateRequest extends Draft WITHOUT property overrides"
- **Added:** Code example showing correct inheritance
- **Added:** Validation checklist item for interface inheritance

**Files Affected:**
- `domains/customers/contracts/customer.model.ts` (line 46)
- `domains/products/contracts/product.model.ts` (line 46)

---

## Summary of Fixes

| Bug | Severity | Type | Lines | Status |
|-----|----------|------|-------|--------|
| Import boundary escape (4 levels) | Critical | Build | 1–4 per file | ✅ Fixed + Documented |
| PrimeNG 21 component names | Critical | Build | 5–10 per file | ✅ Fixed + Documented |
| Type-unsafe enum validation | Critical | TypeScript | 1–2 per file | ✅ Fixed + Documented |
| Interface inheritance variance | High | TypeScript | 1 per file | ✅ Fixed + Documented |

---

## Impact Assessment

**Before fixes:**
- Build: ❌ Failed (domain boundary violation)
- TypeScript: ❌ Failed (type errors + component binding errors)
- Tests: N/A (didn't reach test phase)

**After fixes:**
- Build: ✅ Success (788 kB initial bundle)
- TypeScript: ✅ Success (no errors)
- Domain structure: ✅ Verified (20 files, all boundaries correct)
- Both domains: ✅ Ready for API integration

---

## Implications for Generator

These bugs were **not** runtime issues—they're **build-time validation failures**. This means:

1. **Generator must generate code that passes build validation** (not just compiles)
2. **All 4 fixes are non-negotiable** for any domain generation
3. **Validation happens before tests**, so strict enforcement is good
4. **Fixes are deterministic** (not edge cases)—same code pattern for all entities

---

## Lessons Learned

1. **Domain boundaries are enforced by tooling** (`domain-tool.mjs`), not conventions—don't guess at import depths
2. **PrimeNG 21 is a major version change**—component names differ; always check the installed version's exports
3. **Type safety in validation layers** is critical—use TypeScript's unknown type to catch errors early
4. **Interface inheritance rules are strict**—don't override properties unless the subtype is intentionally relaxing constraints

---

## Updated Resources

All fixes are now embedded in:
- ✅ `UI_GENERATOR_INSTRUCTIONS.md` (sections 5.1–5.3, 6.6–6.7, validation checklist)
- ✅ Working reference: `domains/customers/` and `domains/products/` in fiat-punto-ui
- ✅ This document (learnings for team)

**Next domain generations** should follow the corrected instructions and avoid all 4 bugs automatically.

---

## Testing

- **Build test:** `npm run domains:prepare && npm run build` ✅ PASS (after fixes)
- **Bundle size:** 788 kB initial (healthy for two domains)
- **Lazy chunks:** 27 chunks generated (product and customer domains lazy-loaded)
- **Domain registration:** `UI contract v1: 3 domain(s) registered` (workspace + customers + products)

---

**Next Milestone:** Generate Invoices domain using corrected instructions.
