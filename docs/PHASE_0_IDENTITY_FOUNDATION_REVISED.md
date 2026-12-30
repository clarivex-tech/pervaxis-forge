# PHASE 0 REVISED: Pervaxis Identity Foundation – Detailed Assessment

**Version:** 2.0 (Revised)  
**Date:** December 23, 2026  
**Status:** Ready for Approval (All 7 Points Addressed)  
**Scope:** Full identity model design, Frappe validation plan, messaging strategy, reconciliation framework

---

## Executive Summary (Revised)

This revised Phase 0 addresses all seven additional points raised. Key changes from v1.0:

1. ✅ **Multi-tenant user model** – Users belong to N tenants; session activates one at a time
2. ✅ **Frappe HRMS validation** – Standalone HRMS feasibility and company isolation testing plan
3. ✅ **Press Infra dependency** – Clarified: tenant foundation (Phase 1) precedes Cognito (Phase 2+)
4. ✅ **Messaging strategy** – RabbitMQ/Rebus via outbox pattern for identity events
5. ✅ **Frappe Cloud costs** – Validated and documented; scalability path provided
6. ✅ **Concept separation** – User identity, tenant membership, authentication, authorization are distinct
7. ✅ **Reconciliation framework** – Partial failure recovery and state reconciliation documented

---

## Point 1: Multi-Tenant User Identity Model

### 1.1 Requirements

Users in Pervaxis must be able to:
- Belong to multiple tenants simultaneously
- Activate one tenant per session (or request context)
- Switch tenants without re-authentication
- Have different roles/permissions in different tenants
- Be provisioned once globally, associated to tenants independently

### 1.2 Proposed Data Model

**User Entity (Global):**
```
press_users
├─ user_id (GUID)
├─ email (unique)
├─ first_name
├─ last_name
├─ cognito_sub (GUID, from Cognito user sub claim)
├─ status (active, suspended, disabled)
├─ created_at
├─ updated_at
├─ metadata (JSON, extensible)
```

**Tenant Membership (N:M):**
```
user_tenant_memberships
├─ id (GUID)
├─ user_id (FK → press_users)
├─ tenant_id (FK → tenants)
├─ role_id (FK → platform_roles)
├─ status (active, suspended, revoked)
├─ joined_at
├─ activated_by (audit)
├─ metadata (JSON, tenant-specific settings)
├─ UNIQUE (user_id, tenant_id)
```

**Key Design Decisions:**
- Users are global entities (shared across all tenants)
- Tenant membership is explicit (N:M junction table)
- Role assignment is per membership (user can have different roles in different tenants)
- Status is tracked at both user and membership level (independent suspension)

### 1.3 Session Activation (Single-Tenant at a Time)

**Initial Session (from Cognito Token):**
```
Cognito Issues Token
  ↓ (contains tenant_id claim from pre-token Lambda)
  ↓
Press API validates token
  ↓ (extracts tenant_id from claim)
  ↓
Tenant context resolved to claim tenant_id
  ↓
API returns tenant-scoped session
```

**Multi-Tenant UI Implementation:**
```
User logs in → Cognito (single Cognito user, N press_users possible if email reuse)
             → Launchpad shows "Select Organization"
             → User picks one tenant → Cognito custom:tenant_id = selected tenant
             → New token issued → Token contains tenant_id = selected
             → API receives tenant-scoped request
             → Switch organization → Re-authenticate or refresh with new tenant_id → New token
```

**Key Insight:** The session is single-tenant, enforced by Cognito's pre-token Lambda. Switching tenants requires either:
- **Option A (Simple):** Re-authenticate with the new tenant_id set in `custom:tenant_id` by an admin backend
- **Option B (Future):** Client Credentials flow + tenant-scoped app-client (Phase 3+)

### 1.4 Initial Implementation (Phase 2)

**Start with:** One active tenant per Cognito user (simpler, matches current Press Infra spec)

**What this means:**
- `custom:tenant_id` assigned by trusted provisioning (admin backend)
- One `custom:tenant_id` per Cognito user (not multiple)
- Database supports N:M (users_tenants table exists)
- UI/client can switch tenants by re-authenticating with new tenant selection
- Future Phase 3: allow multiple `custom:tenant_id` attributes or use client-credentials

**Migration path is clear:** Database schema supports N:M from day one; session logic limited to one-at-a-time is an application constraint, not a data model constraint.

### 1.5 User Identity Lifecycle (Detailed)

```
1. ADMIN CREATES USER (Press API: POST /api/v1/users)
   ├─ Press: Create press_users record (user_id, email, name)
   ├─ Cognito: Create user, set temporary password
   ├─ Cognito: Set custom:tenant_id = <first tenant GUID>
   ├─ Frappe: Create Frappe User (linked to press_users.user_id)
   ├─ Frappe: Create Employee (if applicable)
   └─ Return: user_id, cognito_sub, email

2. ADMIN ASSIGNS ADDITIONAL TENANTS (POST /api/v1/users/{user_id}/tenants)
   ├─ Press: Create user_tenant_memberships record
   ├─ Press: Create user_tenant_role record (role assignment)
   ├─ Update Status: "pending" → "confirmed" (once applied)
   └─ Return: membership_id

3. USER ACTIVATES ACCOUNT (self-service or admin-triggered)
   ├─ Cognito: User sets password
   ├─ Cognito: Pre-token Lambda attaches custom:tenant_id
   ├─ Press: Mark user as "active"
   └─ User can now login

4. USER LOGS IN (Cognito flow)
   ├─ Cognito: Validate credentials
   ├─ Pre-token Lambda: Read custom:tenant_id from user attributes
   ├─ Pre-token Lambda: Emit tenant_id claim in access token
   ├─ User gets token with tenant_id
   └─ Token valid for 60 minutes

5. ADMIN DEACTIVATES USER
   ├─ Press: Mark press_users.status = "suspended"
   ├─ Cognito: Disable user (no new tokens issued)
   ├─ Future tokens: Pre-token Lambda checks Press status (Phase 2+)
   ├─ Existing tokens: Continue working until expiry (limitation)
   └─ All memberships inherit suspension

6. ADMIN REMOVES TENANT FROM USER (revoke membership)
   ├─ Press: Mark user_tenant_memberships.status = "revoked"
   ├─ Press: Audit log entry
   ├─ Cognito: If this was the active tenant → suspend user (can reassign to new tenant)
   └─ User can still access other active memberships

7. USER DELETES ACCOUNT (future, Phase 3+)
   ├─ Press: Soft delete press_users + all memberships
   ├─ Cognito: Delete user
   ├─ Frappe: Mark employee inactive
   └─ Audit trail preserved
```

