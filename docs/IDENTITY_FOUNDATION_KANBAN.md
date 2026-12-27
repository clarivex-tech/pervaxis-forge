# Pervaxis Identity Foundation – Kanban Backlog

**Version:** 1.0  
**Date:** December 23, 2026  
**Status:** Ready for GitHub Project Board Import  
**Total:** 11 Epics, ~45 Stories, 6 Phases

---

## Kanban Structure

**Board:** Clarivex Tech > Projects > 6 (Pervaxis Forge)  
**Columns:** Backlog, Ready, In Progress, Blocked, In Review, Done  
**Naming:** `#<ISSUE>` format used consistently

---

## PHASE 1: Identity Data Model & Foundation (Weeks 1–2)

### Epic 1: Identity Data Model & Foundation

**Epic Description:**  
Design and implement core database schema for identity management. Establish tenant, user, and membership entities. Implement transactional outbox pattern for event sourcing. Create reconciliation and audit framework.

**Acceptance Criteria (Epic-level):**
- [ ] All tenant/user/membership CRUD operations working
- [ ] Outbox events published and consumed
- [ ] Reconciliation job detects inconsistencies
- [ ] Audit trail captures all identity changes
- [ ] All stories in Phase 1 delivered

---

#### Story 1.1: Design and implement tenant entity

**Description:**  
Create `tenants` database table and core tenant management functionality. Tenants are top-level organizations in Pervaxis. Each tenant has a unique identifier (GUID), slug, display name, and status.

**Acceptance Criteria:**
- [ ] `tenants` table exists in PostgreSQL with correct schema (tenant_id GUID PK, slug unique, name, status, created_at, updated_at)
- [ ] Tenant entity created via `POST /api/v1/tenants` endpoint
- [ ] Tenant retrieved via `GET /api/v1/tenants/{tenant_id}` endpoint
- [ ] Tenant updated via `PATCH /api/v1/tenants/{tenant_id}` endpoint
- [ ] Tenant slug is unique and immutable (cannot be changed after creation)
- [ ] Tenant creation generates `TenantId` using lowercase GUID format
- [ ] Audit trail captures: created_by, updated_by, change timestamps
- [ ] API returns 404 for non-existent tenant
- [ ] Validation: slug min 3 chars, max 50 chars, lowercase alphanumeric + hyphens only
- [ ] Unit tests: CRUD operations, validation, slug uniqueness
- [ ] Integration tests: EF Core mapping, database constraints

**Story Points:** 5  
**Complexity:** Medium  
**Risk:** None (greenfield schema)  
**Dependencies:** None  
**Owner:** TBD  
**Branch:** `feature/1.1-tenant-entity`

---

#### Story 1.2: Design and implement user entity

**Description:**  
Create `press_users` database table and core user management functionality. Users are global entities (shared across all tenants). Each user has email, name, Cognito sub identifier (initially NULL), and status.

**Acceptance Criteria:**
- [ ] `press_users` table exists (user_id GUID PK, email unique, first_name, last_name, cognito_sub, status, created_at, updated_at, metadata JSON)
- [ ] User created via `POST /api/v1/users` endpoint (email, first_name, last_name required)
- [ ] User retrieved via `GET /api/v1/users/{user_id}` endpoint
- [ ] User updated via `PATCH /api/v1/users/{user_id}` endpoint
- [ ] User email is unique and validated (RFC 5322 format)
- [ ] cognito_sub is nullable (populated during Cognito provisioning in Phase 2)
- [ ] User status field: active, suspended, deleted
- [ ] Soft delete: deleted_at timestamp (deleted users excluded from normal queries)
- [ ] Audit trail: created_by, updated_by, change timestamps
- [ ] Metadata JSON allows extensible attributes (phone, department, etc.)
- [ ] API returns 404 for non-existent user
- [ ] Unit tests: CRUD, email validation, uniqueness
- [ ] Integration tests: EF Core, soft delete filters

**Story Points:** 5  
**Complexity:** Medium  
**Risk:** Email uniqueness edge case (handle gracefully with 409 Conflict)  
**Dependencies:** Story 1.1 (should be independent but conceptually part of same phase)  
**Owner:** TBD  
**Branch:** `feature/1.2-user-entity`

---

#### Story 1.3: Implement user-tenant membership (N:M relationship)

**Description:**  
Create `user_tenant_memberships` and `platform_roles` tables. Users belong to N tenants; each membership has a role. Roles define permissions within a tenant context.

**Acceptance Criteria:**
- [ ] `user_tenant_memberships` table exists (id GUID PK, user_id FK, tenant_id FK, role_id FK, status, joined_at, activated_by, metadata JSON)
- [ ] `platform_roles` table exists (role_id GUID PK, name, tenant_id FK nullable, permissions JSON array)
- [ ] Unique constraint on (user_id, tenant_id) – user can't be assigned to same tenant twice
- [ ] User assigned to tenant: `POST /api/v1/users/{user_id}/tenants` with role_id
- [ ] Membership retrieved: `GET /api/v1/users/{user_id}/tenants` lists all memberships
- [ ] Membership revoked: `DELETE /api/v1/users/{user_id}/tenants/{tenant_id}`
- [ ] Membership status transitions: active → suspended → revoked
- [ ] Default roles created: PlatformAdmin, TenantAdmin, TenantUser (seeded in migration)
- [ ] Role assignment scoped to membership (user can have different roles per tenant)
- [ ] Permissions stored as JSON array: ["users.create", "users.read", "tenants.admin", ...]
- [ ] Audit trail: who assigned, when, permission changes
- [ ] Unit tests: Multiple memberships, role changes, revocation
- [ ] Integration tests: Composite unique constraint, FK relationships

