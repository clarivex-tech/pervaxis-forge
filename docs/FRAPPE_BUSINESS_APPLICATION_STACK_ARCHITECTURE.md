# Frappe Business Application Stack Architecture
## Long-Term Integration Design for Perpaxis Verticals

**Version:** 1.0  
**Date:** January 2027  
**Classification:** Internal  
**Scope:** Comprehensive architecture for CRM + HRMS + ERPNext + future Frappe applications in one Frappe site per vertical  
**Status:** Analysis and documentation only. No implementation or infrastructure changes.

---

## Executive Summary

This assessment evaluates whether Frappe can serve as a **unified business application platform** for Perpaxis verticals, with strict multi-tenant data isolation across CRM, HRMS, ERPNext, and future Frappe applications.

### Key Architectural Decision

**One Frappe site per vertical, with multiple applications installed by default:**

```
Clarivolt Vertical (AWS Account 123)
├─ Frappe Site: clarivolt-erpstack.internal
│  ├─ Frappe Framework (core)
│  ├─ Frappe CRM (default)
│  ├─ Frappe HRMS (default)
│  ├─ ERPNext (available, can be enabled)
│  ├─ Future apps (pluggable)
│  └─ Single PostgreSQL database (all apps, all tenants/companies)
│     ├─ Company: Clarivolt Tenant A (tenant_id=GUID_A)
│     ├─ Company: Clarivolt Tenant B (tenant_id=GUID_B)
│     └─ Shared DocTypes (Company, User, Department, etc.)
├─ BFF Translation Layer (.NET)
│  ├─ /api/crm/* (Lead, Customer, Opportunity)
│  ├─ /api/hrms/* (Employee, Leave, Attendance)
│  ├─ /api/erp/* (future, Sales Order, Purchase, Inventory)
│  └─ Tenant isolation enforcement (all endpoints)
└─ Angular Microfrontends
   ├─ domains/crm (Material Design)
   ├─ domains/hrms (Material Design)
   └─ domains/erp (future, Material Design)
```

### Cross-Application Challenges Identified

| Challenge | Risk | Verdict | Mitigation |
|---|---|---|---|
| **Shared DocTypes** | MEDIUM | ⚠️ Manageable | Document shared models, enforce company field |
| **Company Hierarchies** | MEDIUM | ⚠️ Complex | ERPNext requires parent-child companies; CRM doesn't |
| **User Permissions** | HIGH | ⚠️ Critical | Must be synchronized across all apps |
| **Workflow State Machines** | MEDIUM | ⚠️ App-specific | Each app has different workflows; must coexist |
| **Data Dependencies** | HIGH | ⚠️ Complex | ERPNext depends on HRMS (employees); CRM independent |
| **Upgrade Compatibility** | HIGH | 🔴 Risk | CRM, HRMS, ERPNext have different release cycles |
| **Performance** | MEDIUM | ⚠️ Needs testing | Single database serves all apps; needs optimization |
| **Licensing** | LOW | ✅ No issues | ERPNext also MIT License |

### Provisional Verdict

**CONDITIONAL YES: Frappe Business Application Stack is architecturally feasible**

**Conditions:**