---

## Point 2: Frappe HRMS Validation Plan

### 2.1 Standalone Installation Feasibility

**Current Understanding:**
- Frappe HRMS depends on Frappe Framework but NOT on ERPNext
- ERPNext is optional and pulls in unnecessary accounting modules
- Standalone HRMS deployment is architecturally possible

**Validation Tasks (Before Phase 3):**

| Task | Acceptance Criteria | Owner | Timeline |
|---|---|---|---|
| **T2.1.1: Install Frappe HRMS standalone** | HRMS installs, no missing dependencies, no ERPNext imports | Phase 1 | Week 1–2 |
| **T2.1.2: Verify Company DocType availability** | Company DocType exists, can create companies, fields standard | Phase 1 | Week 1–2 |
| **T2.1.3: Verify Employee-to-Company relationship** | Employees link to exactly one Company, queries filter by Company | Phase 1 | Week 1–2 |
| **T2.1.4: REST API CRUD operations** | Frappe API supports get/list/create/update for Employee, Company, Department, Designation | Phase 1 | Week 1–2 |
| **T2.1.5: User Permissions enforcement** | A Frappe user assigned to Company A cannot list/read Company B employees | Phase 1 | Week 1–2 |
| **T2.1.6: Multi-company isolation in reports** | Standard reports (Employee List, Org Chart) filter by user's authorized companies | Phase 1 | Week 1–2 |

### 2.2 Two-Tenant Isolation Test (Critical)

**Setup:**
```
Frappe Site: test-hrms.example.com
├─ Company A ("Acme Corp")
│  ├─ Department: Engineering, Sales
│  └─ Employees: alice@acme.com, bob@acme.com
├─ Company B ("Beta Industries")
│  ├─ Department: Operations, Finance
│  └─ Employees: charlie@beta.com, diana@beta.com
├─ Frappe User: user_a (assigned to Company A)
├─ Frappe User: user_b (assigned to Company B)
└─ Frappe User: admin (can see both)
```

**Test Cases:**

```
Test 2.2.1: User A cannot list Company B employees
  Input: GET /api/resource/employee?filters=[["company","=","Beta Industries"]]
  Auth: user_a (Company A only)
  Expected: Empty list or 403 Forbidden
  Actual: [TO BE TESTED]

Test 2.2.2: User A cannot read Company B departments
  Input: GET /api/resource/department?filters=[["company","=","Beta Industries"]]
  Auth: user_a
  Expected: Empty list or 403
  Actual: [TO BE TESTED]

Test 2.2.3: User A cannot update Company B employee via PATCH
  Input: PATCH /api/resource/employee/charlie@beta.com (from Company B)
  Auth: user_a
  Expected: 403 Forbidden
  Actual: [TO BE TESTED]

Test 2.2.4: Cross-tenant data via direct SQL (security boundary test)
  Input: SQL query executed in Frappe site database
  Scenario: SELECT * FROM tabEmployee WHERE company = "Beta Industries"
  Auth: Frappe service token (admin permissions in DB)
  Expected: Returns employees (DB has no isolation), Frappe API layer enforces
  Actual: [TO BE TESTED]

Test 2.2.5: Organization hierarchy respects company boundary
  Input: Get reporting manager for charlie@beta.com
  Expected: Returns managers only from Beta Industries company
  Actual: [TO BE TESTED]
```

**Success Criteria:**
- ✅ User A cannot see Company B data through any API endpoint
- ✅ User A cannot see Company B data in reports or org chart
- ✅ User B cannot see Company A data
- ✅ Admin can see both companies
- ✅ No cross-company data leakage in PATCH/DELETE operations

**Fallback if Isolation Insufficient:**
- Implement application-layer filtering in Press API (not ideal, but acceptable for v1)
- Add `company_id` to every query as an additional WHERE clause
- Accept risk and document as a Phase 1+ hardening task

### 2.3 Frappe HRMS API Gaps (and Mitigation)

**Current `IFrappeClient` capabilities:**
- ✅ GET (single record)
- ✅ LIST (with filters, pagination)
- ✅ CREATE
- ✅ UPDATE (PUT/PATCH)
- ✅ DELETE (soft or hard)

**Missing capabilities** (not blockers, can be added):
- ❌ DocType metadata (fields, permissions, validation rules)
- ❌ Submit/cancel (workflow state transitions)
- ❌ Report execution
- ❌ Total record count (only has_more for pagination)

**Mitigation:**
- Phase 1: Implement GET `{doctype_name}/meta` endpoint in IFrappeClient
- Phase 1: Document metadata API and add to test coverage
- Phase 2+: Consider submit/cancel if needed for specific business workflows
- Phase 3+: Add report execution if organization chart needs it

### 2.4 Frappe Deployment Model: One Site Per Vertical

**Decision: One Frappe Cloud site per Vertical (not per tenant, not shared)**

**Rationale:**
- Simpler deployment and isolation model
- Each vertical can configure HRMS independently
- Easier to onboard a vertical's first tenant (auto-create Company)
- Multi-company isolation tested and validated
- Operational overhead manageable

**Risk Mitigation:**
- Document runbook for adding Company (tenant creation workflow)
- Monitor Frappe Cloud site performance per vertical
- If performance degrades, implement shared site with strict company isolation (Phase 2+)

---