**Story Points:** 8  
**Complexity:** Medium  
**Risk:** None (straightforward junction table)  
**Dependencies:** Stories 1.1, 1.2 must be complete  
**Owner:** TBD  
**Branch:** `feature/1.3-user-tenant-membership`

---

#### Story 1.4: Implement transactional outbox pattern

**Description:**  
Create `outbox` and `idempotency_keys` tables. Implement outbox pattern to ensure identity events are published atomically with database changes. Events are durable and can be replayed.

**Acceptance Criteria:**
- [ ] `outbox` table exists (event_id GUID PK, event_type, aggregate_id, payload JSON, published_at nullable, idempotency_key, created_at)
- [ ] `idempotency_keys` table exists (event_id FK, handler_name, processed_at)
- [ ] Events published atomically in same transaction as entity changes (tenant.created → outbox entry)
- [ ] `EventOutboxPublisher` service runs every 5 seconds
- [ ] Publisher retrieves unpublished events (WHERE published_at IS NULL)
- [ ] Publisher sends events to RabbitMQ (queued in Phase 4)
- [ ] On successful queue, marks event published_at = NOW()
- [ ] On failure, retries up to 3 times with exponential backoff (1s, 10s, 100s)
- [ ] After 3 failures, moves to dead-letter log (preserves for manual intervention)
- [ ] Idempotency key prevents duplicate event processing
- [ ] Event payload validation: contains required fields, JSON schema validation
- [ ] Unit tests: Atomic writes, publisher resilience, idempotency keys
- [ ] Integration tests: EF Core transaction behavior, publisher message delivery
- [ ] Database performance: indexes on (published_at, event_type, created_at)

**Story Points:** 8  
**Complexity:** High  
**Risk:** Clock skew (always use UTC, DB timestamps, NTP sync)  
**Dependencies:** Story 1.1–1.3 should be complete (need entity changes to generate events)  
**Owner:** TBD  
**Branch:** `feature/1.4-outbox-pattern`

---

#### Story 1.5: Create reconciliation & audit framework

**Description:**  
Create `provisioning_audit_log` table. Implement reconciliation job that runs hourly to detect inconsistencies between Press, Cognito, and Frappe. Provide audit trail and manual replay API.

**Acceptance Criteria:**
- [ ] `provisioning_audit_log` table exists (event_id FK, component, status, error_code, error_message redacted, retry_count, timestamp, duration_ms, operator_notes)
- [ ] `ProvisioningReconciliationService` scheduled job runs every 60 minutes
- [ ] Reconciliation job checks:
  - [ ] Users in Press but not in Cognito (status check: press_users.cognito_sub IS NULL AND status='active')
  - [ ] Tenants in Press but Frappe company not created (status check: tenants.frappe_company_id IS NULL AND status='active')
  - [ ] All checks paginated (max 1000 items per check)
  - [ ] Results logged with counts and affected IDs
  - [ ] Alerts generated if issues found (>5 items in any category)
- [ ] Replay API: `POST /api/v1/admin/replay-event` with event_id, dry_run flag
- [ ] Replay verification: idempotency ensures no duplicates created
- [ ] Reconciliation summary API: `GET /api/v1/admin/reconciliation-status` returns last run summary
- [ ] Audit log captures: event_id, component (Press, Cognito, Frappe), status, timestamp, duration
- [ ] Error messages stored (redacted: no secrets, tokens, or PII)
- [ ] Operator notes field for manual investigation
- [ ] Database performance: indexes on component, timestamp, status
- [ ] Unit tests: Reconciliation logic, alert conditions
- [ ] Integration tests: Job execution, replay safety

**Story Points:** 13  
**Complexity:** High  
**Risk:** Performance on large datasets (pagination required)  
**Dependencies:** Stories 1.1–1.4 complete  
**Owner:** TBD  
**Branch:** `feature/1.5-reconciliation-audit`

---

## PHASE 2: User & Tenant Lifecycle Management (Weeks 2–3)

### Epic 2: User & Tenant Lifecycle Management

**Epic Description:**  
Implement full lifecycle management for users and tenants. Users transition through states: active, suspended, deleted. Same for tenants. Implement state machine validation and audit events.

**Acceptance Criteria (Epic-level):**
- [ ] User status transitions working (active ↔ suspended → deleted)
- [ ] Tenant status transitions working
- [ ] Status changes block API access appropriately
- [ ] Audit trail captures all transitions
- [ ] Soft delete working (data not lost)

---

#### Story 2.1: User activation & deactivation

**Description:**  
Implement user status state machine. Users can be activated, suspended, and soft-deleted. Suspended users cannot access APIs. Status changes are audited.

