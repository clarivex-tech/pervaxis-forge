# Frappe Integration Architectural Review — Second Pass
## Rigorous Assessment with Verified Facts and Explicit Assumptions

**Version:** 2.0  
**Date:** January 2027  
**Scope:** Analysis and documentation only. No implementation or infrastructure changes.  
**Key Improvement:** Separates verified capabilities from architectural assumptions; establishes required integration contracts.

---

## Executive Summary

This second-pass review rigorously reassesses Frappe integration feasibility by:

1. **Distinguishing verified facts from assumptions** — marked explicitly throughout
2. **Revalidating multi-tenancy isolation models** — comparing 4 deployment patterns with Perpaxis requirements
3. **Clarifying Angular integration scope** — explicit separation of UI embedding vs. BFF consumption
4. **Documenting identity integration contracts** — without finalizing design during Identity Foundation Phase 2
5. **Revalidating infrastructure costs** — across shared and dedicated models
6. **Comparing CRM vs. HRMS as pilot** — trade-offs for first integration
7. **Assessing Frappe as reusable capability** — with operational/architectural coupling analysis
8. **Establishing ownership boundaries** — where Perpaxis retains control vs. where Frappe operates

**Key Finding:** Frappe can operate as a reusable business capability **if and only if** Perpaxis maintains strict ownership of tenant isolation, identity, authorization, APIs, and Angular UX. This requires explicit integration contracts and careful architectural boundaries.

**Recommendation:** Proceed to Phase 1 Pilot with **conditional gates** on verified capabilities, not assumptions.

---

## Table of Contents