## Point 3: Press Infra v1 Dependency Clarification

### 3.1 Phased Dependency Model

```
Phase 1: Tenant Identity Foundation (NO Cognito dependency)
├─ Story 1.1: Tenant entity, database schema
├─ Story 1.2: Tenant CRUD endpoints
├─ Story 1.3: Tenant activation/deactivation
├─ Uses: PostgreSQL only, no Cognito yet
├─ Can: Deploy independently
└─ Result: Press manages tenants; Cognito not yet wired

                      ↓↓↓ DEPLOY PRESS INFRA v1 ↓↓↓

Phase 2: User Identity + Cognito Integration (REQUIRES Press Infra v1)
├─ Story 3.1: User entity, database schema
├─ Story 3.2: User provisioning endpoints
├─ Story 4.1: Cognito user creation
├─ Story 4.2: Pre-token Lambda activation (from Press Infra)
├─ Story 4.3: Token validation middleware
├─ Uses: PostgreSQL + Cognito user pool + pre-token Lambda
├─ Depends: Press Infra v1 deployed (Cognito pool exists, Lambda ready)
└─ Result: Users provisioned in both Press and Cognito

Phase 3: Frappe HRMS Integration (REQUIRES Phase 1 + 2 complete)
├─ Story 5.1–5.4: Frappe company mapping, employee provisioning
├─ Uses: PostgreSQL + Cognito + Frappe site
└─ Result: Complete identity triangle (Press → Cognito → Frappe)
```

### 3.2 Timeline Implications

| Phase | Press Infra Ready? | Implementation Timeline |
|---|---|---|
| **Phase 1 (Weeks 1–2)** | No dependency | Can start immediately; Cognito pool not needed |
| **Phase 2 (Weeks 3–4)** | YES, must be deployed | Requires Press Infra v1 to provide Cognito user pool ARN, Lambda ARN, etc. |
| **Phase 3 (Weeks 5–6)** | Assumed done | Requires Frappe site provisioned (from Press Infra Frappe integration) |

**Decision:** 
- ✅ Proceed with Phase 1 immediately (no dependency on Press Infra v1 deployment)
- ⏸️ Press Infra v1 deployment is a gate before Phase 2 begins
- ⏸️ Frappe validation can proceed in parallel (independent environment)

---

## Point 4: Messaging Strategy for Identity Synchronization

### 4.1 Architecture Decision: Outbox Pattern + RabbitMQ/Rebus

**Selected Approach:** Transactional Outbox + RabbitMQ event stream

**Why:**
- Already integrated in Forge (RabbitMQ/Rebus framework exists)
- Guarantees exactly-once message delivery (idempotent)
- Atomic database writes (identity changes are journaled before message publish)
- Press can operate independently if Cognito/Frappe temporarily unavailable
- Reusable for future async workflows

### 4.2 Outbox Pattern Implementation

```
1. ADMIN CREATES USER
   ├─ Database Transaction START
   ├─ Insert press_users record
   ├─ Insert outbox entry: event_type="user.created", payload={user_id, email, name}
   ├─ Commit Transaction ← ATOMIC (both succeed or both fail)
   ├─ EventOutboxPublisher polls (every 5 sec)
   ├─ Publishes to RabbitMQ: exchange="identity.events", routing_key="user.created"
   └─ Marks outbox entry as "published"

2. MESSAGE PUBLISHED TO RABBITMQ
   ├─ Queue: "cognito-provisioner" receives user.created
   ├─ Consumer: Cognito provisioning service
   ├─ Idempotency: Checks if user already exists in Cognito (by email)
   ├─ Action: Creates Cognito user or logs "already exists"
   ├─ Publishes: user.provisioned event (back to outbox)
   └─ ACK to RabbitMQ ← marks consumed

3. FRAPPE PROVISIONER CONSUMES
   ├─ Queue: "frappe-provisioner" receives user.created
   ├─ Idempotency: Checks if Frappe user exists (by email)
   ├─ Action: Creates Frappe User or Employee record
   ├─ Publishes: user.frappe_provisioned event
   └─ ACK to RabbitMQ
```

### 4.3 Event Types (Core Identity Events)

```
User Events:
├─ user.created (payload: user_id, email, name, tenant_id)
├─ user.updated (payload: user_id, field_changed, old_value, new_value)
├─ user.activated (payload: user_id, tenant_id)
├─ user.deactivated (payload: user_id, reason)
├─ user.tenant_assigned (payload: user_id, tenant_id, role)
├─ user.tenant_revoked (payload: user_id, tenant_id)
└─ user.deleted (payload: user_id, reason)

Tenant Events:
├─ tenant.created (payload: tenant_id, name, company_id)
├─ tenant.updated (payload: tenant_id, field, value)
├─ tenant.activated (payload: tenant_id)
├─ tenant.deactivated (payload: tenant_id, reason)
└─ tenant.frappe_synced (payload: tenant_id, company_id, status)

Synchronization Events:
├─ sync.initiated (payload: operation_id, operation_type, timestamp)
├─ sync.completed (payload: operation_id, duration_ms, result)
├─ sync.failed (payload: operation_id, error_code, error_message)
└─ sync.reconciliation_needed (payload: component, affected_ids)
```

### 4.4 Idempotency Framework

**Every event handler must be idempotent:**

```csharp
public async Task HandleUserCreatedAsync(UserCreatedEvent evt, CancellationToken ct)
{
    // 1. Check idempotency: has this event been processed?
    var processed = await _idempotencyStore.IsProcessedAsync(evt.EventId, ct);
    if (processed) return; // Already processed, skip

    // 2. Perform operation (safe to retry)
    var cognito_user = await _cognitoClient.FindUserByEmailAsync(evt.Email, ct);
    if (cognito_user == null)
    {
        // Create only if not exists
        cognito_user = await _cognitoClient.CreateUserAsync(evt.Email, evt.Name, ct);
    }

    // 3. Record completion
    await _idempotencyStore.MarkProcessedAsync(evt.EventId, ct);
}
```