**Acceptance Criteria:**
- [ ] User status field: `active`, `suspended`, `deleted` (soft delete)
- [ ] Status transitions via `PATCH /api/v1/users/{user_id}` endpoint with new status
- [ ] Valid transitions: active ↔ suspended, any → deleted (soft)
- [ ] Invalid transitions: deleted → active (once deleted, stay deleted)
- [ ] Suspended user attempts API call → 403 Forbidden response
- [ ] API checks: before each request, verify `press_users.status = 'active'`
- [ ] Soft delete: `deleted_at` timestamp set, but row remains in DB
- [ ] Soft delete filters: normal queries exclude deleted users
- [ ] Admin API: `GET /api/v1/admin/users?include_deleted=true` to see deleted users
- [ ] Audit event: user.deactivated, user.activated, user.deleted published
- [ ] Suspension triggers notification event (can be used for email/Slack alerts)
- [ ] Database: add `deleted_at` column, update queries with soft delete filter
- [ ] Unit tests: Status transitions, invalid transitions, API rejection
- [ ] Integration tests: Middleware verification, audit events

**Story Points:** 8  
**Complexity:** Medium  
**Risk:** Race condition on status check (use optimistic locking/version column)  
**Dependencies:** Stories 1.1–1.5, 2.0 (Epic started)  
**Owner:** TBD  
**Branch:** `feature/2.1-user-lifecycle`

---

#### Story 2.2: Tenant activation & deactivation

**Description:**  
Implement tenant status state machine. Tenants can be activated, suspended, and archived. When a tenant is deactivated, all users in that tenant are notified.

**Acceptance Criteria:**
- [ ] Tenant status field: `active`, `suspended`, `archived`
- [ ] Status transitions via `PATCH /api/v1/tenants/{tenant_id}` endpoint
- [ ] Valid transitions: active ↔ suspended, any → archived
- [ ] Invalid transitions: archived → active
- [ ] Suspended tenant: users still associated but cannot create/update resources
- [ ] Archived tenant: read-only (no changes allowed)
- [ ] Audit event: tenant.suspended, tenant.activated, tenant.archived published
- [ ] Deactivation event includes: tenant_id, reason, deactivated_by
- [ ] API enforces tenant status: request scoped to inactive tenant → 403 Forbidden
- [ ] Soft delete: archived tenants remain in DB (audit trail)
- [ ] Database: add `archived_at` column, update status checks
- [ ] Unit tests: Status transitions, invalid transitions, permission checks
- [ ] Integration tests: User notification flow, audit events

**Story Points:** 8  
**Complexity:** Medium  
**Risk:** None (similar to user lifecycle)  
**Dependencies:** Stories 1.1–1.5, 2.1  
**Owner:** TBD  
**Branch:** `feature/2.2-tenant-lifecycle`

---

#### Story 2.3: Soft delete & archive patterns

**Description:**  
Establish soft delete conventions across all entities. Deleted data remains in DB for audit trail and recovery. Implement filters to exclude soft-deleted data from normal queries.

**Acceptance Criteria:**
- [ ] All tenant-owned entities support soft delete (`deleted_at` timestamp)
- [ ] Query filters: `WHERE deleted_at IS NULL` added to all repository queries
- [ ] Admin functions: `WithDeleted()` scope to include deleted rows
- [ ] Soft delete triggers: `UPDATE tenants SET deleted_at=NOW() WHERE id=...` (no DELETE)
- [ ] Restore function: `PATCH /api/v1/admin/users/{user_id}/restore` (admin only)
- [ ] Restore requires audit reason: `reason` parameter
- [ ] Database performance: index on (entity_id, deleted_at)
- [ ] Archival retention: 90-day purge policy (soft-deleted after 90 days can be hard-deleted)
- [ ] Purge job: scheduled nightly, removes hard-delete candidates
- [ ] Unit tests: Soft delete filters, restore, purge
- [ ] Integration tests: EF Core query filters, performance

**Story Points:** 5  
**Complexity:** Low  
**Risk:** Performance on large deleted datasets (index optimization needed)  
**Dependencies:** Stories 2.1, 2.2  
**Owner:** TBD  
**Branch:** `feature/2.3-soft-delete-archive`

---

**🚨 GATE: Press Infra v1 must be deployed before Phase 3 begins 🚨**

---

## PHASE 3: AWS Cognito Integration (Weeks 3–4)

### Epic 3: Cognito Integration

**Epic Description:**  
Integrate AWS Cognito for authentication. Users are provisioned in Cognito with custom `tenant_id` attribute. Pre-token Lambda adds tenant_id claim to access tokens. API validates tokens and enforces tenant scoping.

**Acceptance Criteria (Epic-level):**
- [ ] Cognito users created when Press users created
- [ ] Pre-token Lambda emits tenant_id claim
- [ ] API validates JWT and extracts tenant_id
- [ ] All requests tenant-scoped via claim
- [ ] Token validation middleware working

**Prerequisite:** Press Infra v1 deployed (Cognito user pool exists)

---

#### Story 3.1: Implement Cognito user provisioning

**Description:**  
Create service to provision Press users into Cognito. When user created in Press, automatically create Cognito user with custom:tenant_id attribute set.