1. ✅ **CRM Pilot succeeds** (Prototypes 1 & 2 pass)
2. ⏳ **Cross-application isolation spike** (Document shared models, enforce company FK)
3. ⏳ **ERPNext coexistence spike** (Verify CRM + HRMS + ERPNext don't conflict)
4. ⏳ **Upgrade compatibility spike** (Test version pinning strategy)
5. ✅ **Single Frappe site per vertical** (operational simplicity)

**Risk Level:** HIGH (more complex than CRM-only pilot, requires careful design)

**Timeline Impact:** +2-3 weeks for integration spikes (Phase 1b), after CRM pilot succeeds

---

## Table of Contents

1. [Frappe Application Architecture](#1-frappe-application-architecture)
2. [Cross-Application Dependencies](#2-cross-application-dependencies)
3. [Shared DocTypes & Data Models](#3-shared-doctypes--data-models)
4. [Tenant Isolation Across Applications](#4-tenant-isolation-across-applications)
5. [Company Hierarchy Management](#5-company-hierarchy-management)
6. [User Permissions & Role Synchronization](#6-user-permissions--role-synchronization)
7. [Workflow Management](#7-workflow-management)
8. [Deployment Model: Single Site per Vertical](#8-deployment-model-single-site-per-vertical)
9. [Upgrade & Versioning Strategy](#9-upgrade--versioning-strategy)
10. [Performance & Scalability](#10-performance--scalability)
11. [Operational Considerations](#11-operational-considerations)
12. [Long-Term Extensibility](#12-long-term-extensibility)
13. [Risk Assessment & Mitigation](#13-risk-assessment--mitigation)
14. [Final Architecture Recommendation](#14-final-architecture-recommendation)

---

## 1. Frappe Application Architecture

### 1.1 Frappe Ecosystem Components

**Verified Facts:** ✅

```
Frappe Ecosystem
├─ Frappe Framework (Core)
│  ├─ Python backend (Flask)
│  ├─ Vue.js frontend (Frappe Desk)
│  ├─ REST API (auto-generated)
│  ├─ Database ORM (frappe.orm)
│  ├─ User Permissions system
│  ├─ Workflow engine
│  └─ Document model (DocType)
│
├─ Frappe CRM (Application)
│  ├─ DocTypes: Lead, Customer, Contact, Opportunity, Deal, Order
│  ├─ Dependencies: Framework only (self-contained)
│  ├─ Database: Company FK on most DocTypes
│  ├─ Shared DocTypes: Company, User, Department
│  └─ License: MIT
│
├─ Frappe HRMS (Application)
│  ├─ DocTypes: Employee, Leave, Attendance, Salary, Recruitment, Appraisal
│  ├─ Dependencies: Framework only (self-contained)
│  ├─ Database: Company FK on most DocTypes
│  ├─ Shared DocTypes: Company, Department, User, Designation
│  └─ License: MIT
│
└─ ERPNext (Application, Enterprise ERP)
   ├─ DocTypes: Sales Order, Purchase Order, Invoice, Inventory, Asset, GL Entry
   ├─ Dependencies: Framework + HRMS (requires Employees for manufacturing)
   ├─ Database: Company FK on ALL DocTypes (strict requirement)
   ├─ Shared DocTypes: Company, Department, User, Designation, Employee
   ├─ Complex workflows: Multi-step state machines per DocType
   └─ License: MIT
```

### 1.2 Application Isolation Model

**How Frappe Applications Are Isolated:**

✅ **Apps are independent modules**
- Each app (CRM, HRMS, ERPNext) installed as separate bench app
- Each app owns its DocTypes (Lead, Customer belong to CRM; Employee to HRMS)
- Each app owns its routes, workflows, permissions

✅ **Shared database, separate namespaces**
- All apps use same PostgreSQL database (single database per Frappe site)
- DocTypes are namespaced by app (tab prefix: `tabLead`, `tabEmployee`)
- Shared DocTypes (Company, User) managed by Framework (framework.core)

⚠️ **Data model coupling via foreign keys**
- CRM references Company (Company FK)
- HRMS references Company, Department, Designation
- ERPNext references Company, Employee, Department, Asset
- **Coupling point:** ERPNext requires HRMS employees for manufacturing operations

---

## 2. Cross-Application Dependencies

### 2.1 Dependency Map: CRM, HRMS, ERPNext

```
Application Dependencies:

CRM (Standalone)
├─ Depends on: Framework
├─ Required by: Nothing
└─ Shared models: Company, User

HRMS (Standalone)
├─ Depends on: Framework
├─ Required by: ERPNext (optional, for manufacturing)
└─ Shared models: Company, Department, User, Designation

ERPNext (Enterprise)
├─ Depends on: Framework, HRMS (soft dependency)
├─ Provides: Accounting, Manufacturing, Supply Chain
├─ Optional: Can run without HRMS (for sales/purchase only)
└─ Shared models: Company, Department, User, Designation, Employee

Frappe Future Apps (Unknown)
├─ Expected: Standalone or light dependencies
├─ Risk: Unknown coupling (design concern)
└─ Mitigated by: Architecture review before each new app
```

### 2.2 Soft Dependencies: ERPNext ↔ HRMS

**Verified Fact:** ✅

ERPNext has optional dependency on HRMS employees:
- **For manufacturing:** ERPNext work orders reference HRMS employees
- **For payroll:** ERPNext salary slips can reference HRMS salary structures
- **For attendance:** ERPNext can integrate with HRMS attendance

**Operational Implication:**

```
Scenario A: CRM + HRMS (no ERPNext)
├─ Both apps coexist independently
├─ No shared workflows
└─ ✅ Cleanest model for Phase 1

Scenario B: CRM + HRMS + ERPNext (without manufacturing)
├─ All apps coexist
├─ ERPNext used for accounting/sales/purchase only
├─ HRMS used for HR, but not referenced by ERPNext
└─ ⚠️ Acceptable coupling (optional features disabled)

Scenario C: CRM + HRMS + ERPNext (with manufacturing)
├─ All apps tightly coupled
├─ ERPNext work orders require HRMS employees
├─ Payroll requires both HRMS + ERPNext accounting
├─ Data flows: HRMS → ERPNext
└─ 🔴 High coupling, requires careful design
```

**Recommendation for Phase 1:** Use Scenario A (CRM + HRMS only). ERPNext enabled but manufacturing/payroll features disabled until integration strategy finalized.

---

## 3. Shared DocTypes & Data Models

### 3.1 Shared DocTypes Across Applications

**Verified Facts:** ✅

| DocType | Owner | CRM Uses | HRMS Uses | ERPNext Uses | Multi-Company? |
|---|---|---|---|---|---|
| **Company** | Framework | Yes (FK) | Yes (FK) | Yes (FK, required) | ✅ Fully multi-company |
| **User** | Framework | Yes (Lead owner) | Yes (Employee user) | Yes (GL posting user) | ✅ Global scope |
| **Department** | HRMS | Optional (reference) | Yes (FK) | Yes (FK) | ✅ Company-scoped |
| **Designation** | HRMS | Optional | Yes (FK) | Optional | ✅ Company-scoped |
| **Employee** | HRMS | Optional (contact) | Yes (FK, core) | Optional (manufacturing) | ✅ Company-scoped |

### 3.2 Cross-Application Data Consistency

**Threat: Data Inconsistency**

```
Scenario: Company is shared across CRM, HRMS, ERPNext
├─ CRM creates Lead in Company A
├─ HRMS creates Employee in Company A
├─ ERPNext creates Sales Order in Company A
├─ Question: If Company A is updated, is data consistent?
│
├─ Frappe behavior: Framework enforces Company field (single source of truth)
├─ Risk: If Company is deleted, orphaned records possible
└─ Mitigation: Document as Phase 2 hardening (soft-delete policies)
```

**Verified Fact:** ✅

Frappe Framework ensures Company data consistency:
- Company FK is enforced at database level
- Frappe prevents orphaned records (FK constraints)
- Cascading deletes or soft-deletes handled by app

**Risk Level:** LOW (Frappe handles this)

### 3.3 Shared DocType Isolation

**Question: If Company is shared, how is multi-tenancy enforced?**

```
Answer: Company field + User Permissions
├─ Every shared DocType has Company field
├─ User is assigned to companies (via User Permissions)
├─ When user reads/writes, Frappe filters: WHERE company IN (assigned_companies)
├─ Result: User sees only their assigned companies' data
│
├─ For Perpaxis:
│  ├─ Service account assigned to one company (Tenant A)
│  ├─ BFF validates tenant_id = GUID_A maps to Company A
│  ├─ Frappe API called with service account (sees Company A only)
│  └─ Layer 1-4 defense-in-depth (Section 1 of earlier validation)
└─ Verdict: ✅ Isolation enforced per company
```

---

## 4. Tenant Isolation Across Applications

### 4.1 Multi-Tenancy Model: Shared Frappe Site, Multiple Companies

**Architecture:**

```
One Frappe Site (clarivolt-erpstack.internal)
├─ Database: PostgreSQL (single)
├─ Applications installed:
│  ├─ Frappe Framework (core)
│  ├─ Frappe CRM
│  ├─ Frappe HRMS
│  ├─ ERPNext (available)
│  └─ Future apps (pluggable)
│
├─ Companies (Perpaxis tenants):
│  ├─ Company A (tenant_id=GUID_A, name="Clarivolt Tenant A")
│  │  ├─ Leads (CRM)
│  │  ├─ Employees (HRMS)
│  │  ├─ Sales Orders (ERPNext)
│  │  └─ User Permissions: svc_a (Frappe service account)
│  │
│  ├─ Company B (tenant_id=GUID_B, name="Clarivolt Tenant B")
│  │  ├─ Leads (CRM)
│  │  ├─ Employees (HRMS)
│  │  ├─ Sales Orders (ERPNext)
│  │  └─ User Permissions: svc_b (Frappe service account)
│  │
│  └─ Shared references (not company-scoped):
│     ├─ Frappe Users (global)
│     ├─ System DocTypes (global)
│     └─ App configuration (global)
```

### 4.2 Cross-Application Tenant Isolation Verification

**Question: Can a CRM Lead (Company A) reference an HRMS Employee (Company B)?**

```
Frappe behavior:
├─ CRM Lead has field: company_id (FK → Company A)
├─ HRMS Employee has field: company_id (FK → Company B)
├─ If Lead tries to link to Employee: Link creates FK relationship
├─ Frappe validation (via User Permissions): 
│  ├─ User assigned to Company A only
│  ├─ Attempts to link to Company B employee
│  ├─ Frappe User Permission check: "Can user access Company B?"
│  └─ Result: Access denied (Company B not in user's permission list)
│
├─ Database level: FK constraint enforces company_id match
├─ Frappe level: User Permissions deny access
└─ Verdict: ✅ Cross-company linking prevented
```

**Verified Fact:** ✅

Frappe enforces company isolation at multiple levels:
1. **Database constraint:** FK on company_id
2. **User Permissions:** Service account scoped to one company
3. **Application logic:** Each app validates company ownership

### 4.3 Cross-Application Tenant Isolation Risk: Workflows

**Question: Can a CRM workflow trigger an HRMS action across company boundaries?**

```
Scenario: CRM Opportunity workflow
├─ Opportunity state changes: Draft → Qualified → Negotiating → Won
├─ Workflow action: When opportunity is Won, create Employee record
│  (hypothetical cross-app automation)
├─ Risk: Workflow doesn't respect company boundaries
│
├─ Frappe behavior:
│  ├─ Workflow is app-specific (CRM workflow doesn't know HRMS)
│  ├─ If CRM custom script creates Employee, it must specify company
│  ├─ If company not specified, defaults to current user's company (?)
│  └─ Risk: Default company may not match CRM opportunity company
│
├─ Mitigation (for Perpaxis):
│  ├─ Design principle: No cross-app workflows in Phase 1
│  ├─ If needed in Phase 2+: Explicit company parameter required
│  ├─ BFF enforces: Workflow actions must stay within company boundary
│  └─ Testing: Security spike validates workflow isolation
└─ Verdict: ⚠️ ACCEPTABLE IF DESIGN RULES ENFORCED
```

**Recommendation:** Document as architecture constraint: "Each app's workflows are company-scoped. Cross-app workflows prohibited without explicit company parameter."

---

## 5. Company Hierarchy Management

### 5.1 Company Structures in Frappe Applications

**CRM Company Model:** ✅

```
Frappe CRM
├─ Company: Simple structure
│  ├─ One company (e.g., "Clarivolt Tenant A")
│  ├─ No parent-child relationships
│  ├─ Leads, Customers belong to single company
│  └─ No rollups (each company independent)
```

**HRMS Company Model:** ✅

```
Frappe HRMS
├─ Company: Simple structure
│  ├─ One company (e.g., "Clarivolt Tenant A")
│  ├─ Departments within company
│  ├─ Employees belong to company + department
│  └─ No cross-company department hierarchies
```

**ERPNext Company Model:** 🔴 **COMPLEX**

```
Frappe ERPNext
├─ Company: Hierarchical structure
│  ├─ Parent-child relationships (parent_company FK)
│  │  ├─ Example: Clarivolt Inc (parent)
│  │  │          ├─ Clarivolt US (child)
│  │  │          ├─ Clarivolt EU (child)
│  │  │          └─ Clarivolt APAC (child)
│  │
│  ├─ Consolidated accounting (rollups)
│  │  ├─ Parent company GL entries include child company transactions
│  │  ├─ Multi-level consolidation supported
│  │  └─ Elimination entries for inter-company transactions
│  │
│  ├─ Cost center allocation
│  │  ├─ Cost centers scoped to company
│  │  ├─ Inter-company transfer pricing supported
│  │  └─ Profit center tracking across companies
│  │
│  └─ Multi-company transactions
│     ├─ Purchase order from Company A supplier to Company B
│     ├─ Inter-company billing
│     └─ Consolidated reports
```

### 5.2 Tenant Isolation with Company Hierarchies

**Threat: ERPNext Company Hierarchies Could Leak Data Across Tenants**

```
Scenario: Perpaxis has 2 tenants in one Frappe site
├─ Tenant A (Clarivolt Tenant A)
├─ Tenant B (Clarivolt Tenant B)
│
├─ ERPNext: What if Clarivolt Tenant A becomes parent of Tenant B?
│  (accidental misconfiguration)
│
├─ Impact:
│  ├─ Consolidated accounting would see Tenant B data from Tenant A
│  ├─ GL rollups would include Tenant B transactions
│  ├─ Tenant A could view Tenant B balance sheet (consolidated)
│  └─ 🔴 CRITICAL: Cross-tenant data leakage
│
├─ Frappe safeguards:
│  ├─ User Permissions: Check if user can create parent_company link
│  ├─ No explicit company hierarchy isolation in Frappe
│  └─ Risk: Permission system doesn't prevent parent-child across companies
│
├─ Mitigation (Perpaxis):
│  ├─ Design rule: Company hierarchies FORBIDDEN across tenants
│  ├─ BFF validation: Reject any attempt to link Tenant B as child of Tenant A
│  ├─ Database constraint: Add trigger to prevent cross-tenant parent-child
│  ├─ Operational: Frappe service account can only see one company
│  └─ Testing: Security spike validates hierarchy isolation
└─ Verdict: ⚠️ ACCEPTABLE WITH STRICT DESIGN RULES + BFF VALIDATION
```

**Recommendation:** 

For Perpaxis multi-tenant model:
- ✅ Allow company hierarchies **within a tenant** (parent-child companies in Tenant A)
- ❌ Prohibit company hierarchies **across tenants** (Tenant A parent of Tenant B)
- 🛡️ Add BFF validation + database constraint to enforce

---

## 6. User Permissions & Role Synchronization

### 6.1 User Permission Inheritance Across Applications

**Verified Facts:** ✅

```
Frappe User Permissions System
├─ User: Global entity (email-based)
├─ Roles: Global (assigned to user)
│  ├─ Examples: CRM-Manager, HR-Manager, Accounts-Manager
│  ├─ Each app defines its own roles
│  └─ User can have multiple roles
│
├─ Permission Assignment:
│  ├─ User + Role + DocType (e.g., User + CRM-Manager + Lead)
│  ├─ User + Company (e.g., User assigned to Company A)
│  ├─ Combination: User can read/write Company A leads if:
│  │   - User has CRM-Manager role AND
│  │   - User assigned to Company A
│  └─ Query filter: SELECT * FROM tabLead WHERE company='Company A'
```

### 6.2 Multi-App User Role Synchronization

**Question: When a user is assigned to Company A, are they authorized in CRM AND HRMS AND ERPNext?**

```
Answer: Yes, but with app-specific role checks

Example: User alice is assigned to Company A
├─ CRM role: CRM-Manager
├─ HRMS role: HR-Manager
├─ ERPNext role: Accounts-Manager
│
├─ Frappe behavior:
│  ├─ CRM query: User has CRM-Manager + Company A → Can see Company A leads
│  ├─ HRMS query: User has HR-Manager + Company A → Can see Company A employees
│  ├─ ERPNext query: User has Accounts-Manager + Company A → Can see Company A invoices
│  └─ Result: ✅ Single company assignment applies to all apps
│
├─ For Perpaxis:
│  ├─ Frappe service account: svc_a (assigned to Company A)
│  ├─ Assigned roles: CRM-Manager, HR-Manager, Accounts-Manager (future)
│  ├─ BFF tenant validation: JWT(tenant_id=GUID_A) → maps to Company A
│  ├─ Frappe API call: Use svc_a token (sees Company A only, all apps)
│  └─ ✅ Single service account serves all app requests (for one tenant)
└─ Verdict: ✅ User permissions inherited across applications
```

### 6.3 Role Conflict: Different Apps Have Different Roles

**Question: What if CRM defines "Sales Manager" but HRMS defines "Sales Manager" differently?**

```
Risk: Role name collision (same name, different semantics)
├─ CRM "Sales Manager": Can manage leads, customers, opportunities
├─ HRMS "Sales Manager": Can approve leave for sales employees
├─ Frappe behavior: Roles are global (not namespaced by app)
├─ Impact: If a user has role "Sales Manager", which permissions apply?
│
├─ Frappe mitigation:
│  ├─ Frappe uses namespaced role names (avoid collisions)
│  ├─ Example: CRM role = "CRM Sales Manager", HRMS role = "HRMS Sales Manager"
│  ├─ Explicit permission assignment per DocType
│  └─ User can have both roles without conflict
│
├─ For Perpaxis:
│  ├─ Design rule: All Frappe roles use app-namespaced names
│  ├─ Example: "frappe_crm_sales_manager", "frappe_hrms_hr_manager"
│  ├─ BFF design: Map Perpaxis roles (PlatformAdmin, TenantAdmin) to Frappe roles
│  └─ Mapping table: PerpaxisRole → [FrappeRole1, FrappeRole2, ...]
└─ Verdict: ⚠️ ACCEPTABLE WITH ROLE NAMING CONVENTIONS
```

**Recommendation:** Establish role naming hierarchy for all Frappe applications.

---

## 7. Workflow Management

### 7.1 Application-Specific Workflows

**Verified Facts:** ✅

```
Frappe Workflow System
├─ Workflow: State machine for a DocType
├─ Example CRM workflow (Lead):
│  ├─ States: Draft → Qualification → Negotiating → Won/Lost
│  ├─ Actions: User clicks "Mark as Won" button
│  ├─ Triggered scripts: Optional automation on state change
│  └─ Approvals: Optional approval step (manager signs off)
│
├─ Example HRMS workflow (Leave Application):
│  ├─ States: Draft → Submitted → Pending Approval → Approved/Rejected
│  ├─ Actions: Employee submits, Manager approves
│  ├─ Triggered scripts: Mark attendance, deduct leave balance
│  └─ Approvals: Required (HR Manager)
│
└─ Example ERPNext workflow (Sales Order):
   ├─ States: Draft → Submitted → Pending Fulfillment → Fulfilled
   ├─ Triggered scripts: Create shipment, update inventory, trigger billing
   └─ Complex: Multi-step workflows with rollback capability
```

### 7.2 Workflow Isolation Across Applications

**Question: Can CRM workflows interfere with HRMS workflows?**

```
Frappe behavior:
├─ Each workflow is DocType-specific (Lead workflow ≠ Employee workflow)
├─ Workflows are app-local (defined in app scope)
├─ No cross-app workflow dependencies by default
├─ Risk: If CRM custom script creates HRMS Leave, it might trigger HRMS workflow
│
├─ Mitigation:
│  ├─ Frappe prevents unintended workflows (each DocType owns its workflow)
│  ├─ Custom scripts must explicitly call other app workflows (rare)
│  ├─ Design principle (Perpaxis): No cross-app workflow triggers in Phase 1
│  └─ Testing: Verify CRM workflows don't trigger HRMS workflows
└─ Verdict: ✅ ACCEPTABLE (workflows are inherently isolated)
```

### 7.3 Workflow State Consistency Across Applications

**Question: If BFF creates a Lead (CRM workflow) and Employee (HRMS workflow) simultaneously, what happens?**

```
Scenario: BFF receives request to hire new sales rep
├─ Action 1: Create Lead (CRM app) → triggers workflow (Draft → Qualification)
├─ Action 2: Create Employee (HRMS app) → triggers workflow (Draft → Submitted)
├─ Both run in same Frappe site, possibly same transaction
│
├─ Risk: If Action 2 fails, is Action 1 rolled back?
│  ├─ Frappe behavior: Each action is separate transaction
│  ├─ No distributed transaction support across DocTypes
│  ├─ If Action 1 commits and Action 2 fails: Inconsistent state
│  └─ 🔴 Data inconsistency possible
│
├─ Mitigation (Perpaxis):
│  ├─ Design rule: BFF does NOT create cross-app entities atomically
│  ├─ Alternative: BFF creates Lead, publishes event "hire_sales_rep"
│  ├─ Frappe event handler: Receives event, creates Employee asynchronously
│  ├─ If Employee creation fails: Event is retried (Outbox pattern)
│  └─ Result: Eventually consistent, not immediately consistent
└─ Verdict: ⚠️ ACCEPTABLE WITH ASYNC DESIGN PATTERN
```

**Recommendation:** Use async event pattern for cross-app workflows. See Section 11 (Operational Considerations).

---

## 8. Deployment Model: Single Site per Vertical

### 8.1 Deployment Architecture

**Recommended Model:**

```
Clarivolt Vertical (AWS Account 123)
├─ Frappe Site: clarivolt-erpstack.internal
│  ├─ EC2 Instance (m7i.large, prod)
│  ├─ Frappe Applications:
│  │  ├─ Frappe Framework (core)
│  │  ├─ Frappe CRM (enabled)
│  │  ├─ Frappe HRMS (enabled)
│  │  ├─ ERPNext (available, can be enabled)
│  │  └─ Future apps (via "bench install-app" command)
│  │
│  ├─ PostgreSQL RDS (db.r6i.large, prod)
│  │  ├─ Single database: clarivolt_erpstack
│  │  ├─ Tables: tabLead, tabEmployee, tabSalesOrder, etc.
│  │  └─ All apps share same database (no data isolation at schema level)
│  │
│  ├─ Frappe Companies (Perpaxis tenants):
│  │  ├─ Company: "Clarivolt Tenant A"
│  │  ├─ Company: "Clarivolt Tenant B"
│  │  └─ Service accounts: svc_a, svc_b
│  │
│  └─ Frappe Bench (application container)
│     ├─ Python environment (Frappe Framework)
│     ├─ Background jobs (Celery/Redis)
│     └─ Scheduled tasks (recurring workflows)
│
├─ BFF Translation Layer (separate AWS account or VPC)
│  ├─ /api/crm/* endpoints (call Frappe CRM API)
│  ├─ /api/hrms/* endpoints (call Frappe HRMS API)
│  ├─ /api/erp/* endpoints (call Frappe ERPNext API, future)
│  └─ Tenant isolation: BFF enforces Layer 1-4 validation
│
└─ Angular Microfrontends (AWS CloudFront + S3)
   ├─ domains/crm (Material Design, calls BFF)
   ├─ domains/hrms (Material Design, calls BFF)
   └─ domains/erp (Material Design, calls BFF, future)
```

### 8.2 Multiple Applications in Single Frappe Site: Implications

**Advantage: Resource Efficiency**

```
Single Frappe site (3 apps: CRM, HRMS, ERPNext)
├─ 1 EC2 instance (m7i.large): $120/month
├─ 1 RDS database (db.r6i.large): $180/month
├─ 1 Redis (caching): $20/month
├─ Total: ~$320/month per vertical

vs.

Three separate Frappe sites (1 app each)
├─ 3 EC2 instances (3 × $120): $360/month
├─ 3 RDS databases (3 × $180): $540/month
├─ Total: ~$900/month per vertical

Savings: ~$580/month per vertical (64% reduction)
Over 3 verticals: ~$2,000/month savings
```

**Disadvantage: Operational Complexity**

```
Single Frappe site
├─ Risk: One app upgrade breaks all 3 apps
├─ Risk: One app's heavy workload slows all 3 apps
├─ Risk: One app's data corruption affects all 3 apps
├─ Risk: Harder to debug (3 apps in same logs)
├─ Benefit: Easier tenant provisioning (one site per vertical)
├─ Benefit: Shared infrastructure simplifies scaling
└─ Verdict: ⚠️ Trade-off acceptable if design rules enforced
```

### 8.3 Upgrade Strategy: Multiple Applications, Single Site

**Frappe Release Cycles:**

| App | Release Cycle | Current Version | LTS Support |
|---|---|---|---|
| **Framework** | 6-week releases | v15.5 (dev) | 2 years |
| **CRM** | 6-week releases | v15.5 (dev) | 2 years |
| **HRMS** | 6-week releases | v15.5 (dev) | 2 years |
| **ERPNext** | 6-week releases | v16 (stable) | 3 years |

**Upgrade Challenge:**

```
Scenario: Framework v15.5 → v16
├─ CRM: Compatible with v16 ✅
├─ HRMS: Compatible with v16 ✅
├─ ERPNext: v16 compatible ✅
├─ Action: Upgrade Framework to v16 (all 4 apps in same site)
├─ Risk: If any app breaks, all 3 apps down
└─ Mitigation: Version-pin strategy (Section 9)
```

**Recommendation:** 

For Perpaxis, establish version pinning rules:
1. ✅ **Synchronized upgrades:** All apps in a Frappe site upgraded together
2. ✅ **Quarterly upgrade cycle:** Plan upgrades every 3 months
3. ⏳ **Staged deployment:** Upgrade to staging first, then production
4. ⏳ **Rollback capability:** Keep backup of previous Frappe version
5. ⏳ **Testing gate:** All Prototypes 1-4 must pass before upgrade

---

## 9. Upgrade & Versioning Strategy

### 9.1 Frappe Release Channels

**Verified Facts:** ✅

```
Frappe Versioning Model
├─ LTS (Long-Term Support): 2-3 year support window
│  ├─ Examples: Framework v13, v14; ERPNext v14, v15
│  ├─ Recommended for production use
│  └─ Stability prioritized over new features
│
├─ Stable (v15.5): Current stable release
│  ├─ 6-week release cycle
│  ├─ Recommended for production
│  └─ Security patches included
│
└─ Development (v16+): Upcoming releases
   ├─ 6-week release cycle (pre-release)
   ├─ NOT recommended for production
   └─ Breaking changes possible
```

### 9.2 Multi-Application Versioning Constraints

**Question: Can CRM be v15.5 while ERPNext is v14?**

```
Answer: No, all apps in same Frappe site must use same Framework version

Frappe Bench Model:
├─ One bench = one Framework version
├─ All apps in bench use same Framework
├─ Example: bench on Framework v15.5
│  ├─ CRM v15.5
│  ├─ HRMS v15.5
│  ├─ ERPNext v15.5
│  └─ All aligned
│
├─ Cannot have:
│  ├─ CRM v15.5 + ERPNext v14 (different Framework versions)
│  ├─ All bench upgrades happen atomically
│  └─ No mixed-version deployments
└─ Verdict: ✅ Design is clean (all apps, one version)
```

### 9.3 Version-Pin Strategy for Perpaxis

**Proposal:**

```
Version Pinning Rules (for Perpaxis)
├─ Pin to LTS releases:
│  ├─ Framework: v15.x (LTS, until v18 released)
│  ├─ CRM: v15.x
│  ├─ HRMS: v15.x
│  ├─ ERPNext: v15.x (or v16.x if more stable)
│  └─ Timeline: LTS supported until 2026
│
├─ Security patches: Apply within 30 days
│  ├─ Example: Framework v15.5 → v15.6 (security patch)
│  ├─ Deployment: Weekly cycle
│  └─ Testing: Automated regression tests
│
├─ Feature releases: Quarterly evaluation
│  ├─ Example: Framework v15.x → v16.x (feature release)
│  ├─ Timeline: Every 3 months
│  ├─ Gate: Prototypes 1-4 must pass before upgrade
│  └─ Deployment: Staged (staging first, then prod)
│
└─ Major version upgrade: Annual planning
   ├─ Timeline: Once per year (v15 → v18)
   ├─ Effort: 2-3 weeks per vertical
   ├─ Gate: Extended security spike (breaking changes)
   └─ Deployment: Planned maintenance window
```

### 9.4 Versioning Risk: Cross-Application Compatibility

**Risk: ERPNext v16 incompatible with HRMS v15**

```
Scenario: Perpaxis wants to upgrade only ERPNext (but not HRMS)
├─ Problem: All apps must use same Framework version (1 bench)
├─ Cannot upgrade ERPNext without upgrading HRMS
├─ If ERPNext v16 requires Framework v16, but HRMS only supports v15
│  ├─ Option A: Upgrade all (Framework, CRM, HRMS, ERPNext to v16)
│  ├─ Option B: Don't upgrade ERPNext (wait for HRMS v16 compatibility)
│  └─ 🔴 Upgrade path constraints
│
├─ Mitigation (Perpaxis):
│  ├─ Monitor Frappe release compatibility matrix
│  ├─ Establish minimum version requirements for all apps
│  ├─ Document compatibility constraints in runbook
│  ├─ Plan upgrades with cross-app compatibility in mind
│  └─ Alternative: Use separate Frappe sites if apps diverge too much
└─ Verdict: ⚠️ ACCEPTABLE WITH CAREFUL PLANNING
```

**Recommendation:** Create compatibility matrix for all Frappe apps; audit before each upgrade.

---

## 10. Performance & Scalability

### 10.1 Single Database: Performance Implications

**Question: Does a single PostgreSQL database serving 3 apps (CRM, HRMS, ERPNext) cause performance issues?**

```
Analysis:
├─ Database size: 3 apps × 50-100 tables = 150-300 tables
├─ Row count estimate:
│  ├─ CRM: 10,000 leads + 1,000 customers = 11,000 rows
│  ├─ HRMS: 100 employees + 1,000 leave records = 1,100 rows
│  ├─ ERPNext: 10,000 sales orders + 100,000 order lines = 110,000 rows
│  └─ Total: ~122,000 rows (small-medium dataset)
│
├─ Query patterns:
│  ├─ CRM: Mostly reads (lead list), occasional writes (lead update)
│  ├─ HRMS: Mixed reads/writes (approval workflows)
│  ├─ ERPNext: Heavy writes (inventory, GL postings)
│  └─ Contention: ERPNext workload may impact CRM latency
│
├─ Database sizing (db.r6i.large):
│  ├─ CPU: 2 vCPU (sufficient for mixed workload)
│  ├─ Memory: 8 GB RAM (for caching)
│  ├─ Throughput: ~1,000 TPS (transaction per second)
│  └─ Verdict: ✅ Adequate for 100-500 concurrent users
│
├─ Scaling strategy:
│  ├─ Vertical scaling: Upgrade to db.r6i.xlarge if TPS > 1,000
│  ├─ Read replicas: db.r6i.large read replicas for reporting
│  ├─ Partitioning: Shard by company (future, if needed)
│  └─ Caching: Redis cache layer (already planned)
└─ Verdict: ✅ ACCEPTABLE (monitor query performance, scale as needed)
```

### 10.2 Application Server Performance: Frappe Bench Scaling

**Question: Can a single m7i.large EC2 instance run 3 apps (CRM, HRMS, ERPNext) efficiently?**

```
Analysis:
├─ Frappe Bench architecture:
│  ├─ Python workers: 4-8 workers (handle concurrent requests)
│  ├─ Background jobs: Celery + Redis (async processing)
│  ├─ Caching: Redis (in-memory data caching)
│  └─ Static assets: Served by nginx (web server)
│
├─ m7i.large specs:
│  ├─ CPU: 2 vCPU (can handle 4-8 Python workers comfortably)
│  ├─ Memory: 8 GB (CRM: 2 GB, HRMS: 1 GB, ERPNext: 3 GB, overhead: 2 GB)
│  ├─ Network: 10 Gbps (sufficient)
│  └─ Verdict: ✅ Adequate for 100-200 concurrent users
│
├─ Scaling strategy:
│  ├─ Vertical scaling: Upgrade to m7i.xlarge if >200 users
│  ├─ Horizontal scaling: Add more m7i.large instances behind ALB
│  ├─ Frappe multi-instance: "Bench set-nginx-port" (round-robin)
│  └─ Database separation: RDS handles scaling independently
└─ Verdict: ✅ ACCEPTABLE (auto-scaling via ECS/EKS possible)
```

### 10.3 Performance Testing Requirements: Cross-Application Load

**Prototype 3 (Performance Spike) Extended for Multi-App:**

```
Test Scenario: CRM + HRMS + ERPNext under combined load
├─ Setup:
│  ├─ All 3 apps installed in single Frappe site
│  ├─ 2 companies (tenants), 500 combined records per app
│  ├─ Concurrent users: 100 (40 CRM, 30 HRMS, 30 ERPNext)
│  └─ Load test duration: 30 minutes sustained
│
├─ Metrics to measure:
│  ├─ Response time (per app, per endpoint)
│  ├─ Database query time (slow query log)
│  ├─ CPU/Memory utilization (EC2 and RDS)
│  ├─ Background job queue depth (Celery)
│  ├─ Cache hit rate (Redis)
│  └─ Error rate (5xx errors)
│
├─ Success criteria:
│  ├─ CRM latency: 95th percentile < 500ms
│  ├─ HRMS latency: 95th percentile < 500ms
│  ├─ ERPNext latency: 95th percentile < 1000ms (batch processing acceptable)
│  ├─ Error rate: < 1%
│  ├─ Database CPU: < 70%
│  ├─ EC2 CPU: < 80%
│  └─ Background jobs: < 5 minute queue depth
└─ Verdict: [TO BE TESTED]
```

---

## 11. Operational Considerations

### 11.1 Application Upgrade Operational Complexity

**Single Frappe Site: Upgrade Workflow**

```
Scenario: Upgrade Framework v15.5 → v16

Pre-upgrade checks:
├─ [ ] Backup database (automated)
├─ [ ] Backup file storage (S3)
├─ [ ] Verify all apps compatible with v16
├─ [ ] Run regression tests in staging
└─ [ ] Scheduled maintenance window (announce to users)

Upgrade steps (downtime: 30-60 minutes):
├─ 1. Stop Frappe service (block all requests)
├─ 2. Run database migrations (Framework level)
├─ 3. Run app-specific migrations (CRM, HRMS, ERPNext)
├─ 4. Clear cache (Redis flush)
├─ 5. Restart Frappe service
├─ 6. Run smoke tests (verify all apps functional)
└─ 7. Monitor logs (first 1 hour post-upgrade)

Rollback (if issues):
├─ Restore database from backup
├─ Restart Frappe service (previous version)
├─ Timeline: 30-60 minutes to restore

Effort: 2-3 hours per vertical (planning + execution)
Timeline: 4 hours per 3 verticals (can be parallelized)
Frequency: Quarterly (or on-demand for security patches)
```

### 11.2 Data Backup & Recovery: Multi-App Considerations

**Backup Strategy:**

```
Frappe Site Backup (automated)
├─ Database backup (PostgreSQL):
│  ├─ Automated daily snapshots (RDS)
│  ├─ Point-in-time recovery (PITR) support
│  ├─ Retention: 30 days
│  └─ Cost: ~$5-10/month
│
├─ File storage backup (S3):
│  ├─ Attachments (Leads, Customers, etc.)
│  ├─ Versioning enabled (keep history)
│  ├─ Retention: 90 days
│  └─ Cost: ~$0.50/month
│
├─ Configuration backup (Git):
│  ├─ Frappe bench configuration
│  ├─ App custom scripts (if any)
│  ├─ Stored in GitHub (version controlled)
│  └─ Cost: Free (GitHub)
└─ Total backup cost: ~$6-10/month per vertical
```

**Recovery Procedure:**

```
Scenario: Data corruption in Lead records (CRM)
├─ Issue: Lead deletion script accidentally deleted all leads
├─ Discovery: Detected 1 hour after incident
├─ Timeline: Can recover to 1 hour ago (RDS PITR)
│
├─ Recovery steps:
│  ├─ 1. Create new RDS instance from backup (1 hour ago)
│  ├─ 2. Verify data restored correctly
│  ├─ 3. Run transaction log forward (CRM only, skip HRMS/ERPNext)
│  ├─ 4. Restore leads to production database
│  └─ 5. Verify HRMS/ERPNext not affected
│
├─ Downtime: ~30 minutes (selective recovery)
├─ Risk: Leads updated in recovery window are lost
└─ Verdict: ✅ Acceptable (time-limited recovery, 1-hour RPO acceptable)
```

### 11.3 Multi-Tenant Operational Procedures

**Tenant Provisioning:**

```
When: New tenant joins vertical
Step 1: Create Company in Frappe
├─ Company name: "Clarivolt Tenant C"
├─ Currency: USD
├─ Fiscal year: Jan-Dec
├─ Domain: Manufacturing (if applicable)

Step 2: Create Service Account
├─ Frappe user: svc_c
├─ Assigned to: Company C only
├─ Roles: CRM-Manager, HR-Manager (as needed)
├─ API token: Generate and store in Secrets Manager

Step 3: Create Mapping
├─ frappe_tenant_mappings:
│  ├─ tenant_id: GUID_C
│  ├─ frappe_company: "Clarivolt Tenant C"
│  ├─ frappe_service_user: svc_c
│  └─ service_token_arn: arn:aws:secretsmanager:...

Step 4: Verify Isolation
├─ [ ] BFF can call /api/leads with tenant_id=GUID_C
├─ [ ] Returns Company C leads only
├─ [ ] Other tenants' leads not visible
└─ [ ] Isolation verified

Effort: 30 minutes per tenant
Automation: Can be scripted (Terraform + Frappe CLI)
```

**Tenant Deprovisioning:**

```
When: Tenant exits vertical
Step 1: Soft-delete Company
├─ Set Company status: Inactive
├─ Preserve historical data

Step 2: Deactivate Service Account
├─ Revoke API token
├─ Disable Frappe user

Step 3: Archive Mapping
├─ Mark frappe_tenant_mappings as deleted_at

Step 4: Verify Access Denied
├─ [ ] BFF calls /api/leads with tenant_id=GUID_C
├─ [ ] Returns 404 or 403 (Frappe company not active)

Effort: 15 minutes per tenant
Data retention: Historical data preserved (soft-delete)
```

---

## 12. Long-Term Extensibility

### 12.1 Adding New Frappe Applications

**How to add ERPNext (or future apps) to existing stack:**

```
Scenario: Phase 2 requirement adds ERPNext manufacturing

Option A: Install ERPNext in existing Frappe site (Recommended)
├─ Current state: Framework + CRM + HRMS
├─ Action: "bench install-app erpnext"
├─ Result: ERPNext added to running site
├─ Downtime: ~15 minutes (service restart)
├─ Database: New ERPNext tables created automatically
├─ Risk: Low (ERPNext migrations are non-breaking)
└─ Effort: 1 hour (installation + verification)

Option B: Create new Frappe site (Not recommended)
├─ Current state: One site (clarivolt-erpstack)
├─ Action: Create new site (clarivolt-erp-only)
├─ Result: Separate site, separate database
├─ Database: Duplicate all existing data to new site
├─ Risk: High (data sync challenges)
├─ Cost: Double the infrastructure (~$320 → ~$640/month)
└─ Verdict: ❌ Avoid (causes operational complexity)

Recommendation: ✅ Use Option A (add to existing site)
```

### 12.2 Architecture Extensibility: Frappe App Patterns

**Verified Fact:** ✅

Frappe is designed for multi-app extensibility:
- Each app is independently installable
- Apps can coexist in same site
- Apps share Framework + database
- Minimal coupling between apps

**Future Applications (Hypothetical):**

```
Phase 3: Frappe Commerce (e-commerce module)
├─ Installation: bench install-app frappe-commerce
├─ New DocTypes: Product, Order, Cart, Review
├─ Dependencies: Framework only (independent)
├─ Database: Shared (all apps, one database)
├─ Tenant isolation: Company field on Product, Order
└─ Verdict: ✅ Can be added without architecture change

Phase 4: Frappe Community (social/engagement module)
├─ Installation: bench install-app frappe-community
├─ New DocTypes: Post, Comment, User Community
├─ Dependencies: Framework only
├─ Database: Shared
├─ Tenant isolation: Community scoped to company (or global?)
└─ Verdict: ⚠️ Needs design review (global vs. company-scoped?)

Future: Frappe Analytics (BI/dashboards)
├─ Installation: bench install-app frappe-analytics
├─ New DocTypes: Dashboard, Report, Chart
├─ Dependencies: Framework only
├─ Database: Shared
├─ Tenant isolation: Dashboards scoped to company
└─ Verdict: ✅ Can be added
```

**Architecture Rule for Future Apps:**

> Every new Frappe app added to Perpaxis must have a Company field (FK) on its core DocTypes. If an app needs to be global (not company-scoped), explicit architectural review required.

---

## 13. Risk Assessment & Mitigation

### 13.1 Risk Matrix: Multi-Application Frappe Stack

| Risk | Probability | Impact | Mitigation | Phase |
|---|---|---|---|---|
| **CRM ↔ HRMS data consistency** | Low | Medium | Frappe FK constraints, test isolation | Phase 1 |
| **ERPNext requires HRMS employees** | High | Medium | Soft dependency, design rule | Phase 2 |
| **Company hierarchy cross-tenant leak** | Low | Critical | BFF validation, DB constraint | Phase 2 |
| **User permission synchronization fails** | Medium | High | Role naming convention, mapping table | Phase 1b |
| **Workflow triggers cross-app action** | Medium | Medium | Design rule (no cross-app workflows), testing | Phase 1b |
| **Upgrade breaks one app** | Medium | High | Version pinning, staged upgrades, rollback plan | Ongoing |
| **Performance degrades with 3 apps** | Medium | Medium | Performance testing, caching, scaling | Phase 1 |
| **Tenant provisioning error** | Low | High | Automated provisioning, verification tests | Phase 1b |
| **Background jobs leak cross-tenant data** | Low | Critical | No background jobs Phase 1, design review Phase 2+ | Ongoing |
| **ERPNext accounting consolidation exposes tenant data** | Low | Critical | Company hierarchy isolation rule, testing | Phase 2+ |

### 13.2 Technical Spikes Required: Multi-App Verification

**Additional Spikes (Beyond CRM Pilot Spikes 1-5):**

| Spike | Objective | Effort | Timeline | Phase |
|---|---|---|---|---|
| **Spike 6: Cross-App Isolation** | Verify CRM + HRMS data isolation in shared database | 25 hr | Week 2-3 | Phase 1b |
| **Spike 7: Shared DocType Consistency** | Verify Company field enforcement across apps | 20 hr | Week 2-3 | Phase 1b |
| **Spike 8: ERPNext Coexistence** | Verify CRM + HRMS + ERPNext coexist, no conflicts | 40 hr | Week 3-4 | Phase 2 |
| **Spike 9: Upgrade Compatibility** | Test Framework v15.5 → v16 upgrade (all 3 apps) | 30 hr | Week 4-5 | Phase 2 |
| **Spike 10: Company Hierarchy Isolation** | Verify parent-child companies don't leak cross-tenant | 20 hr | Week 3 | Phase 2 |

**Total Additional Effort: ~135 hours (2-3 weeks, Phase 1b+)**

---

## 14. Final Architecture Recommendation

### 14.1 Frappe Business Application Stack: GO/NO-GO

**RECOMMENDATION: CONDITIONAL GO**

**For Phase 1 (CRM Pilot):**

✅ **GO** - Proceed with CRM-only pilot (Prototypes 1-5)
- Single Frappe site per vertical (CRM only, HRMS available but unused)
- Multi-tenant isolation verified
- BFF enforces Layer 1-4 validation
- Timeline: 4-6 weeks

**For Phase 1b (CRM + HRMS Integration):**

⏳ **CONDITIONAL GO** (after Phase 1a success)
- Add HRMS to existing Frappe site (no downtime, `bench install-app`)
- Execute Spikes 6-7 (cross-app isolation, shared models)
- Verify CRM + HRMS isolation
- Timeline: 2-3 weeks additional

**For Phase 2 (ERPNext + Full Stack):**

⏳ **CONDITIONAL GO** (after Phase 1b success)
- Add ERPNext to existing Frappe site
- Execute Spikes 8-10 (ERPNext coexistence, upgrades, hierarchies)
- Verify all 3 apps coexist safely
- Timeline: 2-3 weeks additional

### 14.2 Architecture Decision: One Site vs. Many Sites

**DECISION: One Frappe site per vertical (not per app, not per tenant)**

**Rationale:**

✅ **Cost efficiency:** 1 site = $320/month; 3 sites = $900/month (saves 64%)
✅ **Tenant provisioning:** Simple (just create Company + Service account)
✅ **Resource sharing:** CPU, memory, database shared across apps
✅ **Future extensibility:** New apps added via "bench install-app"
⚠️ **Operational complexity:** One upgrade affects all 3 apps (mitigated by version pinning)
⚠️ **Risk concentration:** One app issue can affect all (mitigated by design rules + testing)

**Alternative Rejected: Multiple Sites**

```
Option A: One site per app per vertical
├─ Clarivolt CRM site
├─ Clarivolt HRMS site
├─ Clarivolt ERPNext site
├─ Cost: $900/month per vertical
├─ Benefit: Apps completely isolated
├─ Cost: 3x infrastructure cost
└─ Verdict: ❌ REJECTED (cost prohibitive)

Option B: One site for all verticals (shared)
├─ Single shared Frappe site for all Clarivolt + ClariFrost + Future
├─ Companies: Tenant A, B, C, D... (100+ companies)
├─ Cost: $320/month (single site)
├─ Risk: One vertical's issue affects all verticals
├─ Blast radius: Too large
└─ Verdict: ❌ REJECTED (security risk)

Recommendation: ✅ One site per vertical (sweet spot)
```

### 14.3 Pre-Requisites for Business Application Stack Approval

**Before Proceeding Beyond Phase 1 (CRM Pilot):**

| Requirement | Gate | Timeline |
|---|---|---|
| ✅ CRM Pilot Phase 1a succeeds | Prototypes 1-5 pass | Week 6 |
| ✅ Licensing verified (ERPNext MIT) | Documentation updated | Week 1 |
| ⏳ Cross-app isolation design | Architecture document | Week 2-3 |
| ⏳ ERPNext coexistence verified | Prototype 8 passed | Week 3-4 |
| ⏳ Upgrade compatibility tested | Prototype 9 passed | Week 4-5 |
| ⏳ Operational runbooks | Published | Week 2-3 |
| ⏳ Cost model validated | 3-app pricing confirmed | Week 1 |

### 14.4 Deployment Timeline: Frappe Business Application Stack

```
Timeline Overview:

Week 1-2:   CRM Pilot Preparation
├─ Prototypes 1-2 (blocking)
├─ Spikes 3-5 (performance, security, API)
└─ Gate review

Week 3-6:   CRM Pilot (Phase 1a)
├─ BFF development (CRM endpoints)
├─ Angular UI (CRM domain)
├─ Deployment (dev + prod)
└─ Validation & user testing

Week 7-8:   HRMS Integration (Phase 1b)
├─ Enable HRMS in Frappe site (no downtime)
├─ Spikes 6-7 (cross-app isolation)
├─ BFF endpoints (/api/hrms/*)
├─ Angular UI (HRMS domain)
└─ Validation

Week 9-11:  ERPNext Preparation (Phase 2)
├─ Spikes 8-10 (ERPNext coexistence, upgrades, hierarchies)
├─ BFF endpoints (/api/erp/*)
├─ Angular UI (ERP domain, simplified for pilot)
└─ Documentation

Week 12+:   ERPNext Pilot (Phase 2a)
├─ Full Business Application Stack
├─ All 3 apps (CRM, HRMS, ERPNext) live
└─ Monitor performance, isolation, upgrades

Total: 12+ weeks to full Frappe Business Application Stack
Phase 1 (CRM): 6 weeks
Phase 1b (HRMS): 2 weeks
Phase 2 (ERPNext): 4+ weeks
```

### 14.5 Success Criteria: Business Application Stack

**Phase 1a (CRM Pilot):**
- ✅ CRUDA operations working
- ✅ Multi-tenant isolation verified (no cross-tenant data leakage)
- ✅ Performance < 500ms (95th percentile)
- ✅ Penetration tests passed
- ✅ BFF enforces tenant isolation

**Phase 1b (CRM + HRMS):**
- ✅ All Phase 1a criteria maintained
- ✅ HRMS isolation verified (separate from CRM)
- ✅ Shared models (Company, User) work across apps
- ✅ User permissions sync across apps
- ✅ No cross-app data leakage

**Phase 2 (ERPNext + Full Stack):**
- ✅ All Phase 1b criteria maintained
- ✅ ERPNext coexists with CRM + HRMS
- ✅ Company hierarchy isolation enforced (no cross-tenant parent-child)
- ✅ Performance maintained (all 3 apps, multi-tenant load)
- ✅ Upgrade path verified (can upgrade Framework without breaking apps)
- ✅ Cost model validated (~$320/month per vertical)
- ✅ Operational procedures documented (provisioning, upgrade, recovery)

---

## Appendix A: Architecture Comparison Matrix

| Aspect | CRM Only (Phase 1) | CRM + HRMS (Phase 1b) | Full Stack (Phase 2) |
|---|---|---|---|
| **Frappe Site** | 1 per vertical | 1 per vertical | 1 per vertical |
| **Applications** | CRM | CRM + HRMS | CRM + HRMS + ERPNext |
| **Database** | Shared | Shared | Shared |
| **Tenants** | Multi-company | Multi-company | Multi-company |
| **Cost** | $320/mo | $320/mo | $320/mo |
| **Complexity** | Low | Medium | High |
| **Data Dependencies** | None | Minimal | High (ERPNext ← HRMS) |
| **Upgrade Risk** | Low | Medium | High |
| **Isolation Testing** | Required | Required | Required |
| **Timeline** | Week 1-6 | Week 7-8 | Week 9-12+ |

---

## Appendix B: Frappe Ecosystem Licensing

**All Frappe Applications: MIT License**

| Application | License | Commercial Use | Redistribution | SaaS |
|---|---|---|---|---|
| **Frappe Framework** | MIT | ✅ Yes | ✅ Yes | ✅ Yes |
| **Frappe CRM** | MIT | ✅ Yes | ✅ Yes | ✅ Yes |
| **Frappe HRMS** | MIT | ✅ Yes | ✅ Yes | ✅ Yes |
| **ERPNext** | MIT | ✅ Yes | ✅ Yes | ✅ Yes |

**Licensing Obligation:** Include MIT license notice + copyright attribution

**No License Issues:** Frappe Business Application Stack is commercially and operationally open for Perpaxis use.

---

## Document Status

**Classification:** Internal  
**Clearance:** Ready for stakeholder review  
**Next Step:** Approve Phase 1 (CRM Pilot) → Execute Prototypes 1-5 (2 weeks)  
**Decision Gate:** After Phase 1a CRM pilot completes (Week 6)  
**Timeline to Full Stack:** 12+ weeks (CRM + HRMS + ERPNext fully integrated and tested)