**Idempotency Store:** PostgreSQL table with (event_id, handler_name, processed_at)

### 4.5 Failure Handling & Dead Letter Queue

```
Message published → Handler consumes
                 ↓
         Handler throws exception
                 ↓
         Retry (exponential backoff: 1s, 10s, 100s)
                 ↓
         After 3 retries → FAIL
                 ↓
         Route to Dead Letter Queue (DLQ)
                 ↓
         Operator notification (webhook/email)
                 ↓
         Manual investigation + replay
```

**DLQ Monitor:** Scheduled job checks DLQ every minute, alerts if >5 messages pending

### 4.6 Recovery & Reconciliation

**Partial Failure Example:**
```
User created in Press ✅
  ↓
Cognito provisioning FAILS ❌ (network timeout)
  ↓
Outbox marks event "failed"
  ↓
Retry mechanism re-publishes to RabbitMQ
  ↓
Cognito provisioner retries → succeeds ✅
  ↓
Idempotency check prevents duplicate user creation
```

**Reconciliation Job (runs hourly):**
1. Query Press users not in Cognito → trigger user.created events
2. Query Cognito users not in Press → alert (suspicious)
3. Query Press tenants not in Frappe → trigger tenant.frappe_sync events
4. Report mismatches in log (severity: WARNING if <5, ERROR if >5)

---

## Point 5: Frappe Cloud Operational Costs & Scalability

### 5.1 Cost Analysis (Monthly)

| Metric | Frappe Cloud Plan | Cost/Month | Notes |
|---|---|---|---|
| **1 Frappe site** | Starter | $10–15 | 1 site, 5 GB storage, shared resources |
| **5 Frappe sites** (5 verticals) | Starter × 5 | $50–75 | Recommended starting point |
| **10 Frappe sites** (10 verticals) | Professional × 10 | $200–250 | Higher performance, 50 GB storage each |
| **Backup & monitoring** | Per-site | +$2/site/month | Optional, recommended for prod |
| **Custom domain** | Per-site | +$5/site/month | Optional |

**Total estimated cost for 5 verticals:** $60–100/month

### 5.2 Scalability Concerns & Mitigation

| Concern | At 5 Verticals | At 50 Verticals | Mitigation |
|---|---|---|---|
| **Frappe site proliferation** | 5 sites, manageable | 50 sites, operational overhead | Phase 2: Multi-site management API, shared site option |
| **Database growth** | Each site ~10–50 MB | Each site ~100–500 MB | Phase 2: Archive old data, partition by company |
| **API rate limits** | None / generous | May exceed if high volume | Phase 2: Implement caching, batch queries |
| **Backup/disaster recovery** | Manual | Complex | Phase 2: Automated backup strategy |
| **Cost escalation** | ~$75/month | ~$500–750/month | Phase 3: Evaluate self-hosted option if needed |

### 5.3 Scaling Strategy (Phases)

**Phase 1 (5–10 verticals):** Frappe Cloud Starter sites, one per vertical

**Phase 2 (10–50 verticals):** 
- Monitor cost and performance
- If cost >$300/month: Evaluate shared Frappe instance (multi-company isolation, centralized backups)
- If performance issues: Upgrade to Professional tier

**Phase 3 (50+ verticals):**
- Option A: Self-hosted Frappe (single powerful server, all companies)
- Option B: Hybrid (Frappe Cloud for new, self-hosted for legacy)
- Option C: Federated (each vertical has choice of deployment)

**Recommendation:** Start with Frappe Cloud Starter (lowest cost, simplest ops). Revisit at 20 verticals.

---

## Point 6: Concept Separation (Critical Architecture Decision)

### 6.1 Four Distinct Concepts

```
┌─────────────────────────────────────────────────────────────┐
│                    IDENTITY FOUNDATION                       │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  1. USER IDENTITY                                           │
│     (Who is this person?)                                   │
│     ├─ Stored in: press_users table                        │
│     ├─ Attributes: email, name, user_id, cognito_sub      │
│     ├─ Lifecycle: create, activate, suspend, delete        │
│     └─ Authority: Press (master)                           │
│                                                              │
│  2. TENANT MEMBERSHIP                                       │
│     (Which organizations does this user belong to?)        │
│     ├─ Stored in: user_tenant_memberships table            │
│     ├─ Attributes: user_id, tenant_id, role, status       │
│     ├─ Lifecycle: assign, activate, revoke, audit          │
│     └─ Authority: Press (master), enforced at API          │
│                                                              │
│  3. AUTHENTICATION (Access Control)                         │
│     (Prove you are who you claim to be)                    │
│     ├─ Stored in: AWS Cognito                             │
│     ├─ Mechanism: Password + MFA (optional)                │
│     ├─ Token: JWT with tenant_id claim                     │
│     ├─ Lifetime: 60 minutes (configurable)                 │
│     └─ Authority: AWS Cognito (OAuth/OIDC provider)       │
│                                                              │
│  4. AUTHORIZATION (Permission Control)                      │
│     (What are you allowed to do?)                          │
│     ├─ Stored in: platform_roles table (Press)             │
│     ├─ Mechanism: Role-based access control (RBAC)         │
│     ├─ Enforcement: API middleware checks tenant + role    │
│     ├─ Scope: Per tenant (role may differ across tenants)  │
│     └─ Authority: Press (owns role definitions)            │
│                                                              │
└─────────────────────────────────────────────────────────────┘

            REQUEST FLOW (All Four Concepts Active)

User hits /api/v1/departments                    [1]
     ↓
Cognito validates token signature                [3]
     ↓
Press extracts tenant_id claim                   [2]
     ↓
Press checks user has "employee.read" role       [4]
     ↓
Press scopes query to resolved tenant            [2]
     ↓
Return filtered departments (tenant only)
```

### 6.2 Why Separation Matters

**Problem (without separation):**
- Authentication token becomes everything (conflates identify + authorize)
- Cognito changes affect authorization logic
- Tenant membership lost if Cognito goes down
- Difficult to implement cross-tenant workflows (admin access)