**Acceptance Criteria:**
- [ ] `CognitoProvisioningService` created (subscribes to user.created events from outbox)
- [ ] Service implements `IUserProvisioningSubscriber`
- [ ] On user.created event: create Cognito user with email, name, temporary password
- [ ] Custom attribute `custom:tenant_id` set to tenant GUID (assigned during user creation)
- [ ] User status: `FORCE_CHANGE_PASSWORD` (must change temp password on first login)
- [ ] MFA optional in dev, required in prod (configuration from Press Infra)
- [ ] Cognito user sub returned and stored in `press_users.cognito_sub`
- [ ] Idempotency: if user already exists in Cognito (by email), skip creation
- [ ] Error handling: on Cognito API failure, publishes `user.cognito_provisioning_failed` event
- [ ] Retry logic: exponential backoff, max 3 retries before DLQ
- [ ] Event handler catches and logs all errors (redacted, no credentials)
- [ ] Unit tests: User creation, attribute setting, idempotency
- [ ] Integration tests: Mock Cognito client (or test against real Cognito dev pool)
- [ ] Performance: batch provisioning support (provision 100 users in parallel, respecting rate limits)

**Story Points:** 13  
**Complexity:** High  
**Risk:** Cognito API rate limits (batch, exponential backoff); attribute immutability  
**Dependencies:** Stories 1.1–1.5, Phase 1 complete, Press Infra v1 deployed  
**Owner:** TBD  
**Branch:** `feature/3.1-cognito-provisioning`

---

#### Story 3.2: Pre-token Lambda activation

**Description:**  
Activate existing pre-token Lambda handler in Cognito user pool. Lambda runs on token issuance and adds tenant_id claim to access token.

**Acceptance Criteria:**
- [ ] Lambda code from `pervaxis-cognito-token-generation/handler/index.py` reviewed
- [ ] Lambda deployed to Forge account Lambda function
- [ ] Lambda attached to Cognito user pool as Pre Token Generation V2.0 trigger
- [ ] Lambda execution role has `logs:CreateLogGroup`, `logs:CreateLogStream`, `logs:PutLogEvents` (CloudWatch logs only)
- [ ] Lambda environment variables: `COGNITO_USER_POOL_ID`, `TENANT_ATTRIBUTE_NAME` ("custom:tenant_id")
- [ ] Lambda logic:
  - [ ] Extracts user attributes from event
  - [ ] Reads `custom:tenant_id` attribute
  - [ ] Validates: not empty, valid GUID format
  - [ ] Rejects: missing, invalid, all-zero GUID
  - [ ] Adds `tenant_id` claim to access token
  - [ ] On validation failure: returns `claimsOverride.claimsToAddOrOverride = null` (token not issued)
- [ ] Lambda timeout: 5 seconds (should complete in <1s)
- [ ] Lambda logs: tenant_id claim added, validation failures (no PII/secrets logged)
- [ ] Cold start acceptable (<3s)
- [ ] Unit tests: Token generation, claim validation, failure cases
- [ ] Integration tests: Mock Cognito event, token structure validation

**Story Points:** 8  
**Complexity:** Medium  
**Risk:** Lambda permissions, timeout, cold start  
**Dependencies:** Story 3.1 (users provisioned), Press Infra v1 deployed  
**Owner:** TBD  
**Branch:** `feature/3.2-pretoken-lambda`

---

#### Story 3.3: Token validation middleware

**Description:**  
Implement JWT Bearer token validation middleware. All API endpoints validate token signature, issuer, expiry, and tenant_id claim.

**Acceptance Criteria:**
- [ ] Middleware added to request pipeline (early, before authorization)
- [ ] Token retrieved from Authorization header (Bearer scheme)
- [ ] Token signature validated against Cognito JWKS (issuer public keys)
- [ ] Validation checks:
  - [ ] Signature valid (RS256 algorithm)
  - [ ] Issuer matches Cognito pool ARN
  - [ ] Token not expired (exp claim)
  - [ ] token_use claim = "access"
  - [ ] client_id matches app client ID
  - [ ] tenant_id claim present and valid GUID
- [ ] Invalid tokens: 401 Unauthorized response
- [ ] Token claims extracted into ClaimsPrincipal
- [ ] ClaimsPrincipal available in request context (HttpContext.User)
- [ ] Invalid token errors logged (severity: INFO, no token value logged)
- [ ] JWKS cached (TTL 1 hour) to avoid repeated calls to Cognito
- [ ] Fallback to local signing key (for tests)
- [ ] Unit tests: Valid/invalid/expired/tampered tokens, issuer/algo validation
- [ ] Integration tests: JWT generation, claim validation, caching
- [ ] Performance: JWKS cache, minimal token parsing overhead

**Story Points:** 13  
**Complexity:** High  
**Risk:** Clock skew (token exp vs server time); JWKS cache staleness  
**Dependencies:** Story 3.2 complete  
**Owner:** TBD  
**Branch:** `feature/3.3-token-validation`

---

#### Story 3.4: Tenant context resolution from claims

**Description:**  
Extract tenant_id from token claims and establish tenant-scoped request context. Verify tenant exists and is active. All subsequent operations scoped to resolved tenant.