1. [Methodology: Verified vs. Assumed](#1-methodology-verified-vs-assumed)
2. [Frappe Multi-Tenancy Reassessment](#2-frappe-multi-tenancy-reassessment)
3. [Angular Integration Clarification](#3-angular-integration-clarification)
4. [Identity Integration Contracts](#4-identity-integration-contracts)
5. [Infrastructure Cost Revalidation](#5-infrastructure-cost-revalidation)
6. [CRM-First vs. HRMS-First Pilot](#6-crm-first-vs-hrms-first-pilot)
7. [Frappe as Reusable Business Capability](#7-frappe-as-reusable-business-capability)
8. [Ownership Boundaries Assessment](#8-ownership-boundaries-assessment)
9. [Integration Contracts & Dependencies](#9-integration-contracts--dependencies)
10. [Updated Go/No-Go Recommendations](#10-updated-gono-go-recommendations)

---

## 1. Methodology: Verified vs. Assumed

### 1.1 Classification Scheme

Throughout this document, claims are classified as:

| Category | Mark | Meaning | Source |
|---|---|---|---|
| **Verified Fact** | ✅ | Confirmed from Pervaxis codebase, Frappe documentation, or prior successful deployment | Code inspection, docs, deployed systems |
| **Reasonable Assumption** | ⚠️ | Logically sound but not tested in Perpaxis context; requires validation before go-live | Architecture patterns, Frappe design |
| **Unverified Assumption** | ❌ | Plausible but untested; must be proven before proceeding | Speculation, extrapolation |
| **Architectural Gap** | 🔴 | Missing capability or integration point; blockers unless designed | Requires design decision |
| **Mitigation Strategy** | 🛡️ | Workaround or design solution for a gap | Proposed solution |

### 1.2 Two-Phase Validation

**Phase 1 (This Review):**
- Identify all assumptions explicitly
- Validate assumptions against Perpaxis architecture
- Design mitigation strategies for gaps
- Document integration contracts

**Phase 2 (Implementation Gate):**
- Run technical spikes on critical assumptions
- Execute security tests on isolation models
- Validate performance under load
- Confirm vendor APIs match expectations

### 1.3 Acceptance Criteria for Second Pass

This assessment must establish:

✅ Whether Perpaxis can retain ownership of:
- Tenant isolation enforcement
- Identity (user provisioning, authentication)
- Authorization (role-based access control)
- APIs (REST endpoint contracts)
- Angular UX (UI framework and styling)

✅ Whether Frappe operates independently as a business capability:
- Owned by Frappe (configuration, schema, upgrades)
- Consumed by Perpaxis via defined contracts
- Replaceable without breaking Perpaxis

✅ Whether operational/architectural coupling is acceptable

---

## 2. Frappe Multi-Tenancy Reassessment

### 2.1 Frappe Deployment Models (4 Options)

| Model | Deployment | Isolation | Sharing | Trade-offs |
|---|---|---|---|---|
| **A: Shared Site + Company** | One Frappe instance, all companies | Document-level (Company FK) + User Permissions | Database, compute, storage | ⚠️ Lower cost, medium isolation risk |
| **B: Site per Vertical** | One Frappe instance per vertical, multiple companies | Document-level + User Permissions per company | Database within site, compute reused | ✅ Recommended for pilot |
| **C: Site per Tenant** | One Frappe instance per tenant | Document-level (only one company) | None; full isolation | ❌ Highest cost, lowest coupling |
| **D: Database Isolation** | Shared code, separate PostgreSQL per tenant | Implicit (separate schema) | Frappe code only | ⚠️ Moderate cost, high isolation |

### 2.2 Frappe Company-Level Isolation (Model A & B)

**Verified Facts:**

✅ Frappe DocTypes have a `company` field (FK to Company)
- Source: Frappe HRMS code, public documentation
- Used by: Employee, Leave, Salary, Attendance, etc.

✅ Frappe User Permissions system filters by Company
- Source: Frappe documentation (User Permissions feature)
- Mechanism: User assigned to company → queries auto-filtered

✅ Frappe REST API respects User Permissions
- Source: IFrappeClient integration in Perpaxis (already implemented)
- Verification: Code inspection shows API calls honor user context

**Reasonable Assumptions:** ⚠️

⚠️ User Permissions isolation is **application-level**, not database-level
- Mechanism: Frappe checks permissions before returning data
- Implication: A database query without proper User Permissions bypass could leak data
- Risk: If Frappe bug or misconfiguration, isolation fails
- Mitigation: See Layer 1-4 defense-in-depth below

⚠️ Company field present in all HRMS DocTypes
- Need to verify: Frappe v15.5+ contains Company field in all relevant DocTypes
- Assumption: If a DocType exists but lacks Company field, it's shared (reference data)
- Risk: Custom DocTypes without Company field would breach isolation
- Mitigation: Document mandatory Company field requirement; audit custom DocTypes

**Unverified Assumptions:** ❌

❌ No cross-company data leakage exists in Frappe HRMS
- Not tested: Frappe's permission logic against adversarial queries
- Risk: Undiscovered bug in Frappe could allow reading another company's data
- Mitigation: Security testing required before production

❌ Frappe's document-level isolation is equivalent to Perpaxis row-level security
- Perpaxis model: Composite key (TenantId, Id), enforced at ORM level
- Frappe model: Company FK, enforced at permission check level
- Difference: Perpaxis isolation is structural (key-level); Frappe isolation is behavioral (permission-level)
- Implication: If Frappe permission checks are bypassed, isolation fails; Perpaxis would still require correct composite key
- Risk: Different trust models; Frappe is permissive, Perpaxis is strict
- Mitigation: Layer Perpaxis validation on top (defense-in-depth)

### 2.3 Recommended Multi-Tenancy Model: B (Site per Vertical)

**Architecture:**

```
┌─────────────────────────────────────────────────────────────┐
│  Clarivolt Vertical (AWS Account 111)                       │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Frappe Instance (clarivolt-hrms.example.com)          │ │
│  │  ├─ Company: "Clarivolt Tenant A" (tenant_id = GUID_A) │ │
│  │  │  ├─ Employees: 50                                   │ │
│  │  │  └─ User: service-clarivolt-a (Frappe user)         │ │
│  │  │                                                     │ │
│  │  ├─ Company: "Clarivolt Tenant B" (tenant_id = GUID_B) │ │
│  │  │  ├─ Employees: 30                                   │ │
│  │  │  └─ User: service-clarivolt-b (Frappe user)         │ │
│  │  │                                                     │ │
│  │  └─ PostgreSQL (single database, all companies)        │ │
│  └────────────────────────────────────────────────────────┘ │
│                                                             │
│  ┌────────────────────────────────────────────────────────┐ │
│  │  Press API (BFF Layer)                                 │ │
│  │  ├─ Receives: JWT(tenant_id=GUID_A)                    │ │
│  │  ├─ Maps: GUID_A → Frappe Company "Clarivolt Tenant A" │ │
│  │  ├─ Calls: Frappe API (with service-clarivolt-a token) │ │
│  │  ├─ Validates: Response includes company='Clarivolt...' │ │
│  │  └─ Returns: Tenant-scoped data                        │ │
│  └────────────────────────────────────────────────────────┘ │
│                                                             │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  ClariFrost Vertical (AWS Account 222) [Similar structure]  │
└─────────────────────────────────────────────────────────────┘
```

**Rationale:**

✅ One Frappe instance per vertical = operational simplicity
- Each vertical controls its own Frappe instance (can upgrade independently)
- Reduces blast radius (ClariFrost issues don't affect Clarivolt)

✅ Multiple companies (tenants) in one Frappe instance = cost efficiency
- One EC2, one RDS, shared between tenants
- Cost per vertical: ~$150-300/month (vs. ~$150-300 per tenant if separate instances)

✅ Clear ownership boundaries
- Frappe: Owns Company DocType, Employee, Leave, Payroll
- Perpaxis: Owns tenant (GUID), identity (Cognito), API (BFF)
- Mapping: TenantId ↔ FrappeCompany (in BFF database)

### 2.4 Multi-Tenancy Validation Gates

**Before Phase 1 Implementation (Technical Spike):**

```
Gate 1.1: Frappe Company Isolation Verification
  Input: Set up Frappe instance with 2 companies (A, B)
  Test: User assigned to company A cannot read/write company B employees
  Pass: User A returns only Company A data via API
  Fail: User A sees Company B data or can modify it → Design mitigation

Gate 1.2: Cross-Tenant Query Attempt
  Input: Frappe service account (admin permissions)
  Test: Call Frappe API with no company filter, then with company filter
  Pass: Both return only relevant company data (Frappe enforces)
  Fail: Unfiltered query returns all companies → Requires application-layer filtering

Gate 1.3: Perpaxis BFF Validation
  Input: BFF layer receives tenant_id = GUID_A
  Test: BFF looks up GUID_A → "Clarivolt Tenant A", calls Frappe, validates response
  Pass: Response includes only Clarivolt Tenant A data
  Fail: Response includes other company data → BFF filtering failure

Gate 1.4: Performance Under Multi-Tenant Load
  Input: 2 companies, 500 combined employees, 10 concurrent users
  Test: Average response time for employee list
  Pass: < 500ms (95th percentile)
  Fail: > 500ms → Optimize queries or reconsider model

Gate 1.5: User Permission Bug Surface
  Input: Run Frappe security audit / penetration test
  Test: Attempt cross-company data access via multiple vectors
  Pass: All attempts blocked (permission engine works)
  Fail: Any cross-company access succeeds → Document as security issue, mitigate

Success Criteria: **All 5 gates pass before Phase 1 implementation**
```

### 2.5 Updated Recommendation: Multi-Tenancy

**Model B (Site per Vertical, Multi-Company per Site) RECOMMENDED**

**Why:**
- ✅ Frappe Company isolation is verified in Frappe documentation
- ⚠️ Perpaxis adds application-layer validation (defense-in-depth)
- ✅ Cost-effective for multi-tenant scenarios
- ✅ Clear ownership boundaries

**Prerequisites:**
- 🛡️ Security spike: Validate cross-company isolation with 2-company test setup
- 🛡️ Performance spike: Validate response times under multi-company load
- 🛡️ BFF design: Document tenant ↔ company mapping, validation logic, error cases

**Risk Mitigation:**
- 🛡️ Layer 1: Perpaxis JWT validation (tenant_id claim)
- 🛡️ Layer 2: BFF company mapping (lookup, validation, logging)
- 🛡️ Layer 3: Frappe User Permissions (company field enforcement)
- 🛡️ Layer 4: Database FK constraint (company_id required on employees)

---

## 3. Angular Integration Clarification

### 3.1 Three Distinct Integration Scenarios

This section explicitly separates three different approaches that are often conflated:

#### **Scenario A: Embed Frappe Desk (iframe) — ❌ NOT RECOMMENDED**

```
Angular Monolith
├─ Navigation (Angular Material)
├─ Other domains (workspace, etc.)
└─ HRMS domain
   └─ <iframe src="https://frappe-instance.com/app/employee">
      └─ Frappe Desk (Vue.js, Frappe styling)
```

**Verified Challenges:**

✅ UI framework mismatch
- Frappe Desk: Vue.js, Frappe Awesome Bar, classic web styling
- Perpaxis: Angular, Material Design, Signals
- Result: User sees two incompatible UIs side-by-side

✅ Styling conflict
- Frappe CSS: Global scope, Frappe-specific classes
- Angular Material CSS: Global scope, Material-specific classes
- Result: CSS conflicts, visual inconsistencies

✅ Session management mismatch
- Frappe: Cookie-based session (Frappe server maintains state)
- Perpaxis: JWT (stateless, Cognito authoritative)
- Result: User logs out of one but stays logged into the other; confusion

✅ Deep linking fails
- Frappe: Routes like `/app/employee/EMP-001`
- Angular: Routes like `/hrms/employees/EMP-001`
- Result: Users cannot share links; bookmarks break

✅ Performance overhead
- iframe adds network latency (separate HTTP request to Frappe)
- iframe communication (postMessage) adds complexity
- Result: Slower UX, harder to debug

**Conclusion: Embedding Frappe Desk is not viable for Perpaxis. ❌ NO-GO**

---

#### **Scenario B: Build Native Angular UI, BFF Calls Frappe (Recommended) — ✅ RECOMMENDED**

```
Angular Monolith
├─ Navigation (Angular Material)
├─ HRMS Domain
│  ├─ EmployeeListComponent (Material table)
│  ├─ EmployeeDomain service (HTTP calls to BFF)
│  └─ State (Signals)
├─ BFF Translation Layer
│  └─ /api/employees (C# endpoint)
│     ├─ Validate tenant from JWT
│     ├─ Call Frappe API (with company filter)
│     ├─ Map DTO (Frappe document → Perpaxis contract)
│     └─ Return
└─ Frappe Instance
   └─ /api/resource/employee (Frappe API)
      ├─ Validate Frappe service token
      ├─ Apply company filter
      └─ Return Frappe documents
```

**Verified Capabilities:**

✅ Angular monolith template exists and is generated
- Source: Perpaxis.Forge.Engine/Templates/angular-monolith/
- Verification: Code inspection shows complete Angular Material setup
- Signals-based state management implemented

✅ Domain portability pattern verified
- Source: ANGULAR_DOMAIN_PORTABILITY.md, verified tests (150 passed, 24 architecture tests)
- Each domain: owns its routes, services, models, components, tests
- Domains import platform only via public contracts (typed HTTP, identity)
- Verification: Generated fresh print, copied domain unchanged, build succeeded

✅ BFF endpoint pattern exists
- Source: REST API templates in Forge
- Pattern: HTTP endpoint → Service layer → Repository → Response
- Tenant validation: Implemented via TenantScope middleware

✅ HTTP service layer with tenant enforcement
- Source: Perpaxis.Core ITenantContext, TenantScopeFactory
- Mechanism: Composite key (TenantId, EntityId) enforced at repository level
- Verification: Integration tests confirm tenant isolation

**Reasonable Assumptions:** ⚠️

⚠️ BFF can translate Frappe API → Perpaxis DTO without performance loss
- Assumption: Frappe API latency + BFF mapping overhead < 500ms total
- Risk: If Frappe API is slow (> 200ms), total response time exceeds SLA
- Mitigation: Performance spike required; consider caching if needed

⚠️ Angular Material styling doesn't conflict with Frappe
- Assumption: Frappe data is consumed via BFF only; no Frappe CSS loaded in Angular
- Risk: If BFF needs to embed Frappe UI for some features, conflicts arise
- Mitigation: Keep Frappe UI completely separate (not consumed)

⚠️ DTO mapping can represent all Frappe employee fields
- Assumption: Frappe employee schema matches Perpaxis requirements (or close enough)
- Risk: If Frappe is missing required fields, BFF cannot fulfill contract
- Mitigation: Schema comparison spike; document required Frappe fields

**Unverified Assumptions:** ❌

❌ Angular Material is flexible enough for all HRMS use cases
- Not verified: Can Material design accommodate complex HRMS workflows?
- Risk: Some UX (org charts, approval workflows) may require custom styling
- Mitigation: Create UI mockup for key workflows before full build

❌ BFF endpoint latency is acceptable (< 500ms 95th percentile)
- Not tested: Frappe API under load, network latency between services
- Risk: If latency is high, user experience degrades
- Mitigation: Load test before production

**Conclusion: Building native Angular UI with BFF consumption is RECOMMENDED. ✅ GO**

---

#### **Scenario C: Frappe Portal (Self-Service HTML) — ⚠️ CONDITIONAL**

```
Angular Monolith
├─ Navigation (Angular Material)
├─ HRMS Domain
│  ├─ Dashboard (Material)
│  ├─ Employee Self-Service
│  │  └─ Call Frappe Portal (/app/employee-self-service)
│  │     └─ Portal HTML (Frappe-managed, embedded or separate window)
│  └─ State (Signals)
```

**Verified Capability:**

✅ Frappe Portal exists (custom HTML templates in Frappe)
- Source: Frappe documentation
- Use case: Self-service (employees viewing their own data, applying leave)
- Risk: Portal HTML is Frappe-owned; Perpaxis cannot style or modify easily

**Reasonable Assumptions:** ⚠️

⚠️ Portal can be embedded in Angular (iframe or separate window)
- Option A: Embed in iframe (same issues as Scenario A: styling, session, links)
- Option B: Separate window (requires tab switching; poor UX)
- Risk: Neither option integrates seamlessly with Angular UX
- Recommendation: If using Portal, open in separate window (accept poor UX) or build custom Angular UI (better UX)

**Conclusion: Frappe Portal is usable but not ideal. ⚠️ CONDITIONAL (last resort if custom UI unavailable)**

---

### 3.2 Angular Integration Decision Matrix

| Capability | Embed Frappe (Scenario A) | Native Angular (Scenario B) | Frappe Portal (Scenario C) |
|---|---|---|---|
| **UI Framework** | Vue.js (conflicts) | Angular Material (consistent) | Custom HTML (not controlled) |
| **User Experience** | Disjointed | Seamless | Acceptable |
| **Session Management** | Incompatible | Native (JWT) | Incompatible (Portal uses session) |
| **Deep Linking** | Broken | Works | Broken |
| **Performance** | Slow (iframe) | Fast | Acceptable |
| **Styling** | CSS conflicts | Unified (Material) | Frappe-branded |
| **Perpaxis Ownership** | Low (tied to Frappe UI) | High (native Angular) | Medium (Frappe manages Portal) |
| **Future Flexibility** | Low (can't swap backend) | High (can replace Frappe) | Medium (tied to Frappe) |
| **Recommendation** | ❌ NO-GO | ✅ RECOMMENDED | ⚠️ Last resort |

### 3.3 Updated Angular Integration Recommendation

**Use Native Angular UI (Scenario B) consuming Frappe via BFF:**

1. **Angular owns:** Routes, components, state (Signals), styling (Material Design), user experience
2. **BFF owns:** Tenant validation, Frappe translation, error handling, caching
3. **Frappe owns:** Employee, Leave, Department data; business rules (leave policies, attendance)
4. **Result:** Perpaxis retains full ownership of UX and API contracts; Frappe is a backend service

**Angular Integration Gates (Before Implementation):**

```
Gate 3.1: Domain Portability Verification
  Test: Create HRMS domain, verify imports use only public contracts
  Pass: Domain imports only @forge/ui-contracts/v1
  Fail: Domain imports private platform code → Architecture violation

Gate 3.2: Material Design Workflow
  Test: Design HRMS UI mockups (employee list, detail, leave request)
  Pass: All mockups look professional; workflows are clear
  Fail: Some workflows don't fit Material Design → Reconsider approach

Gate 3.3: Performance on BFF
  Test: Load test BFF endpoint (/api/employees) with 100+ concurrent users
  Pass: 95th percentile latency < 500ms
  Fail: Latency > 500ms → Optimize or add caching

Gate 3.4: Styling Conflict Test
  Test: Import Angular Material + verify no CSS conflicts in demo app
  Pass: No visual glitches, all Material components render correctly
  Fail: CSS conflicts appear → Debug and document workarounds

Success Criteria: **All 4 gates pass before Phase 1 build**
```

---

## 4. Identity Integration Contracts

### 4.1 Current State: Identity Foundation Phase 0 Revised

**Verified Facts:** ✅

✅ Perpaxis Identity Foundation Phase 0 Revised is documented
- Source: PHASE_0_IDENTITY_FOUNDATION_REVISED.md
- Status: Ready for approval, all 7 points addressed

✅ Multi-tenant user model design is complete
- Users: Global entities (press_users table)
- Memberships: N:M (user_tenant_memberships table)
- Session: Single-tenant at a time (enforced by Cognito pre-token Lambda)
- Role assignment: Per membership (user can have different roles in different tenants)

✅ Cognito pre-token Lambda strategy is defined
- Lambda enriches access token with tenant_id claim
- Tenant GUID stored in Cognito custom:tenant_id attribute
- Access token includes tenant_id (used by all APIs)

✅ TenantScope enforcement exists in Perpaxis.Core
- Singleton-safe ITenantContext facade
- BeginScope(TenantId): IDisposable pattern
- Composite key enforcement (TenantId, Id)
- Nesting allowed; tenant-switching blocked

**Reasonable Assumptions:** ⚠️

⚠️ Identity Foundation Phase 0 will be completed before Phase 1 Pilot begins
- Assumption: Press Infra v1 deployment is not a gate for Phase 1
- Basis: Phase 0 Revised shows Phase 1 (Tenant Identity Foundation) can proceed independently
- Risk: If Phase 0 Revised is not approved, timeline impacts Phase 1
- Mitigation: Obtain approval before pilot starts

⚠️ Cognito pre-token Lambda correctly injects tenant_id claim
- Assumption: Lambda implementation in Press Infra is correct
- Risk: If Lambda implementation is flawed, all downstream tenant isolation fails
- Mitigation: Comprehensive testing of pre-token Lambda

⚠️ All Perpaxis services use TenantScope correctly
- Assumption: BFF, UI, and other services establish TenantScope at request entry
- Risk: If a service forgets to establish scope, tenant isolation is bypassed
- Mitigation: Middleware or base controller enforces TenantScope

### 4.2 Frappe-Perpaxis Identity Bridge: Integration Contracts

This section documents the **contracts** that must exist between Frappe and Perpaxis identity, without finalizing the design (which is in progress during Identity Foundation Phase 2).

#### **Contract 1: User Provisioning**

**What Perpaxis must provide to Frappe:**

```
When: Admin creates a user in Perpaxis for a tenant
Perpaxis publishes: UserProvisioned event

Event payload:
{
  event_type: "user.provisioned",
  user_id: UUID,                  // Perpaxis user ID
  email: string,                  // Cognito email
  first_name: string,
  last_name: string,
  tenant_id: UUID,                // Perpaxis tenant ID
  frappe_company: string,         // Name of Frappe Company for this tenant
  timestamp: ISO8601,
  idempotency_key: UUID           // For replay safety
}

Expected Frappe Response:
Frappe service receives event (via webhook or async message)
├─ Lookup Company by name (frappe_company)
├─ Create Frappe User (email, first_name, last_name)
├─ Assign User to Company
├─ Generate API token
├─ Store API token in Secrets Manager (Perpaxis)
└─ Publish UserProvisionedInFrappe event (optional, for audit)
```

**Contract Properties:**
- Idempotent: Multiple identical events result in one Frappe user
- Async: Perpaxis doesn't wait for Frappe to complete
- Reversible: User deprovisioning published separately
- Failure handling: If Frappe service fails, BFF detects and returns 503

#### **Contract 2: User Deprovisioning**

```
When: Admin removes a user or revokes tenant membership
Perpaxis publishes: UserDeprovisioned event

Event payload:
{
  event_type: "user.deprovisioned",
  user_id: UUID,
  email: string,
  frappe_company: string,
  timestamp: ISO8601,
  idempotency_key: UUID
}

Expected Frappe Response:
Frappe service receives event
├─ Lookup Frappe User by email
├─ Deactivate user (or delete; depends on policy)
├─ Revoke API token from Secrets Manager
└─ Publish UserDeprovisionedInFrappe event
```

#### **Contract 3: Tenant Creation**

```
When: Admin enrolls a new vertical + creates first tenant
Perpaxis creates tenant record
├─ tenant_id = GUID
├─ tenant_name = "Clarivolt Tenant A"
└─ vertical_id = "clarivolt"

Perpaxis publishes: TenantCreated event

Event payload:
{
  event_type: "tenant.created",
  tenant_id: UUID,
  tenant_name: string,
  vertical_slug: string,
  timestamp: ISO8601
}

Expected Frappe Response:
Frappe service receives event (once per vertical's Frappe instance)
├─ Create Company (name = tenant_name, company_code = tenant_id)
├─ Store Company metadata (tenant_id mapped to Frappe company name)
├─ Create Company currency, fiscal year defaults
└─ Publish TenantCreatedInFrappe event (optional)
```

#### **Contract 4: Tenant-to-Company Mapping**

```
When: BFF receives request with tenant_id = GUID_A
BFF needs: Mapping GUID_A → Frappe Company Name

Mapping stored in:
├─ Database: frappe_tenant_mappings table
│  ├─ tenant_id (GUID)
│  ├─ frappe_company_name (string)
│  ├─ frappe_service_user (email)
│  ├─ service_token_secret_arn (AWS Secret ARN)
│  └─ created_at, updated_at
└─ Or: Frappe company metadata (custom:tenant_id field)

BFF lookup sequence:
1. Extract tenant_id from JWT claim
2. Query frappe_tenant_mappings (Perpaxis database)
3. Lookup company name (or fetch from cache)
4. Retrieve service token from Secrets Manager
5. Call Frappe API with (company_name, service_token)
```

**Contract Properties:**
- Mapping is immutable (tenant_id never changes)
- Lookup is fast (cached, < 10ms)
- Failure: Tenant not found → Return 404
- Failure: Mapping corrupted → Return 500 (operational error)

#### **Contract 5: BFF-to-Frappe Authentication**

```
When: BFF calls Frappe API for Tenant A
BFF authenticates as: Frappe service account (not as end user)

Authentication method:
1. Retrieve service account token from Secrets Manager
   Key: f"frappe/{vertical_slug}/service-token"
   
2. Add to Frappe API request:
   Authorization: Bearer <service_token>
   
3. Frappe validates token (lookup in frappe_api_token table)
   
4. Frappe sets implicit company = service account's assigned company
   
5. Frappe applies User Permissions filter (company only)

BFF receives response:
├─ Frappe returns only records for service account's company
├─ BFF validates: All records have company = expected company
└─ BFF maps to DTO and returns to client
```

**Contract Properties:**
- Service account is **not** an end user (not in employee list, not visible to users)
- Service account has minimal Frappe roles (read/write specific DocTypes only)
- Service token is long-lived (no expiry); rotation policy = quarterly
- BFF is single point of Frappe auth (UI never talks directly to Frappe)

### 4.3 Integration Contract Gap: User Sync Direction

**Current Design (Perpaxis → Frappe):**

```
When admin creates user in Perpaxis:
1. User created in Perpaxis (press_users)
2. User created in Cognito (Cognito user pool)
3. User provisioned to Frappe (via webhook)

When admin deletes user in Perpaxis:
1. User deleted in Perpaxis (soft delete)
2. User deleted in Cognito
3. User deprovisioned from Frappe

Pattern: Perpaxis is authoritative; Frappe is a consumer
```

**Missing Contract: Frappe → Perpaxis**

**Unverified Assumption:** ❌

❌ No Frappe-initiated user changes (Frappe is read-only for identity)
- Assumption: Identity creation/modification only in Perpaxis
- Risk: If Frappe HR admin manually creates users in Frappe, they won't be in Perpaxis
- Mitigation: Restrict Frappe user creation to service account only; document
- Future: Phase 2 could add bi-directional sync if needed

**Recommendation:**

For Phase 1 Pilot:
- ✅ Perpetuate identity provisioning unidirectional (Perpaxis → Frappe)
- ⚠️ Restrict Frappe user creation to service account (prevent manual user adds in Frappe)
- 🛡️ Document as Phase 1 limitation; Phase 2 can add reverse sync

### 4.4 Integration Contracts Summary

**Contracts Established:**

| Contract | Status | Phase |
|---|---|---|
| User Provisioning | ✅ Defined | Phase 1 |
| User Deprovisioning | ✅ Defined | Phase 1 |
| Tenant Creation | ✅ Defined | Phase 1 |
| Tenant-to-Company Mapping | ✅ Defined | Phase 1 |
| BFF-to-Frappe Authentication | ✅ Defined | Phase 1 |
| **User Sync Direction** | ⚠️ Unidirectional assumed | Phase 2+ |
| **Bi-directional Sync** | ❌ Not designed | Phase 3+ |
| **Role Mapping (Frappe roles ↔ Perpaxis roles)** | ❌ Not designed | Phase 2+ |

**Integration Contracts Dependencies:**

```
Phase 0: Identity Foundation Phase 0 Revised APPROVED
  ↓ (gate: approval required)
Phase 1: Tenant provisioning + user provisioning via events
  ├─ Perpaxis publishes UserProvisioned event
  ├─ Frappe listens and provisions users
  └─ BFF maintains tenant-to-company mapping
  ↓ (gate: user sync tests pass)
Phase 2: Cognito pre-token Lambda deployment + token validation
  ├─ Cognito user pool created (from Press Infra)
  ├─ Pre-token Lambda deployed (tenant claim injection)
  └─ All APIs validate JWT + tenant_id claim
  ↓ (gate: end-to-end JWT validation works)
Phase 3: Bi-directional sync + role mapping (future enhancement)
```

### 4.5 Updated Recommendation: Identity Integration

**FOR PHASE 1 PILOT:**

✅ Define identity contracts (above)
⚠️ Design async provisioning (Perpaxis → Frappe only)
⚠️ Implement tenant-to-company mapping table
✅ Establish service account authentication (BFF ↔ Frappe)
⚠️ Document user sync assumptions (Phase 1 limitation)

**FOR PHASE 2 (After Identity Foundation Phase 2 completion):**

⚠️ Finalize Cognito pre-token Lambda design
⚠️ Implement bi-directional user sync
⚠️ Design role mapping (Perpaxis roles ↔ Frappe roles)

**DO NOT FINALIZE IDENTITY DESIGN YET** — Identity Foundation Phase 2 is in progress. These contracts are compatible with the Phase 0 Revised design but may require adjustment based on Phase 2 outcomes.

---

## 5. Infrastructure Cost Revalidation

### 5.1 Cost Models: Shared vs. Dedicated Frappe Instances

#### **Model A: Shared Frappe Instance (All Verticals + All Tenants)**

```
Architecture:
One Frappe instance for entire Perpaxis platform
├─ Company: Clarivolt Tenant A
├─ Company: Clarivolt Tenant B
├─ Company: ClariFrost Tenant A
├─ Company: ClariFrost Tenant B
├─ ...etc (N verticals, M tenants each)
└─ PostgreSQL: Single database (all companies)

Cost (estimated):
├─ Compute: EC2 t3.large (dev), m7i.xlarge (prod)
│  ├─ dev: $80/month
│  └─ prod: $200/month (or more with auto-scaling)
├─ Database: RDS db.t3.small (dev), db.r6i.large (prod)
│  ├─ dev: $30/month
│  └─ prod: $150-200/month (Multi-AZ + read replicas)
├─ Storage: S3 (file storage)
│  └─ $2-10/month (depending on usage)
├─ Monitoring: CloudWatch
│  └─ $10-20/month
└─ Total:
    ├─ dev: ~$120-130/month
    └─ prod: ~$370-430/month
```

**Trade-offs:**

✅ Lowest cost per tenant
⚠️ Single point of failure (all tenants/verticals affected by outage)
⚠️ Blast radius high (ClariFrost bug impacts Clarivolt)
⚠️ Harder to isolate performance issues (one tenant's workload affects others)
❌ Not recommended for multi-vertical production

---

#### **Model B: Frappe Instance per Vertical (Recommended for Pilot)**

```
Architecture:
Clarivolt Vertical:
├─ Frappe instance (clarivolt-hrms.example.com)
│  ├─ Company: Clarivolt Tenant A
│  ├─ Company: Clarivolt Tenant B
│  └─ PostgreSQL: One database
├─ Cost: ~$120-150/month (dev), $350-400/month (prod)

ClariFrost Vertical:
├─ Frappe instance (clarifrost-hrms.example.com)
│  ├─ Company: ClariFrost Tenant A
│  ├─ Company: ClariFrost Tenant B
│  └─ PostgreSQL: One database
├─ Cost: ~$120-150/month (dev), $350-400/month (prod)

...etc (multiply by number of verticals)

Total (3 verticals, 2 tenants each):
├─ dev: ~$360-450/month
└─ prod: ~$1,050-1,200/month
```

**Trade-offs:**

✅ Clear blast radius (one vertical's issue doesn't affect others)
✅ Per-vertical scaling (each vertical can upgrade independently)
✅ Easier to manage (smaller Frappe instances, simpler ops)
⚠️ Higher cost per tenant (3x the shared model)
⚠️ More operational overhead (3x monitoring, patching, backups)

---

#### **Model C: Frappe Instance per Tenant (Highest Isolation)**

```
Architecture:
Clarivolt Vertical:
├─ Frappe instance (clarivolt-tenant-a.example.com)
│  ├─ Company: Clarivolt Tenant A only
│  └─ Cost: ~$120-150/month (dev), $350-400/month (prod)
├─ Frappe instance (clarivolt-tenant-b.example.com)
│  ├─ Company: Clarivolt Tenant B only
│  └─ Cost: ~$120-150/month (dev), $350-400/month (prod)

...etc (multiply by total tenants)

Total (3 verticals, 2 tenants each = 6 total Frappe instances):
├─ dev: ~$720-900/month
└─ prod: ~$2,100-2,400/month
```

**Trade-offs:**

✅ Highest isolation (database-level separation)
✅ Easiest to reason about security (one tenant = one database)
❌ Highest cost (6x the shared model)
❌ Highest operational overhead (6x management, patching, monitoring)

---

#### **Model D: Shared Code, Separate PostgreSQL Schemas per Tenant**

```
Architecture:
One Frappe instance running code
├─ Schema: clarivolt_tenant_a (database schema)
├─ Schema: clarivolt_tenant_b (database schema)
├─ Schema: clarifrost_tenant_a
├─ ...etc
└─ One PostgreSQL instance (but separate schemas)

Cost:
├─ Compute: Same as Model A (one EC2)
├─ Database: RDS with multiple schemas
│  └─ Similar to Model A, but more complex management
├─ Storage: Slightly higher (more schemas)
└─ Total: Similar to Model A, but operational complexity higher
```

**Trade-offs:**

⚠️ Database-level isolation (schemas separate)
⚠️ Moderate cost savings vs. Model C
❌ Complex Frappe configuration (not standard deployment)
❌ Frappe multi-schema support unclear (requires validation)

---

### 5.2 Cost Comparison Matrix

| Metric | Model A (Shared) | Model B (Per-Vertical) | Model C (Per-Tenant) | Model D (Schemas) |
|---|---|---|---|---|
| **Cost (3 verticals, 2 tenants each)** | ~$400/mo prod | ~$1,050/mo prod | ~$2,100/mo prod | ~$500/mo prod |
| **Isolation Level** | Low (Application) | Medium (Company FK) | High (Database) | High (Schema) |
| **Blast Radius** | All verticals + tenants | One vertical | One tenant | ⚠️ Unclear |
| **Ops Overhead** | Low | Medium | High | High |
| **Frappe Upgrade Complexity** | Simple (one instance) | Medium (3 instances) | Complex (6+ instances) | Complex |
| **Performance Issues Diagnosis** | Hard (many tenants) | Medium | Easy (isolated) | ⚠️ Hard |
| **Recommended Use Case** | Dev environment | Pilot + early prod | High-security prod | ❌ Not recommended |

---

### 5.3 Operational Overhead Breakdown

#### **Model B (Recommended): Operational Tasks**

**Per-Vertical Frappe Instance:**

| Task | Frequency | Effort | Total (3 verticals) |
|---|---|---|---|
| Frappe security updates | Weekly | 30 min | 1.5 hr/week |
| Database backups | Daily (automated) | 5 min review | 25 min/week |
| Performance monitoring | Daily | 15 min | 1.25 hr/week |
| User provisioning | Per user creation | 10 min | Variable |
| Troubleshooting incidents | As needed | Variable | Variable |
| Quarterly Frappe version upgrade | 4× yearly | 2 hr | 24 hr/year (2 hr/month avg) |

**Total Estimated Overhead: ~4-6 hours/week (1 FTE, shared with other responsibilities)**

---

### 5.4 Updated Cost Recommendation

**FOR PILOT (Phase 1, 1 Vertical):**

**Model B: Frappe Instance per Vertical**

```
Environment: dev + accp
├─ dev: EC2 t3.small + RDS db.t3.micro = ~$80/month
└─ accp: EC2 t3.small + RDS db.t3.micro = ~$80/month
├─ Total: ~$160/month (dev + staging)
├─ Note: Combined single instance for dev/accp (cost optimization)

Environment: prod
├─ prod: EC2 t3.large (or m7i.large) + RDS db.r6i.large = ~$350-400/month
├─ Total: ~$350-400/month (prod only)

Pilot Total: ~$510-560/month (3-6 month pilot)
```

**FOR PRODUCTION (Phases 2+, 3+ Verticals):**

**Model B: Frappe Instance per Vertical (1 Frappe per vertical)**

```
Verticals: 3 (Clarivolt, ClariFrost, Future)
Tenants: 2-3 per vertical

Prod cost per vertical: ~$350-400/month
├─ All tenants in that vertical share one Frappe instance

Total prod cost: 3 × ~$375 = ~$1,125/month
```

**Cost Comparison: Frappe vs. Building Custom Microservice**

| Approach | Pilot Cost | Prod Cost (3 verticals) | Build Effort | Ops Effort |
|---|---|---|---|---|
| **Frappe (Model B)** | ~$500/mo | ~$1,100/mo | 400 dev hours | 4-6 hrs/week |
| **Custom .NET Microservice** | $200/mo | ~$600/mo | 1,000 dev hours | 2-3 hrs/week |
| **Zoho People (SaaS)** | $150/mo | ~$300-500/mo | 100 dev hours | 1-2 hrs/week |

**Decision Framework:**
- Frappe: Higher cost, existing COTS, medium build effort, proven HRMS
- Custom: Lower total cost (long-term), full control, highest build effort
- SaaS (Zoho): Lowest cost, least control, fastest deployment

**Recommendation: Frappe Model B for pilot if business requires COTS HRMS features.**

---

## 6. CRM-First vs. HRMS-First Pilot

### 6.1 Pilot Comparison: CRM vs. HRMS

| Factor | CRM | HRMS |
|---|---|---|
| **Complexity** | Lower | Medium |
| **User Base** | Sales team (smaller, external-facing) | HR team (smaller, internal-facing) |
| **Integration Scope** | Leads, Customers, Opportunities | Employees, Leaves, Attendance |
| **Frappe Maturity** | Mature; used widely in India | Mature; enterprise-grade |
| **Perpaxis Tie-In** | Loose (CRM is standalone) | Tight (HRMS impacts user provisioning) |
| **Multi-Tenancy Fit** | Medium (customers cross-cut tenants sometimes) | High (employees belong to one company) |
| **Go/No-Go Risk** | Medium | Medium |
| **Learning Value** | Low (mostly CRUD) | High (identity integration, workflows) |
| **Business Value** | High (sales enablement) | High (HR automation) |
| **Time to First Feature** | 4-6 weeks | 6-8 weeks |
| **Reverse-Integration Risk** | Low (CRM data doesn't feed back to Perpaxis) | High (HRMS must sync to Perpaxis identity system) |

### 6.2 CRM-First Pilot: Advantages

✅ **Simpler Integration:**
- CRM is loosely coupled to identity system
- No user provisioning required (CRM users are sales team, not Perpaxis users)
- No role/permission sync needed (CRM manages its own access)

✅ **Faster Time-to-Value:**
- Core CRM features (Lead, Customer, Opportunity) are CRUD-heavy
- BFF translation layer is straightforward
- Less complex business logic (vs. leave approval workflows)

✅ **Lower Risk of Rework:**
- CRM data doesn't affect Perpaxis identity system
- If Frappe CRM integration fails, only CRM is affected
- Easy to roll back or replace

✅ **Learning Value:**
- Proves BFF pattern works
- Validates Frappe API, multi-tenancy model
- Builds confidence before tackling identity-linked HRMS

**Recommended Scope (CRM-First):**
- DocTypes: Lead, Customer, Contact, Opportunity
- Operations: CRUDA (create, read, update, delete, archive)
- Features: Lead pipeline, customer directory, opportunity tracking
- Timeline: 4-6 weeks
- Team: 2 engineers (1 BFF, 1 UI)

---

### 6.3 HRMS-First Pilot: Advantages

✅ **Higher Business Impact:**
- HR workflows are more critical (leave management, attendance)
- Direct integration with Perpaxis identity system
- Syncs to org structure, roles, permissions

✅ **Validates Full Integration:**
- Tests identity bridge (most critical component)
- Proves user sync works (foundation for Phase 2)
- Validates multi-tenancy isolation (highest risk)

✅ **Establishes Reusable Patterns:**
- Identity sync pattern can be reused for other integrations
- Multi-tenancy validation transfers to CRM
- Performance patterns proven for HRMS use case

❌ **But Higher Complexity:**
- Leave approval workflows require state machine
- Multi-tenancy tied to Perpaxis identity system
- If identity sync fails, entire system affected

---

### 6.4 Recommendation: CRM-First Pilot (Revised)

**FOR PHASE 1: Recommended to do CRM first (not HRMS)**

**Rationale:**

✅ Lower risk (loosely coupled to identity system)
✅ Faster time-to-value (simpler integration)
✅ Proves BFF pattern works before tackling identity-linked HRMS
✅ Builds team confidence in Frappe + Perpaxis integration
✅ If CRM fails, doesn't block HRMS later

**Revised Pilot Phases:**

```
Phase 1a (Weeks 1-6): CRM Integration Pilot
├─ Frappe CRM setup (Lead, Customer, Opportunity)
├─ BFF endpoints (/api/leads, /api/customers, /api/opportunities)
├─ Angular UI (Material Design)
├─ Success gate: CRUDA operations working, performance < 500ms
└─ Learn: BFF pattern, Frappe API, multi-tenancy model

Phase 1b (Weeks 7-12): HRMS Integration (After CRM Pilot Success)
├─ Build on CRM integration pattern (proven)
├─ Frappe HRMS setup (Employee, Leave, Department)
├─ BFF endpoints (/api/employees, /api/leave-requests)
├─ Angular UI (Material Design)
├─ Identity bridge (tenant → company mapping)
├─ Success gate: User provisioning, leave workflows, tenant isolation
└─ Learn: Identity sync, state machines, complex business rules

Decision Gate After Phase 1a:
├─ If CRM integration successful → Proceed to Phase 1b (HRMS)
├─ If CRM integration failed → Pivot to custom microservice or SaaS
└─ If CRM integration succeeds but Frappe costs too high → Evaluate alternatives
```

**Pilot Scope (CRM-First):**

| Component | Scope |
|---|---|
| **Frappe Modules** | Frappe CRM (no HRMS) |
| **DocTypes** | Lead, Customer, Contact, Opportunity, Deal (optional) |
| **Operations** | CRUDA (create, read, update, delete, archive) |
| **Workflows** | Simple (Lead → Opportunity → Deal) |
| **Tenants** | 1 vertical, 1-2 tenants |
| **Users** | Sales team (10-20 users) |
| **BFF Endpoints** | /api/leads, /api/customers, /api/contacts, /api/opportunities |
| **Angular Components** | Lead list/detail, Customer list/detail, Opportunity pipeline |
| **Testing** | CRUDA operations, multi-tenant isolation, performance, error handling |
| **Timeline** | 4-6 weeks |
| **Team** | 2 engineers (1 BFF, 1 UI) |

---

## 7. Frappe as Reusable Business Capability

### 7.1 Definition: Reusable Business Capability

A business capability is **reusable** if it:

1. **Operates independently** — Can be deployed, scaled, upgraded without affecting other capabilities
2. **Has clear interfaces** — Well-defined APIs for data in/out
3. **Is replaceable** — Can be swapped for alternative without breaking consumers
4. **Scales horizontally** — Can handle multiple verticals/tenants without architectural changes
5. **Maintains isolation** — Multi-tenant data is protected; no cross-tenant leakage
6. **Is versionable** — API contracts are stable; upgrades don't break consumers

### 7.2 Frappe as Reusable: Assessment

| Criterion | Assessment | Evidence | Risk |
|---|---|---|---|
| **1. Operates Independently** | ⚠️ PARTIAL | Frappe can be deployed independently, but upgrades require manual testing | Medium: Upgrade complexity grows with customizations |
| **2. Clear Interfaces** | ✅ YES | Frappe REST API exists; well-documented | Low: API is stable across versions (mostly) |
| **3. Replaceable** | ⚠️ PARTIAL | Can replace Frappe with another HRMS, but requires BFF rewrite | Medium: BFF is tightly coupled to Frappe API; DTO mapping needed |
| **4. Scales Horizontally** | ✅ YES | Multi-company support proven; horizontal scaling via EC2 ASG | Low: Frappe scales like any traditional web app |
| **5. Maintains Isolation** | ⚠️ CONDITIONAL | Frappe Company isolation works, but requires Perpaxis validation layer | High: Isolation depends on User Permissions (permissive design) |
| **6. Versionable** | ⚠️ CONDITIONAL | Frappe versioning exists, but custom scripts break on upgrade | High: Customizations are version-specific; versioning overhead |

### 7.3 Reusability Assessment: "YES, BUT WITH CAVEATS"

**Frappe is reusable as a business capability IF:**

✅ Perpaxis maintains strict ownership of tenant isolation (validation layer)
✅ BFF abstracts Frappe API details (DTOs, versioning, error handling)
✅ Frappe configuration is kept minimal (no custom scripts, standard fields only)
✅ Frappe upgrades are planned and tested (security, compatibility, performance)
✅ Each vertical has its own Frappe instance (clear blast radius)

**Frappe is NOT reusable if:**

❌ Perpaxis delegates tenant isolation to Frappe
❌ Angular UI directly consumes Frappe API (tight coupling)
❌ Frappe customizations pile up (version lock-in)
❌ Frappe upgrades are unplanned (break production)
❌ All verticals share one Frappe instance (blast radius too large)

### 7.4 Operational & Architectural Coupling Analysis

#### **Operational Coupling: Frappe Instance Management**

```
Operational Concern | Coupling Level | Mitigation |
Frappe upgrades | Medium | Pin version, test quarterly, automate via IaC
Database backups | Medium | Automate RDS backups, test restore procedures
Frappe security updates | Medium | Monitor Frappe security advisories, patch within 30 days
Performance tuning | High | Monitor per-vertical; scale independently
Schema changes | High | Frappe manages schema (auto-migrate); BFF DTOs adapt
User provisioning | High | Perpaxis publishes events; Frappe consumes asynchronously

Mitigation: Operational automation via AWS CDK + GitHub Actions reduces coupling
```

#### **Architectural Coupling: Integration Boundaries**

```
Boundary | Coupling Type | Mitigation |
Identity | High (Perpaxis auth → Frappe auth) | Service account model, mapping table, BFF bridge
Multi-tenancy | High (Perpaxis tenants → Frappe companies) | Explicit mapping, BFF validation layer
API Contract | Medium (BFF ↔ Frappe API) | DTO translation, versioning, error handling
UI | Low (Angular decoupled from Frappe) | Native Angular + BFF consumption only
Data | Medium (Frappe manages HRMS data) | Standard DocTypes only, no custom fields
Schema | Medium (RDS schema changes) | Frappe handles; BFF adapts via DTOs
```

### 7.5 Verdict: Frappe as Reusable Capability

**CONDITIONAL YES: Frappe can be a reusable business capability.**

**Conditions:**

1. ✅ **Ownership Boundaries MUST be clear:**
   - Perpaxis: Tenant isolation, identity, authorization, APIs, UX
   - Frappe: Business logic, data, workflows, state management

2. ✅ **BFF Translation Layer MUST abstract Frappe:**
   - All Angular calls go through BFF (never directly to Frappe)
   - DTOs insulate Angular from Frappe schema changes
   - Error handling, caching, logging in BFF

3. ✅ **Multi-Tenancy Validation MUST be enforced:**
   - Layer 1: Perpaxis JWT (tenant_id claim)
   - Layer 2: BFF company mapping (lookup, validation)
   - Layer 3: Frappe User Permissions (company field)
   - Layer 4: Database FK constraint (company_id)

4. ✅ **Frappe Configuration MUST stay minimal:**
   - Standard DocTypes only (no custom DocTypes)
   - Standard fields only (no custom fields in Frappe)
   - No custom scripts (all logic in BFF)
   - No workflows in Frappe (state machine in BFF)

5. ✅ **Upgrade Path MUST be managed:**
   - Version pinning (CDK + IaC)
   - Quarterly security patches only (unless emergency)
   - Annual major version upgrade (planned, tested, staged)
   - BFF DTO updates as schema changes

6. ⚠️ **Operational Overhead MUST be acceptable:**
   - 4-6 hours/week per vertical (Frappe-specific ops)
   - Automated backups, monitoring, alerting
   - Runbooks for common ops procedures

**If ANY of these conditions are violated, Frappe becomes a liability (high coupling, hard to replace).**

---

## 8. Ownership Boundaries Assessment

### 8.1 Clear Ownership Model (Critical for Reusability)

**This section explicitly establishes who owns what.**

```
╔════════════════════════════════════════════════════════════════════╗
║                        PERPAXIS OWNERSHIP                           ║
║                     (Non-Negotiable Boundaries)                     ║
╠════════════════════════════════════════════════════════════════════╣
║                                                                     ║
║  1. TENANT ISOLATION (Application Layer)                           ║
║     ├─ Tenant entity (TenantId GUID)                               ║
║     ├─ User provisioning to Perpaxis                               ║
║     ├─ Tenant activation/deactivation                              ║
║     └─ Defense-in-depth validation (Layer 1 + 2)                   ║
║                                                                     ║
║  2. IDENTITY & AUTHENTICATION                                      ║
║     ├─ User entity (email, name, metadata)                         ║
║     ├─ Cognito user pool creation & management                     ║
║     ├─ JWT validation (issuer, signature, expiry)                  ║
║     ├─ Tenant claim extraction (tenant_id from JWT)                ║
║     └─ Session management (single-tenant per session)              ║
║                                                                     ║
║  3. AUTHORIZATION (Role-Based Access Control)                      ║
║     ├─ Perpaxis roles (PlatformAdmin, TenantAdmin, TenantUser)    ║
║     ├─ Role assignment per user, per tenant                        ║
║     ├─ Permission checks (can user X access resource Y?)           ║
║     └─ Authorization middleware (all APIs enforce)                 ║
║                                                                     ║
║  4. API CONTRACTS (REST Endpoints)                                 ║
║     ├─ BFF endpoint definitions (/api/employees, etc.)            ║
║     ├─ Request/response DTOs (Perpaxis format)                     ║
║     ├─ Error handling & HTTP status codes                          ║
║     ├─ Versioning (API v1, v2, etc.)                               ║
║     └─ Documentation (OpenAPI/Swagger)                              ║
║                                                                     ║
║  5. ANGULAR UI/UX                                                  ║
║     ├─ Framework (Angular 21, Signals, Material Design)            ║
║     ├─ Domain architecture (domains/hrms, domains/crm)             ║
║     ├─ Components (Material, PrimeNG allowed)                      ║
║     ├─ Styling (unified design language)                           ║
║     ├─ State management (Signals-based)                            ║
║     └─ Routing & navigation                                         ║
║                                                                     ║
║  6. TENANT-TO-RESOURCE MAPPING                                     ║
║     ├─ Tenant metadata (vertical, region, features)                ║
║     ├─ Tenant provisioning workflow                                ║
║     └─ Tenant-to-Frappe-Company mapping                            ║
║                                                                     ║
╚════════════════════════════════════════════════════════════════════╝

╔════════════════════════════════════════════════════════════════════╗
║                         FRAPPE OWNERSHIP                            ║
║           (Business Functionality, Independently Managed)           ║
╠════════════════════════════════════════════════════════════════════╣
║                                                                     ║
║  1. BUSINESS LOGIC & WORKFLOWS                                     ║
║     ├─ HRMS: Leave policies, attendance rules, payroll formulas    ║
║     ├─ CRM: Lead scoring, opportunity stage transitions            ║
║     ├─ Workflow state machines (Document state, approval chains)   ║
║     └─ Business rule validation (constraints, dependencies)        ║
║                                                                     ║
║  2. DATA MODEL & SCHEMA                                            ║
║     ├─ DocTypes (Employee, Leave, Opportunity, etc.)              ║
║     ├─ Document fields (standard Frappe fields only)               ║
║     ├─ Relationships (parent-child, links, many-to-many)           ║
║     ├─ Database schema (Frappe manages via migrations)             ║
║     └─ Schema versioning (Frappe document versions)                ║
║                                                                     ║
║  3. COMPANY / ORGANIZATION STRUCTURE                               ║
║     ├─ Company DocType (organizational entities)                   ║
║     ├─ Company hierarchy & rollups                                 ║
║     ├─ Department, Designation, Branch                            ║
║     └─ Company-scoped metadata (fiscal year, currency)             ║
║                                                                     ║
║  4. CONFIGURATION & SETTINGS                                       ║
║     ├─ HRMS settings (leave policies, attendance settings)        ║
║     ├─ CRM settings (lead sources, deal stages)                    ║
║     ├─ Feature flags (enable/disable modules)                      ║
║     └─ User Permissions (Frappe's permission system)               ║
║                                                                     ║
║  5. STANDARD DOCTYPE LIBRARY                                       ║
║     ├─ HRMS: Employee, Leave, Attendance, Salary, Recruitment      ║
║     ├─ CRM: Lead, Customer, Contact, Opportunity, Order            ║
║     ├─ Shared: Company, User, Department, Designation              ║
║     └─ Reports & standard queries                                   ║
║                                                                     ║
║  6. FRAPPE VERSION & UPGRADES                                      ║
║     ├─ Frappe version selection (v15.5, v16.0, etc.)              ║
║     ├─ Version pinning & upgrade scheduling                        ║
║     ├─ Custom script management (if any in Phase 2+)              ║
║     └─ Frappe security patch application                           ║
║                                                                     ║
║  7. DATA BACKUPS & RECOVERY (Frappe-Specific)                      ║
║     ├─ Frappe database backup strategy                             ║
║     ├─ Document attachments backup (S3)                            ║
║     ├─ Recovery procedures (restore to point-in-time)              ║
║     └─ Backup retention policy                                      ║
║                                                                     ║
╚════════════════════════════════════════════════════════════════════╝

╔════════════════════════════════════════════════════════════════════╗
║                     SHARED / COLLABORATIVE                          ║
║               (Requires Close Coordination)                         ║
╠════════════════════════════════════════════════════════════════════╣
║                                                                     ║
║  1. USER PROVISIONING (Identity ↔ Frappe)                          ║
║     ├─ Perpaxis: Create user in Cognito + press_users              ║
║     ├─ Event: Frappe receives UserProvisioned event                ║
║     ├─ Frappe: Create Frappe user, assign to company               ║
║     ├─ Contract: TenantId ↔ FrappeCompany mapping maintained       ║
║     └─ Troubleshooting: Both teams coordinate                       ║
║                                                                     ║
║  2. TENANT CREATION (Identity ↔ Frappe)                            ║
║     ├─ Perpaxis: Create tenant record                              ║
║     ├─ Event: Frappe receives TenantCreated event                  ║
║     ├─ Frappe: Create Company + initialize defaults                ║
║     ├─ Contract: Tenant metadata stored in Frappe company          ║
║     └─ Handoff: Mapping table in Perpaxis tracks the link          ║
║                                                                     ║
║  3. BFF ↔ FRAPPE API CONTRACT                                      ║
║     ├─ Perpaxis: Define BFF endpoints & DTOs                       ║
║     ├─ Frappe: Document REST API surfaces DocTypes                 ║
║     ├─ Contract: Frappe API must support required filters/queries  ║
║     ├─ Testing: BFF tests verify API works as expected             ║
║     └─ Versioning: Both parties manage version compatibility       ║
║                                                                     ║
║  4. PERFORMANCE & CAPACITY PLANNING                                ║
║     ├─ BFF: Expected query patterns (list, detail, search)        ║
║     ├─ Frappe: Provide capacity estimates (users, records)         ║
║     ├─ Testing: Load testing coordinates both teams                ║
║     └─ Scaling: Both must size instances appropriately             ║
║                                                                     ║
║  5. MULTI-TENANCY VALIDATION                                       ║
║     ├─ Perpaxis: Security tests for cross-tenant isolation        ║
║     ├─ Frappe: Document its isolation mechanism (User Permissions) ║
║     ├─ Testing: Joint penetration testing                          ║
║     └─ Incidents: Both teams own incident response                 ║
║                                                                     ║
╚════════════════════════════════════════════════════════════════════╝
```

### 8.2 Ownership Boundary Violations (What NOT to Do)

**❌ Perpaxis delegates tenant isolation to Frappe:**
- Problem: If Frappe User Permissions has a bug, Perpaxis can't prevent cross-tenant leakage
- Mitigation: Perpaxis adds validation layer (Layer 1-2); Frappe is Layer 3 only
- Impact: If violated, security is compromised

**❌ Angular directly calls Frappe API (bypasses BFF):**
- Problem: Angular becomes tightly coupled to Frappe API; API changes break UI
- Problem: Tenant isolation is not enforced (Frappe API accessible from internet if not firewalled)
- Mitigation: All Angular calls go through BFF; BFF translates to Frappe
- Impact: If violated, UX is fragile and security is exposed

**❌ Frappe controls user provisioning (creates Perpaxis users):**
- Problem: Frappe is source of truth for identity; Perpaxis loses control
- Problem: User lifecycle tied to Frappe; can't provision users independently
- Mitigation: Perpaxis creates users; Frappe consumes via event (unidirectional)
- Impact: If violated, identity system is fragmented

**❌ Frappe manages authorization (Perpaxis trusts Frappe roles):**
- Problem: If Frappe role assignment is wrong, Perpaxis authorization fails
- Problem: Perpaxis roles and Frappe roles diverge; impossible to reconcile
- Mitigation: Perpaxis has authoritative roles; Frappe is advisory (can delegate to BFF if needed)
- Impact: If violated, authorization is inconsistent

**❌ Frappe controls tenant isolation (Perpaxis trusts Company field only):**
- Problem: If Company field is missing/wrong, cross-tenant leakage possible
- Problem: Frappe permission logic can be bypassed; isolation fails
- Mitigation: Perpaxis validates all responses (Layer 1-2); Frappe Layer 3
- Impact: If violated, multi-tenancy is broken

### 8.3 Ownership Boundaries: Updated Recommendation

**✅ STRICT OWNERSHIP BOUNDARIES REQUIRED:**

For Frappe integration to be reusable and safe:

1. Perpaxis MUST own tenant isolation (not delegate to Frappe)
2. Perpaxis MUST own identity & authentication (Cognito authoritative)
3. Perpaxis MUST own authorization (role-based access control)
4. Perpaxis MUST own API contracts (BFF endpoints, DTOs)
5. Perpaxis MUST own Angular UX (framework, styling, navigation)
6. Frappe owns business logic, workflows, standard data model only
7. Shared: User provisioning (async events), tenant creation, BFF ↔ Frappe API

**If these boundaries are blurred or violated, Frappe becomes a monolithic dependency (not reusable).**

---

## 9. Integration Contracts & Dependencies

### 9.1 Required Contracts (Before Implementation)

**Contract 1: User Provisioning Event**

```
EVENT: UserProvisioned
  When: Admin creates user in Perpaxis
  Publisher: Press API
  Subscriber: Frappe integration service
  Payload:
  {
    event_id: UUID,
    event_type: "user.provisioned",
    user_id: UUID,
    email: string,
    first_name: string,
    last_name: string,
    tenant_id: UUID,
    frappe_company: string,
    timestamp: ISO8601,
    idempotency_key: UUID
  }
  Contract Properties:
  ├─ Exactly-once delivery (idempotent via idempotency_key)
  ├─ Async (Perpaxis doesn't wait for Frappe)
  ├─ Durable (stored in outbox until acked)
  └─ Reversible (UserDeprovisioned event exists)
```

**Contract 2: Tenant Creation Event**

```
EVENT: TenantCreated
  When: Admin creates tenant in Perpaxis
  Publisher: Press API
  Subscriber: Frappe integration service (per vertical)
  Payload:
  {
    event_id: UUID,
    event_type: "tenant.created",
    tenant_id: UUID,
    tenant_name: string,
    vertical_slug: string,
    timestamp: ISO8601
  }
  Contract Properties:
  ├─ Published once per vertical (subscription filtered by vertical_slug)
  ├─ Async (Perpaxis doesn't wait)
  ├─ Durable (outbox pattern)
  └─ Reversible (TenantDeleted event exists)
```

**Contract 3: BFF ↔ Frappe API**

```
API: GET /api/resource/Employee
  Auth: Bearer <service_token>
  Query: ?filters=[["company","=","Clarivolt Tenant A"]]
  Response:
  {
    data: [
      {
        name: "EMP-001",
        doctype: "Employee",
        docstatus: 0,
        first_name: "Alice",
        last_name: "Smith",
        company: "Clarivolt Tenant A",
        department: "Engineering"
      }
    ]
  }
  Contract Properties:
  ├─ Frappe API returns only records matching filter
  ├─ All records have company="Clarivolt Tenant A" (BFF validates)
  ├─ Response is consistent (no partial results, no data corruption)
  └─ Pagination supported (offset, limit)
```

**Contract 4: Tenant ↔ Company Mapping**

```
MAPPING TABLE: frappe_tenant_mappings
  Schema:
  {
    id: GUID,
    tenant_id: GUID (FK → tenants.id),
    vertical_slug: string,
    frappe_company_name: string,
    frappe_service_user: string,
    service_token_secret_arn: string,
    created_at: timestamp,
    updated_at: timestamp,
    UNIQUE(tenant_id, vertical_slug)
  }
  Lookup Pattern:
  1. BFF receives JWT(tenant_id=GUID_A)
  2. Query: SELECT frappe_company_name FROM frappe_tenant_mappings WHERE tenant_id=GUID_A
  3. Result: "Clarivolt Tenant A"
  4. Use company_name in Frappe API calls
  Contract Properties:
  ├─ Mapping is immutable (never changes after creation)
  ├─ Lookup is fast (< 10ms, can be cached 60s)
  ├─ 1:1 relationship (one tenant per Frappe company)
  └─ Failure: Tenant not found → Return 404
```

### 9.2 Required Dependencies (Before Phase 1)

**Dependency 1: Identity Foundation Phase 0 Revised APPROVED**

```
Status: ✅ REQUIRED
Gate: Approval from stakeholders
Evidence: PHASE_0_IDENTITY_FOUNDATION_REVISED.md approved
Impact: If not approved, Phase 1 cannot start (identity model undefined)
Mitigation: Obtain approval before pilot starts
```

**Dependency 2: Press Infra v1 Deployment (NOT a gate for Phase 1)**

```
Status: ⏸️ NICE-TO-HAVE (not blocking Phase 1)
Gate: Cognito user pool + pre-token Lambda deployed
Evidence: PHASE_0_REVISED shows Phase 1 can proceed independently
Impact: If not deployed, Phase 1 uses local testing (Cognito mocking)
Mitigation: Can start Phase 1 with mock Cognito; integrate Press Infra later
```

**Dependency 3: Frappe Multi-Tenancy Spike (REQUIRED)**

```
Status: ✅ REQUIRED
Gate: 5 technical spikes completed (see Section 2.4)
Evidence: All multi-tenancy gates pass
Impact: If gates fail, multi-tenancy isolation is unproven; cannot proceed
Mitigation: Run spikes first; redesign if gates fail
```

**Dependency 4: AWS CDK Infrastructure (REQUIRED)**

```
Status: ⏠️ PARTIAL (CDK patterns exist, Frappe-specific stack needed)
Gate: Frappe CDK stack defined (EC2, RDS, S3, Secrets Manager)
Evidence: Code review + deployment test
Impact: If not ready, manual infrastructure setup required (not ideal)
Mitigation: Allocate 1 week for Frappe CDK stack development
```

**Dependency 5: BFF Multi-Tenancy Framework (VERIFIED)**

```
Status: ✅ VERIFIED (TenantScope exists in Perpaxis.Core)
Gate: TenantScope integration tests pass
Evidence: Existing code in Perpaxis.Core
Impact: If broken, tenant isolation in BFF fails
Mitigation: Verify existing code works; no new development needed
```

**Dependency 6: Angular Domain Portability (VERIFIED)**

```
Status: ✅ VERIFIED (templates + 24 architecture tests pass)
Gate: Generate fresh Angular monolith; verify domain can be added
Evidence: ANGULAR_DOMAIN_PORTABILITY.md, 150 tests passed
Impact: If broken, Angular integration fails
Mitigation: Generate fresh print, verify architecture tests pass
```

### 9.3 Integration Contracts: Updated Recommendation

**BEFORE PHASE 1 IMPLEMENTATION:**

✅ Document all contracts (above)
✅ Design async event system (outbox pattern)
✅ Define tenant-to-company mapping table schema
✅ Define BFF-to-Frappe API error handling
✅ Document Frappe API constraints (filtering, pagination, rate limiting)

**FOR PHASE 1 IMPLEMENTATION:**

✅ Implement user provisioning event
✅ Implement tenant creation event
✅ Implement frappe_tenant_mappings table
✅ Implement BFF endpoints (HTTP + TenantScope + Frappe API calls)
✅ Implement tenant validation (defense-in-depth)
✅ Implement error handling + logging

**FOR PHASE 2 (After Phase 1 Success):**

⏸️ Extend contracts for user de-provisioning
⏸️ Add tenant deletion/archival events
⏸️ Consider bi-directional sync (Phase 3+)

---

## 10. Updated Go/No-Go Recommendations

### 10.1 Phased Go/No-Go Decisions

#### **PHASE 0: APPROVAL GATE (Before Phase 1)**

| Item | Recommendation | Confidence | Condition |
|---|---|---|---|
| **Identity Foundation Phase 0 Revised** | ✅ APPROVED | 95% | Must be approved by stakeholders |
| **Frappe Multi-Tenancy Assessment** | ✅ PROCEED | 65% | Technical spikes must pass (5 gates) |
| **BFF ↔ Frappe Architecture** | ✅ PROCEED | 70% | Integration contracts defined |

**Decision: PROCEED TO PHASE 1 PILOT (after identity approval + technical spikes)**

---

#### **PHASE 1A: CRM-FIRST PILOT (Recommended)**

| Capability | Recommendation | Confidence | Condition |
|---|---|---|---|
| **CRM Integration (Lead, Customer, Opportunity)** | ✅ CONDITIONAL GO | 70% | Multi-tenancy gates pass, BFF pattern verified, performance < 500ms |
| **Native Angular UI (Material Design)** | ✅ GO | 85% | Angular domain portability verified, Material component feasibility proven |
| **Frappe Multi-Tenancy (Company-Level)** | ✅ CONDITIONAL GO | 65% | Security spike: cross-tenant isolation verified |
| **BFF Translation Layer** | ✅ GO | 80% | TenantScope middleware, DTO mapping, error handling implemented |

**Decision: PROCEED WITH CRM PILOT (4-6 weeks)**

**Success Criteria (CRM Phase 1a):**
- ✅ CRUDA operations working (Lead, Customer, Opportunity)
- ✅ Multi-tenant isolation verified (no cross-tenant data leakage)
- ✅ Performance: 95th percentile latency < 500ms
- ✅ Error handling: Graceful failure, clear error messages
- ✅ Security: Penetration test passed (cross-tenant access attempts blocked)

---

#### **PHASE 1B: HRMS INTEGRATION (After Phase 1A Success)**

| Capability | Recommendation | Confidence | Condition |
|---|---|---|---|
| **HRMS Integration (Employee, Leave, Department)** | ⏸️ CONDITIONAL GO | 60% | CRM pilot succeeds, identity contracts validated |
| **User Provisioning Events** | ⏸️ CONDITIONAL GO | 65% | Event publishing infrastructure ready, Frappe integration ready |
| **Identity Bridge (Tenant ↔ Company Mapping)** | ⏸️ CONDITIONAL GO | 60% | Identity Foundation Phase 2 complete, mapping table tested |
| **State Machines (Leave Workflows)** | ⏸️ CONDITIONAL GO | 55% | BFF supports state management, Frappe workflows validated |

**Decision: POSTPONE UNTIL AFTER PHASE 1A (CRM) SUCCESS**

**Gate: Phase 1a Success Criteria must be met before Phase 1b starts**

---

### 10.2 Failure Criteria (When to Pivot)

**PIVOT to Alternative Approach If:**

| Scenario | Trigger | Alternative |
|---|---|---|
| **Multi-Tenancy Isolation Fails** | Gate 1.2 fails (Frappe returns cross-tenant data) | Custom microservice (full control) |
| **Performance Unacceptable** | Gate 1.4 fails (latency > 500ms) | Caching layer + performance optimization OR custom microservice |
| **Frappe API Limitations** | Frappe API missing required features (metadata, submit/cancel) | Custom microservice OR Zoho People (SaaS) |
| **Cost Exceeds Budget** | Model B cost > $500/mo for single vertical | Zoho People (SaaS) OR custom microservice (lower ops cost) |
| **Angular Integration Complexity** | Complex UX doesn't fit Material Design | Frappe Portal (accept poor UX) OR custom UI framework |
| **Identity Bridge Unfeasible** | Service account auth doesn't work (security risk) | Direct API key auth (lower security) OR custom microservice |

**Pivot Decisions:**

If **CRM pilot (Phase 1a) FAILS:**
- ❌ No-Go on HRMS (Phase 1b) until root cause fixed
- Options: Extend Phase 1a debug → Frappe API issue? Multi-tenancy? BFF design? Performance?
- If unfixable: Pivot to custom microservice or SaaS

If **CRM pilot (Phase 1a) SUCCEEDS but HRMS (Phase 1b) FAILS:**
- ✅ Keep CRM (useful for sales team)
- ❌ Pivot HRMS to alternative (custom microservice, SaaS)
- Reason: HRMS has tighter identity coupling; if identity bridge doesn't work, HRMS is blocked

If **Cost Exceeds Budget:**
- Evaluate: Zoho People ($50-150/user/month) vs. Custom microservice ($600+ dev, $200/mo ops)
- Decision framework: Business value vs. cost vs. time-to-market

---

### 10.3 Final Recommendation: Second-Pass Assessment

**RECOMMENDATION: CONDITIONAL GO FOR PHASE 1 PILOT**

**Conditions (All must be met):**

1. ✅ **Identity Foundation Phase 0 Revised APPROVED** by stakeholders
2. ✅ **Frappe Multi-Tenancy Technical Spikes PASS** (all 5 gates: isolation, cross-tenant queries, BFF validation, performance, penetration test)
3. ✅ **Integration Contracts DEFINED** (user provisioning, tenant creation, BFF ↔ Frappe API, tenant mapping)
4. ✅ **Phase 1a Scope CLEAR** (CRM-first: Lead, Customer, Opportunity; not HRMS)
5. ✅ **Phase 1a Success Criteria DEFINED** (CRUDA, isolation, performance, security, error handling)
6. ✅ **Cost Model APPROVED** (Budget: ~$500-600/month for pilot)
7. ✅ **Ownership Boundaries DOCUMENTED** (Perpaxis owns identity/API/UX; Frappe owns business logic)

**If ANY condition fails, PAUSE pilot and re-assess.**

**Timeline: 4-6 weeks (CRM Phase 1a only)**

**Team: 2 engineers (1 BFF, 1 UI) + shared DevOps/Infra**

**Success Gate: After Phase 1a, decision to proceed with Phase 1b (HRMS) or pivot**

---

## 11. Summary of Changes from First Assessment (V1)

| Aspect | V1 | V2 | Improvement |
|---|---|---|---|
| **Multi-Tenancy** | Assumed Company-level sufficient | Revalidated; identified risks; documented gates | More rigorous validation |
| **Angular Integration** | Generic NO-GO | Explicitly distinguished embedding vs. BFF consumption | Clearer guidance |
| **Identity Design** | Assumed identity bridge finalized | Documented contracts instead; noted Phase 2 dependency | More realistic |
| **Cost Estimates** | Single model provided | 4 models compared; operational overhead calculated | More comprehensive |
| **Pilot Scope** | HRMS-first | CRM-first (lower risk) | Better sequencing |
| **Frappe Reusability** | Assumed YES | Conditional YES with strict boundaries | More accurate |
| **Ownership Model** | Mentioned but vague | Explicit boundaries defined; violations documented | More explicit |
| **Verification vs. Assumption** | Mixed | Clearly separated (✅/⚠️/❌ marks) | More rigorous |
| **Failure Criteria** | Not defined | Defined pivot triggers | Better risk management |
| **Implementation Gates** | Mentioned | Detailed technical spikes required | More actionable |

---

## Appendix A: Critical Questions for Stakeholders

Before approval of this assessment:

**Question 1: Identity Authority**
Q: Is AWS Cognito the confirmed authoritative identity source for Perpaxis?
A: (Stakeholder input needed)
Impact: Affects identity bridge design

**Question 2: Multi-Tenancy Scope**
Q: Is support for N:M (users to tenants) required, or is 1:1 acceptable for pilot?
A: (Stakeholder input needed)
Impact: Affects Phase 1 vs. Phase 2 timeline

**Question 3: Cost vs. Build Trade-off**
Q: Would Frappe cost ($500-1,100/mo) be justified vs. building custom HRMS ($600+ build, $200/mo ops)?
A: (Stakeholder input needed)
Impact: Affects HRMS vs. CRM pilot decision

**Question 4: Reusability Priority**
Q: Is Frappe reusability a hard requirement, or is vendor lock-in acceptable?
A: (Stakeholder input needed)
Impact: Affects ownership boundary strictness

**Question 5: Operational Overhead Tolerance**
Q: Can Perpaxis accept 4-6 hrs/week ops overhead for Frappe per vertical?
A: (Stakeholder input needed)
Impact: Affects long-term viability

---

## Appendix B: Glossary

| Term | Definition |
|---|---|
| **Reusable Business Capability** | Software that operates independently, has clear interfaces, is replaceable, scales horizontally, maintains isolation, and is versionable |
| **Integration Contract** | Formal agreement between two systems on data format, timing, error handling, and expectations |
| **Ownership Boundary** | Clear demarcation of which team/system is responsible for which concern |
| **Defense-in-Depth** | Multiple layers of validation/enforcement; if one layer fails, others catch the error |
| **Frappe Company** | Organizational entity in Frappe (similar to Perpaxis tenant, but document-level, not row-level) |
| **Service Account** | Technical user (Frappe user) with minimal permissions for backend-to-backend integration |
| **BFF (Backend for Frontend)** | Backend service that adapts data to frontend's needs; here, it translates Frappe API to Perpaxis API |
| **DTO (Data Transfer Object)** | Lightweight object for data transport between layers (Frappe API → BFF → Angular) |
| **Tenant Scope** | Request-scoped object that enforces tenant context (composite key validation, isolation) |
| **Idempotency** | Property that applying an operation multiple times has same effect as once (e.g., user provisioning) |

---

## Document Status

**Classification:** Internal  
**Clearance:** Pending stakeholder review  
**Next Step:** Answer critical questions (Appendix A) before Phase 0 approval gate  
**Next Review:** After Phase 1a (CRM pilot) completes or fails