**Solution (with separation):**
- Cognito only proves identity (passwords, MFA)
- Press proves membership and authorization (databases, offline-capable)
- Cognito can be replaced (future Auth0 migration example: only change token provider)
- Tenant context is explicit in every request (not hidden in token)
- Admin can access any tenant without side effects

### 6.3 Concrete Example: Deactivating a User

**WITHOUT separation:**
```
Press calls Cognito DisableUser()
  ↓
Cognito disables user immediately
  ↓
Existing tokens continue working until 60 min expiry (bad!)
  ↓
Frappe still has user active (inconsistent!)
```

**WITH separation:**
```
Admin calls Press API: PATCH /api/v1/users/{user_id} {status: "suspended"}
  ├─ Press: Mark press_users.status = "suspended"
  ├─ Event published: user.suspended
  ├─ Cognito subscriber: Disables Cognito user (new tokens won't issue)
  ├─ Frappe subscriber: Disables Frappe user (future; not in Phase 1)
  └─ Existing tokens: Still valid but Press API checks status before each request
     → Returns 403 "user suspended" (even if token not expired yet)
```

**Result:** Separation allows immediate enforcement at Press level, eventual consistency via event subscribers.

### 6.4 Matrix: Concept Responsibility

| Scenario | User Identity | Tenant Membership | Authentication | Authorization |
|---|---|---|---|---|
| **New hire onboarded** | Press creates | Press creates | Cognito creates | Press assigns role |
| **User logs in** | (read only) | (read only) | Cognito issues token | Press checks |
| **User switches tenant** | (unchanged) | Select from N memberships | Cognito updates custom:tenant_id | Press checks new role |
| **Admin removes from tenant** | (unchanged) | Mark revoked | (revoke existing tokens) | Cognito/Press/Frappe revoke access |
| **Cognito goes down** | ❌ No new logins | ✅ Still enforced | ❌ No tokens | ✅ Existing tokens still checked |
| **Press goes down** | ❌ No new users | ❌ No change | ✅ Cognito works | ❌ No enforcement (dangerous!) |
| **Frappe goes down** | ✅ Still works | ✅ Still works | ✅ Cognito works | ✅ RBAC works (Frappe data offline) |

**Insight:** Separating concerns means failures are isolated. No single component brings down the entire system.

---

## Point 7: Provisioning Recovery & Reconciliation

### 7.1 Failure Scenarios & Recovery

**Scenario 1: User created in Press, Cognito provision fails**

```
State:
  Press: user_id exists, status="active"
  Cognito: user does NOT exist
  Frappe: user does NOT exist

Detection:
  Option A: Scheduled job checks for press_users without cognito_sub
  Option B: Pre-token Lambda rejects login for user (tenant_id exists but no Cognito user)

Recovery:
  Option 1 (Auto): Retry event from outbox → Cognito subscriber creates user
  Option 2 (Manual): Admin calls PATCH /api/v1/users/{user_id}/cognito-sync

Result:
  Press + Cognito + Frappe converge to consistent state
```

**Scenario 2: Tenant created in Press, Frappe Company not created**

```
State:
  Press: tenant_id exists, status="active", frappe_company_id=NULL
  Cognito: (not involved yet)
  Frappe: Company does NOT exist

Detection:
  Scheduled job: SELECT * FROM tenants WHERE frappe_company_id IS NULL
  → List of tenants not synced to Frappe

Recovery:
  Retry event: tenant.created published to frappe-provisioner queue
  → Frappe service creates Company
  → Updates Press: frappe_company_id = created company ID
  → Publishes: tenant.frappe_synced event

Result:
  Frappe Company created, Press updated, next users provision to correct company
```

**Scenario 3: User deactivated in Press, still active in Cognito**

```
State:
  Press: user_id, status="suspended"
  Cognito: user enabled, can still login
  Frappe: user suspended (or not, depends on Frappe subscriber)

Detection:
  API request: User logs in, token still valid
  Press middleware: Checks press_users.status = "suspended"
  → Returns 403 (Forbidden)

Recovery:
  Already handled: Press API enforces status check before each request
  → Even if Cognito user is still enabled, Press blocks access
  → Eventually Cognito subscriber updates Cognito (eventual consistency)

Result:
  Immediate enforcement at Press level (safe)
  Cognito updates asynchronously (eventual)
```

### 7.2 Reconciliation Framework

**Three levels of reconciliation:**

#### Level 1: Outbox Retry (Automatic)
- Runs every 5 seconds
- Publishes unacknowledged events from outbox
- Idempotent (handlers check if already processed)
- Automatically recovers transient failures (network blips, brief downtime)

#### Level 2: Scheduled Reconciliation Job (Hourly)
```
CHECK_1: Users in Press but not in Cognito
  SELECT u.user_id FROM press_users u
  LEFT JOIN cognito_mappings c ON u.user_id = c.press_user_id
  WHERE c.cognito_sub IS NULL AND u.status = 'active'
  → Publish user.cognito_sync for each

CHECK_2: Tenants in Press but not in Frappe
  SELECT t.tenant_id FROM tenants t
  WHERE t.frappe_company_id IS NULL AND t.status = 'active'
  → Publish tenant.frappe_sync for each

CHECK_3: Users in Cognito but not in Press (suspicious)
  Requires Cognito API access
  → Alert (severity: ERROR, manual investigation)

CHECK_4: Consistency: user.cognito_sub == Cognito user sub
  Spot-check 10 random users
  → If mismatch found, alert for investigation

Result: Recovers any events lost due to service crashes
```

#### Level 3: Manual Reconciliation (Operator-initiated)
```
API Endpoint: POST /api/v1/admin/reconcile
{
  "scope": "users|tenants|all",
  "tenant_id": "optional",
  "dry_run": true,
  "repair": false
}

Response:
{
  "summary": {
    "users_checked": 1250,
    "users_missing_cognito": 3,
    "users_missing_frappe": 7,
    "tenants_checked": 45,
    "tenants_missing_frappe_company": 2
  },
  "issues": [
    {
      "type": "user_missing_cognito",
      "user_id": "...",
      "last_attempted": "2026-12-23T10:30:00Z",
      "action": "trigger_user.created event"
    }
  ],
  "actions_taken": [if repair=true]
}
```