**Acceptance Criteria:**
- [ ] Middleware: `TenantContextMiddleware` runs after token validation
- [ ] Extracts tenant_id from ClaimsPrincipal (from token claim)
- [ ] Validates tenant exists: queries `tenants` table with `WHERE tenant_id = ...`
- [ ] Validates tenant status: must be `active` (not suspended/archived)
- [ ] On invalid/inactive tenant: 403 Forbidden response
- [ ] Establishes `ITenantContext` scope (AsyncLocal scope)
- [ ] `ITenantContext.TenantId` available throughout request lifetime
- [ ] `ITenantContext.IsResolved` returns true if tenant valid
- [ ] Exempt endpoints: health check, metrics, docs (no tenant required)
- [ ] Database queries: automatically scoped to resolved tenant
- [ ] Repository pattern: `TenantEfRepository` enforces composite key (tenant_id, entity_id)
- [ ] Tenant directory caching: 60-second TTL (can be configured)
- [ ] Failing directory check: 503 Service Unavailable (not 403)
- [ ] Request logging: tenant_id included in correlation ID
- [ ] Unit tests: Valid/invalid tenant, resolution scope, exempt endpoints
- [ ] Integration tests: Tenant scoping, repository queries

**Story Points:** 13  
**Complexity:** High  
**Risk:** Circular dependency (user status check vs. tenant context); tenant directory performance  
**Dependencies:** Stories 1.1–1.5, 2.0–2.2, 3.3 complete  
**Owner:** TBD  
**Branch:** `feature/3.4-tenant-context`

---

## PHASE 4: Frappe HRMS Integration (Weeks 5–6)

### Epic 4: Frappe HRMS Integration

**Epic Description:**  
Integrate Frappe HRMS for organization and employee management. When tenant created, Company created in Frappe. Users provisioned as Frappe Users. Employees linked to Frappe.

**Acceptance Criteria (Epic-level):**
- [ ] Frappe HRMS validation complete (Section 2 of Phase 0)
- [ ] Tenant ↔ Company 1:1 mapping
- [ ] User provisioning includes Frappe User creation
- [ ] Employee records linked to Press users
- [ ] Organization chart APIs working

**Prerequisite:** Frappe HRMS validation completed

---

#### Story 4.1: Design Frappe company mapping

**Description:**  
Establish 1:1 mapping between Press tenants and Frappe companies. Document mapping strategy and implement in database.

**Acceptance Criteria:**
- [ ] Requirement confirmed: each tenant maps to exactly one Frappe Company
- [ ] Column added: `tenants.frappe_company_id` (VARCHAR, FK to Frappe company ID)
- [ ] Column added: `tenants.frappe_site_url` (VARCHAR, Frappe site URL)
- [ ] Mapping table created: `tenant_frappe_mappings` (tenant_id, company_id, site_url, mapped_at)
- [ ] Unique constraint: Frappe company_id can map to only one Press tenant
- [ ] Mapping audit trail: who created, when, reason
- [ ] API endpoint: `GET /api/v1/tenants/{tenant_id}/frappe-mapping` returns mapping
- [ ] API endpoint: `POST /api/v1/admin/validate-frappe-mapping` checks consistency
- [ ] Database schema migration: EF Core migration + snapshot
- [ ] Unit tests: Mapping creation, uniqueness, FK constraints
- [ ] Integration tests: Mapping validation, consistency checks

**Story Points:** 5  
**Complexity:** Low  
**Risk:** None (straightforward schema change)  
**Dependencies:** Stories 1.1–1.5, Phase 1–3 (Frappe validation)  
**Owner:** TBD  
**Branch:** `feature/4.1-frappe-mapping`

---

#### Story 4.2: Implement company creation during tenant provisioning

**Description:**  
When tenant created in Press, automatically create corresponding Company in Frappe. Update mapping, publish sync event.

**Acceptance Criteria:**
- [ ] `FrappeCompanyProvisioningService` created (subscribes to tenant.created events)
- [ ] On tenant.created: 
  - [ ] Extract tenant_id, name, Frappe site URL (from Press config)
  - [ ] Call Frappe API: `POST /api/resource/company` with company name, country, etc.
  - [ ] Frappe Company created with standard fields
  - [ ] Press tenant updated: `frappe_company_id = company.name`
  - [ ] Mapping table updated
  - [ ] Event published: `tenant.frappe_synced`
- [ ] Idempotency: if Company already exists in Frappe (by name), skip creation
- [ ] Error handling: Frappe API failure → publishes `tenant.frappe_provisioning_failed`
- [ ] Retry logic: exponential backoff, max 3 retries
- [ ] Frappe API authentication: use integration user credentials from Secrets Manager
- [ ] Logging: success and failure cases (no credentials logged)
- [ ] Unit tests: Company creation, mapping update, idempotency
- [ ] Integration tests: Mock Frappe API (or test against dev Frappe instance)

**Story Points:** 13  
**Complexity:** High  
**Risk:** Frappe API credentials management, rate limits, partial failure  
**Dependencies:** Stories 1.1–1.5, 4.1, Phase 1–3 complete  
**Owner:** TBD  
**Branch:** `feature/4.2-frappe-company-creation`

---

#### Story 4.3: Implement Frappe user & employee provisioning

**Description:**  
When user created in Press and assigned to tenant, create Frappe User and Employee records. Link to Frappe Company.