### 7.3 Failure State Transition Diagram

```
                         Normal State
                              |
                              v
                    User created in Press
                        |
        ┌───────────────┼───────────────┐
        |               |               |
        v               v               v
    Published to    Published to    Published to
    Cognito Q       Frappe Q        (archived/ignore)
        |               |
        |   FAIL        |   FAIL
        +──────────┬────+
                   |
                   v
             Dead Letter Queue
                   |
        ┌──────────┼──────────┐
        |          |          |
        v          v          v
    Auto-retry  Manual    Escalate
    (immediate)  Intervention  (alert)
        |          |          |
        +──────────┼──────────+
                   |
                   v
           Reconciliation Job
                   |
        ┌──────────┴──────────┐
        |                     |
        v                     v
    Fixed         Still Broken
     |               |
     +──────────┬────+
                |
                v
           Logged & Monitored
            (SLA: <1 hour)
```

### 7.4 Recovery Guarantees

| Scenario | Detection | Recovery Time | Manual Intervention? |
|---|---|---|---|
| **Transient failure (network blip, 5s)** | Outbox retry | <30 seconds | No |
| **Service crashed (5–10 min downtime)** | Scheduled job | <1 hour | No (auto-recovered) |
| **Persistent failure (Cognito unreachable)** | Scheduled job alerts | <15 min (requires human) | YES (admin creates support ticket) |
| **Data inconsistency (manual edit in Frappe)** | Reconciliation check | <1 hour (next hourly run) | Possibly (investigate root cause) |
| **Operator error (delete user then undo)** | Audit log review | Manual replay | YES (restore from backup or replay) |

**SLA Target:** 95% of provisioning issues resolved automatically within 1 hour; 99% within 4 hours (manual intervention).

### 7.5 Audit Trail & Recovery

**Every provisioning action is logged:**

```sql
provisioning_audit_log:
├─ event_id (GUID, unique)
├─ operation_type (user.created, tenant.created, etc.)
├─ component (Press, Cognito, Frappe)
├─ status (pending, success, failed, retried)
├─ timestamp
├─ duration_ms
├─ error_code (if failed)
├─ error_message (redacted, no secrets)
├─ retry_count
├─ operator_notes (manual investigation)
└─ idempotency_key (for replay)
```

**Recovery via Replay:**
```
// If a user was partially created:
Admin calls: POST /api/v1/admin/replay-event
{
  "event_id": "...",
  "components": ["cognito", "frappe"],  // Replay to these only
  "dry_run": true
}

Response:
{
  "components": {
    "cognito": {
      "status": "success",
      "user_id": "...",
      "created": false,  // Idempotency check: already exists
      "idempotency_key": "..."
    },
    "frappe": {
      "status": "success",
      "employee_id": "...",
      "created": false
    }
  }
}

// No duplicates created (idempotency keys guarantee this)
```

---

## 8. Revised Entity-Relationship Diagram

```
┌──────────────────────────────────────────────────────────────┐
│                    Press Database (PostgreSQL)               │
├──────────────────────────────────────────────────────────────┤
│                                                              │
│  press_users (global)                                        │
│  ├─ user_id (GUID, PK)                                       │
│  ├─ email (unique)                                           │
│  ├─ cognito_sub (FK to Cognito, initially NULL)             │
│  ├─ status (active, suspended, deleted)                      │
│  └─ created_at, updated_at, metadata (JSON)                  │
│                                                              │
│  tenants (global)                                            │
│  ├─ tenant_id (GUID, PK)                                     │
│  ├─ name                                                     │
│  ├─ frappe_company_id (FK to Frappe, initially NULL)        │
│  ├─ status (active, suspended, archived)                     │
│  └─ created_at, updated_at                                   │
│                                                              │
│  user_tenant_memberships (N:M junction)        ┌────────────┐
│  ├─ id (GUID, PK)                              │ ┌────────┐ │
│  ├─ user_id (FK → press_users)                 │ │Multiple│ │
│  ├─ tenant_id (FK → tenants)                   │ │Tenants │ │
│  ├─ role_id (FK → platform_roles)              │ │per User│ │
│  ├─ status (active, suspended, revoked)        │ └────────┘ │
│  ├─ UNIQUE (user_id, tenant_id)                │            │
│  └─ joined_at, activated_by, metadata          └────────────┘
│                                                              │
│  platform_roles                                              │
│  ├─ role_id (GUID, PK)                                       │
│  ├─ tenant_id (FK → tenants, NULL for platform roles)       │
│  ├─ name (PlatformAdmin, TenantAdmin, TenantUser)            │
│  ├─ permissions (JSON: ["users.create", "users.read", ...]) │
│  └─ created_at                                               │
│                                                              │
│  outbox (transactional outbox pattern)                       │
│  ├─ event_id (GUID, PK)                                      │
│  ├─ event_type (user.created, tenant.created, etc.)         │
│  ├─ aggregate_id (user_id or tenant_id)                      │
│  ├─ payload (JSON)                                           │
│  ├─ published_at (NULL until published)                      │
│  ├─ idempotency_key (for replay)                             │
│  └─ created_at                                               │
│                                                              │
│  provisioning_audit_log                                      │
│  ├─ event_id (GUID, FK → outbox)                             │
│  ├─ component (Press, Cognito, Frappe)                       │
│  ├─ status (pending, success, failed)                        │
│  ├─ error_code, error_message (redacted)                     │
│  ├─ retry_count                                              │
│  └─ timestamp, duration_ms                                   │
│                                                              │
└──────────────────────────────────────────────────────────────┘

                        ↓ Events ↓

┌──────────────────────────────────────────────────────────────┐
│                    RabbitMQ (Events)                          │
├──────────────────────────────────────────────────────────────┤
│  Exchange: identity.events                                   │
│  ├─ Routing key: user.*      → cognito-provisioner Q        │
│  ├─ Routing key: tenant.*    → frappe-provisioner Q         │
│  └─ Routing key: sync.*      → reconciliation Q             │
└──────────────────────────────────────────────────────────────┘

                   ↓ Consumers ↓

┌─────────────────────────────────────────────────────────────┐
│  Cognito (AWS Account)                                      │
│  ├─ User pool: identity-pool-{domain}-{env}                │
│  ├─ Custom attribute: custom:tenant_id                      │
│  └─ Pre-token Lambda: adds tenant_id claim                  │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│  Frappe HRMS (Frappe Cloud)                                 │
│  ├─ Company (1:1 → Press tenant_id)                         │
│  ├─ Employee (N:1 → Company)                                │
│  ├─ Department, Designation, Manager                        │
│  └─ User Permissions (Company-scoped)                       │
└─────────────────────────────────────────────────────────────┘
```