**Acceptance Criteria:**
- [ ] `FrappeUserProvisioningService` subscribes to:
  - [ ] `user.created` event (creates Frappe User)
  - [ ] `user.tenant_assigned` event (creates Frappe Employee)
- [ ] On user.created:
  - [ ] Create Frappe User: email, first_name, last_name
  - [ ] Set user permissions: User can access only assigned companies
  - [ ] Link press_user_id to Frappe user (custom field or mapping table)
  - [ ] Publish: `user.frappe_user_created`
- [ ] On user.tenant_assigned:
  - [ ] Get tenant's Frappe company_id
  - [ ] Create Frappe Employee: email, company, first_name, last_name
  - [ ] Publish: `user.frappe_employee_created`
- [ ] Idempotency: if Frappe User already exists (by email), link and skip creation
- [ ] Error handling: on Frappe API failure, publish failed event
- [ ] Retry logic: exponential backoff, max 3 retries
- [ ] Frappe API calls: through `IFrappeClient` interface
- [ ] User Permissions: set default permission to created company only
- [ ] Employee metadata: store press_user_id as custom field (or mapping table)
- [ ] Unit tests: User creation, employee creation, tenant assignment
- [ ] Integration tests: Mock Frappe API, link verification

**Story Points:** 13  
**Complexity:** High  
**Risk:** Frappe User/Employee relationship complexity, permission setup  
**Dependencies:** Stories 1.1–1.5, 4.1–4.2, Phase 1–3 complete  
**Owner:** TBD  
**Branch:** `feature/4.3-frappe-user-employee`

---

#### Story 4.4: Implement organization chart retrieval APIs

**Description:**  
Create API endpoints to retrieve organization structure from Frappe. Return hierarchical company, department, employee, and manager relationships.