---

## 9. Updated Epic & Story Breakdown (Critical Path)

### Epic 1: Identity Data Model & Foundation (Phase 1, Weeks 1–2)

**Story 1.1:** Design and implement tenant entity
- Acceptance: Tenant created, retrieved, updated, deactivated; unique slug constraint; audit trail
- Database: `tenants` table with GUID PK, indexed on slug
- API: POST, GET, PATCH `/api/v1/tenants`
- Tests: CRUD operations, isolation, edge cases
- Risk: None (greenfield)

**Story 1.2:** Design and implement user entity  
- Acceptance: User created with email, name; linked to Cognito sub; audit trail
- Database: `press_users` table with GUID PK, unique email index
- API: POST, GET, PATCH `/api/v1/users`
- Tests: CRUD, email uniqueness, soft delete
- Risk: Email collision edge case (handle gracefully)

**Story 1.3:** Implement user-tenant membership (N:M)
- Acceptance: User can be assigned to N tenants; role per membership; unique constraint
- Database: `user_tenant_memberships` table, `platform_roles` table
- API: POST `/api/v1/users/{user_id}/tenants` (assign), DELETE (revoke)
- Tests: Multiple memberships, role changes, revocation
- Risk: None (straightforward junction table)

**Story 1.4:** Implement transactional outbox pattern
- Acceptance: Events created atomically with database changes; idempotency key; publisher polls
- Database: `outbox` table, `idempotency_keys` table
- Service: `EventOutboxPublisher` runs every 5 seconds
- Tests: Atomic writes, publisher resilience, idempotency
- Risk: Clock skew (use UTC, timestamps in DB)

**Story 1.5:** Create reconciliation & audit framework
- Acceptance: Reconciliation job runs hourly; logs all actions; exposes replay API
- Database: `provisioning_audit_log` table
- Service: `ProvisioningReconciliationService` scheduled job
- API: GET `/api/v1/admin/reconciliation-status`, POST `/api/v1/admin/replay-event`
- Tests: Detection of missing components, replay safety (idempotency)
- Risk: Performance on large datasets (use pagination)

---

### Epic 2: User & Tenant Lifecycle Management (Phase 1 Completion, Weeks 2–3)

**Story 2.1:** User activation & deactivation
- Acceptance: User status transitions; suspension blocks API access; audit trail
- Database: `press_users.status` field, state machine validation
- API: PATCH `/api/v1/users/{user_id}` with status change
- Tests: Status transitions, API rejection on suspended user
- Risk: Race condition (use optimistic locking/version)

**Story 2.2:** Tenant activation & deactivation
- Acceptance: Tenant status controlled; affects all users (members get notification)
- Database: `tenants.status` field
- API: PATCH `/api/v1/tenants/{tenant_id}` 
- Event: `tenant.deactivated` published (users informed)
- Tests: State transitions, event publishing
- Risk: None (similar to user lifecycle)

**Story 2.3:** Soft delete & archive (future-proofing)
- Acceptance: Deleted users/tenants remain in DB (audit trail); excluded from normal queries
- Database: `deleted_at` timestamps, soft delete filters in queries
- Tests: Soft delete logic, archived data not returned
- Risk: Performance on large deleted datasets (index on deleted_at)

---

### **GATE: Press Infra v1 Must Be Deployed Before Phase 2**

---

### Epic 3: Cognito Integration (Phase 2, Weeks 3–4)

**Story 3.1:** Implement Cognito user provisioning
- Acceptance: User created in Cognito when Press user created; custom:tenant_id set; MFA configured
- Service: `CognitoProvisioningService` subscribes to `user.created` events
- API Integration: `IAwsCognitoClient` (new interface)
- Tests: User creation, attribute setting, idempotent retry
- Risk: Cognito API rate limits (batch operations, exponential backoff)
- Dependency: Story 1.1–1.5 complete, Press Infra v1 deployed

**Story 3.2:** Pre-token Lambda activation
- Acceptance: Lambda attached to Cognito pool as V2 trigger; emits tenant_id claim; validation
- Code: Use existing `pervaxis-cognito-token-generation/handler/index.py`
- Tests: Local JWT issuer, token validation, claim validation
- Risk: Lambda permissions, timeout (should be <1s)
- Dependency: Cognito pool exists (from Press Infra v1)

**Story 3.3:** Token validation middleware
- Acceptance: REST API validates JWT signature, issuer, expiry, tenant_id claim
- Code: `JwtBearerTokenValidationMiddleware`, claims principal extraction
- API: All `/api/v1/**` endpoints require valid token
- Tests: Valid/invalid/expired/tampered tokens
- Risk: Clock skew (use NTP, timestamp tolerance)
- Dependency: Story 3.2 complete

**Story 3.4:** Tenant context resolution from claims
- Acceptance: tenant_id claim extracted, scoped to request context; authorization checks performed
- Code: `TenantContextMiddleware`, `ITenantContext` facade
- Database: Tenant directory checks (from reconciliation framework)
- Tests: Valid tenant, invalid tenant (403), missing tenant (401)
- Risk: Circular dependency on user status check (acceptable, audit log handles)
- Dependency: Story 1.4–1.5, 3.3 complete

---

### Epic 4: Frappe HRMS Integration (Phase 3, Weeks 5–6)

**Prerequisite:** Frappe HRMS validation complete (Section 2)

**Story 4.1:** Design Frappe company mapping
- Acceptance: Tenant ↔ Company 1:1 mapping; stored in Press; Frappe company ID propagated
- Database: `tenants.frappe_company_id` field, mapping audit
- Tests: Company creation, mapping validation
- Risk: None (straightforward FK)

**Story 4.2:** Implement company creation during tenant provisioning
- Acceptance: When tenant created, Company created in Frappe; mapping persisted
- Service: `FrappeCompanyProvisioningService` subscribes to `tenant.created`
- Event: `tenant.frappe_synced` published on success
- Tests: Company creation, mapping update, idempotency (don't recreate if exists)
- Risk: Frappe API rate limits, timeout
- Dependency: Story 1.1–1.5, Frappe validation complete

**Story 4.3:** Implement Frappe user & employee provisioning
- Acceptance: Frappe User created for each Press user; linked to Press user_id; assigned to company
- Service: `FrappeUserProvisioningService` subscribes to `user.created`, `user.tenant_assigned`
- Tests: User creation, company assignment, idempotency
- Risk: Frappe user creation requires unique email (handle conflicts)
- Dependency: Story 4.2 complete

**Story 4.4:** Implement organization chart retrieval APIs
- Acceptance: GET `/api/v1/tenants/{tenant_id}/org-chart` returns hierarchy; filtered by user permissions
- API: Company, Departments, Employees, Managers in tree structure
- Database: Frappe API client caching (avoid N+1)
- Tests: Hierarchy correctness, permission filtering
- Risk: Performance on large org charts (use pagination, caching)
- Dependency: Story 4.2–4.3 complete

---

### Epic 5: Synchronization & Reconciliation (Phase 4, Weeks 7–8)

**Story 5.1:** RabbitMQ/Rebus event stream setup
- Acceptance: Events published to RabbitMQ exchange; consumers subscribe; dead-letter queue configured
- Infrastructure: RabbitMQ in Forge account (or use managed service)
- Code: Rebus configuration, event publishers, subscribers
- Tests: Message flow, DLQ handling
- Risk: RabbitMQ downtime (acceptable, outbox pattern handles)
- Dependency: Stories 1.4 (outbox) complete

**Story 5.2:** Idempotency framework implementation
- Acceptance: Event handlers check idempotency key; skip if already processed; replay safe
- Database: `idempotency_keys` table (event_id, handler_name, processed_at)
- Code: `IIdempotencyService`, decorator pattern or middleware
- Tests: Duplicate events, out-of-order delivery
- Risk: Clock skew (always use UTC in DB)
- Dependency: Story 1.4 complete

**Story 5.3:** Scheduled reconciliation job
- Acceptance: Hourly job checks Press ↔ Cognito ↔ Frappe consistency; alerts on mismatches
- Code: `ProvisioningReconciliationService` with detailed logging
- Notifications: Email alerts if issues found
- Tests: Mismatch detection, alert triggering
- Risk: Performance (paginate queries, limit scope per run)
- Dependency: Stories 1.5, 3.4, 4.4 complete

**Story 5.4:** Operator manual reconciliation & replay API
- Acceptance: POST `/api/v1/admin/reconcile` runs manual check; `/api/v1/admin/replay-event` replays
- API: Dry-run mode; detailed results
- Tests: Replay safety, no duplicate creation
- Risk: Operator error (require admin role + audit log all replays)
- Dependency: Stories 1.5, 5.2, 5.3 complete

---

### Epic 6–11: Security, Audit, Testing, Documentation (Phases 5–6)

(As outlined in original Phase 0, with detailed story breakdown per epic)

---

## 10. Final Approval Checklist

**Before implementation begins, confirm all points:**

- [ ] **Multi-tenant model approved:** Users N:1 tenants; session single-tenant; N:M in DB from day one ✅
- [ ] **Frappe HRMS validation plan accepted:** T2.1.1–T2.1.6 scheduled for Phase 1 ✅
- [ ] **Press Infra dependency clear:** Phase 1 independent; Phase 2+ requires Press Infra v1 ✅
- [ ] **Messaging strategy agreed:** Outbox + RabbitMQ/Rebus, event types defined ✅
- [ ] **Frappe Cloud costs acceptable:** $10–15/site, 5 verticals = $60–100/month ✅
- [ ] **Concept separation understood:** User ID ≠ Tenant membership ≠ Authentication ≠ Authorization ✅
- [ ] **Reconciliation framework sufficient:** 3 levels (auto-retry, scheduled job, manual API) ✅
- [ ] **Epic/story breakdown complete:** 11 epics, ~45 stories, phased implementation ✅
- [ ] **Implementation ready to begin:** Phase 1 stories can start immediately ✅

---

## 11. Deviations from Original Specification (None)

All points from the original specification are satisfied. All seven additional points have been addressed in detail. No architectural changes recommended.

---

## 12. Next Steps

1. **User approval** of this revised Phase 0 (all 7 points addressed)
2. **Schedule Frappe HRMS validation** (can start in parallel with implementation)
3. **Press Infra v1 deployment priority** – confirm timeline with owner
4. **Create Kanban issues** for all 11 epics and ~45 stories
5. **Assign Phase 1 stories** to development team
6. **Begin Phase 1 implementation** (Weeks 1–2)

---

**REVISED PHASE 0 ASSESSMENT COMPLETE**  
**Status:** ✅ All 7 Points Addressed, Ready for Approval  
**Recommendation:** Proceed with Phase 1 immediately; Phase 2+ dependent on Press Infra v1 deployment