**Acceptance Criteria:**
- [ ] API endpoint: `GET /api/v1/tenants/{tenant_id}/org-chart` returns hierarchy
- [ ] Response structure:
  - [ ] Company (tenant's company in Frappe)
  - [ ] Departments (all departments in company)
  - [ ] Employees (all employees in company)
  - [ ] Managers (reporting relationships)
- [ ] Response includes: id, name, parent_id (for hierarchy), title/designation
- [ ] Filtering: results scoped to resolved tenant (user cannot query other tenants)
- [ ] Pagination support: `?page=1&pageSize=50`
- [ ] Sorting: by name, by designation, by department
- [ ] Permission filtering: user can only see employees in authorized company
- [ ] Caching: Frappe API results cached (TTL 1 hour)
- [ ] Frappe calls: use `IFrappeClient` to query Company, Department, Employee, Designation
- [ ] Error handling: Frappe unavailable → 503 Service Unavailable
- [ ] Unit tests: Hierarchy structure, pagination, filtering
- [ ] Integration tests: Mock Frappe API responses, permission enforcement
- [ ] Performance: N+1 prevention via batch queries or caching

**Story Points:** 13  
**Complexity:** High  
**Risk:** Performance on large org charts (N+1 queries); Frappe API pagination limits  
**Dependencies:** Stories 4.1–4.3 complete  
**Owner:** TBD  
**Branch:** `feature/4.4-org-chart-api`

---

## PHASE 5: Synchronization & Reconciliation Engine (Weeks 7–8)

### Epic 5: Synchronization & Reconciliation

**Epic Description:**  
Implement robust synchronization engine for identity events across Press, Cognito, and Frappe. Event stream, idempotency, dead-letter handling, and hourly reconciliation.

**Acceptance Criteria (Epic-level):**
- [ ] RabbitMQ event stream configured
- [ ] All event handlers idempotent
- [ ] Scheduled reconciliation job running
- [ ] Operator manual reconciliation API working
- [ ] DLQ monitoring active

---

#### Story 5.1: RabbitMQ/Rebus event stream setup

**Description:**  
Configure RabbitMQ and Rebus framework for identity event publishing and consumption. Set up exchanges, queues, and dead-letter queue.

**Acceptance Criteria:**
- [ ] RabbitMQ infrastructure established (Forge account or managed service)
- [ ] Exchange: `identity.events` (topic exchange, durable)
- [ ] Queues:
  - [ ] `cognito-provisioner` (binds to `user.*`, `tenant.*`)
  - [ ] `frappe-provisioner` (binds to `tenant.*`, `user.tenant_assigned`)
  - [ ] `reconciliation` (binds to `sync.*`)
  - [ ] All queues: durable, dead-letter enabled
- [ ] Dead-letter exchange: `identity.events.dlx`
- [ ] Dead-letter queue: `identity.events.dlq` (1-hour TTL before purge)
- [ ] Rebus configuration:
  - [ ] Transport: RabbitMQ
  - [ ] Serializer: JSON
  - [ ] Correlation ID: propagated through events
  - [ ] Automatic retries: 3 attempts, exponential backoff
- [ ] Publisher: `IEventPublisher` interface
- [ ] Subscribers: Cognito, Frappe, Reconciliation services
- [ ] Error handling: failed messages → DLQ
- [ ] Logging: all publish/subscribe operations logged
- [ ] Unit tests: Message publishing, subscriber registration
- [ ] Integration tests: RabbitMQ messaging (use Docker RabbitMQ for tests)

**Story Points:** 13  
**Complexity:** High  
**Risk:** RabbitMQ downtime (acceptable, outbox pattern handles); message ordering for same aggregate  
**Dependencies:** Stories 1.1–1.5 (outbox foundation)  
**Owner:** TBD  
**Branch:** `feature/5.1-rabbitmq-setup`

---

#### Story 5.2: Idempotency framework implementation

**Description:**  
Implement idempotency store and enforcement. Event handlers check if already processed; skip if processed; prevent duplicate creation.

**Acceptance Criteria:**
- [ ] `idempotency_keys` table with (event_id, handler_name, processed_at)
- [ ] Unique constraint: (event_id, handler_name)
- [ ] `IIdempotencyService` interface:
  - [ ] `IsProcessedAsync(event_id, handler_name)` → bool
  - [ ] `MarkProcessedAsync(event_id, handler_name)` → void
- [ ] Event handlers use decorator or middleware:
  ```csharp
  [IdempotentHandler]
  public async Task HandleUserCreatedAsync(UserCreatedEvent evt)
  {
    // Automatically checks IsProcessed, skips if already done
  }
  ```
- [ ] Handler logic is idempotent (safe to retry multiple times):
  - [ ] Check if entity already exists (by business key)
  - [ ] Create if not exists
  - [ ] Update if exists
- [ ] Idempotency key: `event_id` (globally unique per event)
- [ ] Handler name: `{service}.{handler_class}` for grouping
- [ ] Processed timestamp: captured at handler completion
- [ ] Database performance: index on (event_id, handler_name)
- [ ] Error case: if handler throws exception, do NOT mark processed (allow retry)
- [ ] Unit tests: Idempotency store operations, handler skipping, errors
- [ ] Integration tests: Multiple handler invocations, duplicate prevention

**Story Points:** 8  
**Complexity:** Medium  
**Risk:** None (straightforward pattern)  
**Dependencies:** Stories 1.4–1.5 (outbox, event publishing)  
**Owner:** TBD  
**Branch:** `feature/5.2-idempotency`

---

#### Story 5.3: Scheduled reconciliation job

**Description:**  
Implement hourly scheduled reconciliation job. Detects inconsistencies between Press, Cognito, and Frappe. Publishes reconciliation events.

**Acceptance Criteria:**
- [ ] Scheduled job: `ProvisioningReconciliationService` runs every 60 minutes
- [ ] Check 1: Users in Press but not in Cognito
  - [ ] Query: `SELECT user_id FROM press_users WHERE cognito_sub IS NULL AND status='active'`
  - [ ] Result: list of user IDs missing Cognito provisioning
  - [ ] Action: publish `sync.cognito_sync_needed` event for each
  - [ ] Pagination: max 1000 per run
- [ ] Check 2: Tenants in Press but not in Frappe
  - [ ] Query: `SELECT tenant_id FROM tenants WHERE frappe_company_id IS NULL AND status='active'`
  - [ ] Action: publish `sync.frappe_sync_needed` event
  - [ ] Pagination: max 500 per run
- [ ] Check 3: Consistency check (sample 10 random users)
  - [ ] Verify cognito_sub is valid
  - [ ] Verify Frappe user exists (if applicable)
  - [ ] Log mismatches
- [ ] Job execution:
  - [ ] Runs in isolated transaction
  - [ ] No blocking on locked resources
  - [ ] Completes within 5 minutes (configurable timeout)
  - [ ] Errors logged (non-fatal, job continues)
- [ ] Alerting:
  - [ ] If inconsistencies found: log at WARN level
  - [ ] If >5 inconsistencies: log at ERROR level + send alert (webhook/email)
- [ ] Logging:
  - [ ] Job start: "Reconciliation started"
  - [ ] Check results: "Found X users missing Cognito provisioning"
  - [ ] Job end: "Reconciliation completed in Y ms"
  - [ ] Errors: specific error per check, no secrets logged
- [ ] Database performance:
  - [ ] Queries indexed on status, created_at
  - [ ] Pagination prevents full-table scan
- [ ] Unit tests: Reconciliation logic, alert conditions
- [ ] Integration tests: Job execution, event publishing, error handling

**Story Points:** 13  
**Complexity:** High  
**Risk:** Performance on large datasets; cascading events if many inconsistencies  
**Dependencies:** Stories 1.5, 5.1–5.2 complete  
**Owner:** TBD  
**Branch:** `feature/5.3-scheduled-reconciliation`

---

#### Story 5.4: Operator manual reconciliation & replay API

**Description:**  
Provide manual reconciliation endpoint for operator intervention. Dry-run mode allows preview; repair mode makes changes. Replay API for failed events.

**Acceptance Criteria:**
- [ ] API endpoint: `POST /api/v1/admin/reconcile`
- [ ] Request body:
  ```json
  {
    "scope": "users|tenants|all",
    "tenant_id": "optional-guid",
    "dry_run": true,
    "repair": false,
    "max_items": 100
  }
  ```
- [ ] Response:
  ```json
  {
    "summary": {
      "users_checked": 1250,
      "users_missing_cognito": 3,
      "users_missing_frappe": 7,
      "tenants_checked": 45,
      "issues_found": 10
    },
    "issues": [
      {
        "type": "user_missing_cognito",
        "entity_id": "...",
        "last_attempted": "2026-12-23T10:30:00Z",
        "action": "trigger_user.created event"
      }
    ],
    "actions_taken": [] // If repair=true
  }
  ```
- [ ] Dry-run mode: returns report, makes no changes
- [ ] Repair mode: takes actions + returns results
- [ ] Actions:
  - [ ] Publish sync events for missing entities
  - [ ] Trigger idempotent event handlers
- [ ] API endpoint: `POST /api/v1/admin/replay-event`
- [ ] Request body:
  ```json
  {
    "event_id": "guid",
    "handlers": ["cognito", "frappe"],
    "dry_run": true
  }
  ```
- [ ] Response: results per handler (success/fail, idempotency check)
- [ ] Replay safety: idempotency keys prevent duplicate creation
- [ ] Authorization: requires `admin.reconcile` permission
- [ ] Audit logging: all reconciliation actions logged with operator ID, timestamp, reason
- [ ] Rate limiting: max 1 reconciliation per minute (prevent spam)
- [ ] Unit tests: Reconciliation logic, replay safety, dry-run vs. repair
- [ ] Integration tests: Actual reconciliation scenario, event replay

**Story Points:** 13  
**Complexity:** High  
**Risk:** Operator error (require confirmation, audit log all actions)  
**Dependencies:** Stories 5.1–5.3 complete  
**Owner:** TBD  
**Branch:** `feature/5.4-manual-reconciliation`

---

## PHASE 6: Security, Authorization & Tenant Isolation (Weeks 9–10)

### Epic 6: Security & Authorization

**Epic Description:**  
Implement strict tenant isolation and authorization checks. Composite keys enforce tenant boundaries. Authorization middleware checks permissions per tenant.

---

#### Story 6.1: Tenant context resolution middleware (Core)

(Partial implementation in Phase 3, Story 3.4; expanded here for full coverage)

**Story Points:** 8  
**Complexity:** Medium

---

#### Story 6.2: Authorization policy enforcement

**Description:**  
Implement RBAC with tenant-scoped policies. Users have roles per tenant; API checks role + tenant before allowing operation.

**Story Points:** 13  
**Complexity:** High

---

#### Story 6.3: Composite key enforcement in repositories

**Description:**  
Ensure all tenant-owned entity queries use (tenant_id, entity_id) composite key. Prevent cross-tenant data access.

**Story Points:** 8  
**Complexity:** Medium

---

#### Story 6.4: Cross-tenant data leakage prevention

**Description:**  
Security testing: verify no cross-tenant data visible through any API, report, or query.

**Story Points:** 13  
**Complexity:** High

---

## PHASE 7: Audit, Testing & Documentation (Weeks 11–12)

### Epic 7: Audit & Observability

**Story Points (Epic):** 21  
(Stories: Audit logging, tracing, alerting, monitoring)

---

### Epic 8: Organization Chart Print Integration

**Story Points (Epic):** 21  
(Stories: API, visualization, permission enforcement)

---

### Epic 9: End-to-End Testing

**Story Points (Epic):** 34  
(Stories: Integration tests, security tests, failure scenarios)

---

## Kanban Import Instructions

### For GitHub Project Board Import:

1. **Create Epic issues** in GitHub with label `epic`:
   - `Epic 1: Identity Data Model & Foundation`
   - `Epic 2: User & Tenant Lifecycle`
   - `Epic 3: Cognito Integration`
   - `Epic 4: Frappe HRMS Integration`
   - `Epic 5: Synchronization & Reconciliation`
   - `Epic 6–9: [Other Epics]`

2. **For each story**, create a GitHub Issue with:
   - Title: `#<ISSUE> - Story name`
   - Labels: `epic/<epic-name>`, `phase/<phase>`, `feature`
   - Milestone: `Pervaxis Identity Foundation`
   - Priority field (High, Medium, Low)
   - Estimate field (Fibonacci: 3, 5, 8, 13, 21, ...)
   - Description: Copy from Kanban document

3. **Link dependencies**:
   - Use GitHub "Depends on" link for story dependencies
   - Gate: Story 1.5 must complete before Phase 2 starts
   - Gate: Phase 1 (all stories) must complete before Phase 2+

4. **Board columns** (map to GitHub project):
   - Backlog → Backlog status
   - Ready → Ready to start
   - In Progress → In progress
   - Blocked → Blocked (with blocking issue linked)
   - In Review → In review (PR open)
   - Done → Done (PR merged)

---

**Total Effort Estimate:**
- Phase 1 (Weeks 1–2): 5 stories × avg 7 points = 35 points
- Phase 2 (Weeks 2–3): 3 stories × avg 7 points = 21 points
- Phase 3 (Weeks 3–4): 4 stories × avg 12 points = 48 points
- Phase 4 (Weeks 5–6): 4 stories × avg 12 points = 48 points
- Phase 5 (Weeks 7–8): 4 stories × avg 12 points = 48 points
- Phase 6–9 (Weeks 9–12): ~15 stories = ~120 points
- **Total: ~320 story points (12 weeks, 1–2 engineers)**

