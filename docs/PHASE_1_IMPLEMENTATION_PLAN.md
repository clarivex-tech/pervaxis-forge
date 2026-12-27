# Phase 1 Implementation Plan – Pervaxis Identity Foundation

**Version:** 1.0  
**Date:** December 23, 2026  
**Status:** Ready for Review & Authorization  
**Scope:** Stories 1.1–1.5 (Identity Data Model & Foundation)  
**Timeline:** Weeks 1–2 (10 business days)  
**Team Size:** 1–2 engineers  
**Effort Estimate:** ~35 story points

---

## Executive Summary

This document provides a detailed implementation plan for Phase 1 of the Pervaxis Identity Foundation. It maps technical tasks to approved Phase 0 stories, defines dependencies, specifies acceptance criteria, and outlines the execution sequence.

**Key Principles:**
- ✅ Follow approved Phase 0 v2.1 architecture (SQS/SNS via Genesis IMessaging)
- ✅ Reuse existing Forge/Genesis infrastructure
- ✅ Implement incrementally with validation gates
- ✅ No code changes without documented rationale
- ✅ All acceptance criteria must pass before story closure

---

## Phase 0 Architecture Baseline (Reference)

### Approved Key Decisions

| Decision | Approved | Reference |
|---|---|---|
| **User Model** | N:M users-to-tenants; 1 active tenant per session | PHASE_0_IDENTITY_FOUNDATION_REVISED.md § 1 |
| **Identity Master** | Press (PostgreSQL) | PHASE_0_IDENTITY_FOUNDATION_REVISED.md § 10 |
| **Authentication** | AWS Cognito (via pre-token Lambda) | FORGE_PRESS_INFRA_V1_SPEC.md |
| **Messaging** | AWS SQS/SNS via Genesis IMessaging | MESSAGING_STRATEGY_CORRECTION.md |
| **Outbox Pattern** | Transactional Outbox + 5-sec publish poll | PHASE_0_IDENTITY_FOUNDATION_REVISED.md § 4.2 |
| **Multi-Tenancy** | Composite keys (tenant_id, entity_id) | FORGE_MULTITENANCY_V1_SPEC.md |
| **Event Types** | 7 categories defined | PHASE_0_IDENTITY_FOUNDATION_REVISED.md § 4.3 |
| **Idempotency** | Per-event-id, per-handler-name | PHASE_0_IDENTITY_FOUNDATION_REVISED.md § 4.4 |
| **Reconciliation** | 3-level framework (auto-retry, hourly, manual) | PHASE_0_IDENTITY_FOUNDATION_REVISED.md § 7 |

### Database Schema (Approved)

```sql
-- Tenants
tenants (
  tenant_id GUID PK,
  slug VARCHAR(50) UNIQUE,
  name VARCHAR(255),
  status (active|suspended|archived),
  frappe_company_id VARCHAR,
  frappe_site_url VARCHAR,
  created_at TIMESTAMP,
  updated_at TIMESTAMP,
  metadata JSON
)

-- Users
press_users (
  user_id GUID PK,
  email VARCHAR UNIQUE,
  first_name VARCHAR,
  last_name VARCHAR,
  cognito_sub GUID,
  status (active|suspended|deleted),
  created_at TIMESTAMP,
  updated_at TIMESTAMP,
  deleted_at TIMESTAMP,
  metadata JSON
)

-- User-Tenant Memberships
user_tenant_memberships (
  id GUID PK,
  user_id GUID FK,
  tenant_id GUID FK,
  role_id GUID FK,
  status (active|suspended|revoked),
  joined_at TIMESTAMP,
  activated_by VARCHAR,
  metadata JSON,
  UNIQUE(user_id, tenant_id)
)

-- Platform Roles
platform_roles (
  role_id GUID PK,
  name VARCHAR (PlatformAdmin|TenantAdmin|TenantUser),
  tenant_id GUID FK nullable,
  permissions JSON array,
  created_at TIMESTAMP
)

-- Outbox
outbox (
  event_id GUID PK,
  event_type VARCHAR,
  aggregate_id GUID,
  payload JSON,
  published_at TIMESTAMP nullable,
  idempotency_key VARCHAR,
  created_at TIMESTAMP
)

-- Idempotency Keys
idempotency_keys (
  event_id GUID FK,
  handler_name VARCHAR,
  processed_at TIMESTAMP,
  UNIQUE(event_id, handler_name)
)

-- Provisioning Audit Log
provisioning_audit_log (
  event_id GUID FK,
  component VARCHAR (Press|Cognito|Frappe),
  status (pending|success|failed),
  error_code VARCHAR,
  error_message VARCHAR,
  retry_count INT,
  timestamp TIMESTAMP,
  duration_ms INT
)
```

---

## Story Breakdown & Technical Tasks

### Story 1.1: Tenant Entity Implementation

**Approved Acceptance Criteria:**
- [ ] `tenants` table with correct schema (tenant_id GUID PK, slug unique, name, status, created_at, updated_at)
- [ ] Tenant created via `POST /api/v1/tenants` endpoint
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
**Dependencies:** None (independent)

#### Task 1.1.1: Create Tenant Entity & EF Core Mapping

**Objective:** Define Tenant domain model and EF Core mapping.

**Technical Details:**
- Create class `Tenant` in `/src/Pervaxis.Forge.Api/Data/Entities/Tenant.cs`
- Inherit from ITenantEntity (optional; for consistency with multitenancy spec)
- Properties: TenantId (GUID), Slug (string), Name (string), Status (enum), FrappeCompanyId (nullable), FrappeSiteUrl (nullable), CreatedAt, UpdatedAt, Metadata (JSON), DeletedAt (soft delete)
- Create value object `TenantSlug` with validation (3–50 chars, lowercase alphanumeric + hyphens)
- Implement slug immutability (property setter private after creation)

**Definition of Done:**
- [ ] `Tenant` class compiles without warnings
- [ ] EF Core mapping configured (via Fluent API or attributes)
- [ ] Primary key is `tenant_id` (GUID)
- [ ] Unique constraint on `slug` column
- [ ] Slug validation works (min/max length, format)
- [ ] `TenantSlug` value object with implicit conversion to/from string
- [ ] Unit tests: Entity construction, slug validation, immutability

**Implementation Sequence:**
1. Define `Tenant` entity class
2. Define `TenantSlug` value object
3. Add EF Core modelBuilder configuration in `ForgeDbContext.OnModelCreating()`
4. Write unit tests for entity behavior
5. Verify no compiler warnings

**Blockers:** None

---

#### Task 1.1.2: Create EF Core Migration (Initial Schema)

**Objective:** Add `tenants` table to PostgreSQL via EF Core migrations.

**Technical Details:**
- Run `dotnet ef migrations add InitializeTenants --context ForgeDbContext --project Perpaxis.Forge.Api`
- Review generated migration file
- Verify migration includes:
  - `tenants` table with GUID PK, slug unique index, name, status, created_at, updated_at, metadata JSONB, deleted_at
  - Proper constraints (NOT NULL on required fields, default values for timestamps)
  - `OnDelete: Cascade` where needed (future FK relationships)
- Apply migration locally: `dotnet ef database update --context ForgeDbContext`
- Verify table exists in PostgreSQL: `\d tenants`

**Definition of Done:**
- [ ] Migration file is generated and reviewed
- [ ] Table created in PostgreSQL without errors
- [ ] `\d tenants` shows all columns with correct types and constraints
- [ ] Slug unique index exists
- [ ] Soft delete filter can be added (deleted_at column exists)
- [ ] Migration can be rolled back and reapplied without data loss

**Implementation Sequence:**
1. Add migration (EF Core scaffolds automatically)
2. Review migration for correctness
3. Apply to local PostgreSQL
4. Verify schema
5. Commit migration files

**Blockers:** None

---

#### Task 1.1.3: Implement Tenant Repository

**Objective:** Create repository for tenant CRUD operations following Forge conventions.

**Technical Details:**
- Create class `TenantRepository : IRepository<Tenant, TenantId>` (or use Forge's standard repository interface)
- Implement methods:
  - `GetAsync(TenantId id)` – retrieves by tenant_id
  - `GetBySlugAsync(string slug)` – retrieves by slug (used for validation)
  - `ListAsync(pagination params)` – returns all active tenants
  - `CreateAsync(Tenant tenant)` – inserts new tenant
  - `UpdateAsync(Tenant tenant)` – updates existing tenant (validate slug immutability)
  - `DeleteAsync(TenantId id)` – soft delete (set deleted_at)
  - `RestoreAsync(TenantId id)` – restore soft-deleted tenant (admin only)
- Implement soft delete filters: exclude `WHERE deleted_at IS NOT NULL` from normal queries
- Use `ILogger<TenantRepository>` for all operations
- Register in DI container: `services.AddScoped<IRepository<Tenant, TenantId>, TenantRepository>()`

**Definition of Done:**
- [ ] Repository implements all methods
- [ ] All queries include soft delete filter (WHERE deleted_at IS NULL)
- [ ] Logging at key operations (create, update, delete, restore)
- [ ] Duplicate slug check on create/update raises validation error (409 Conflict)
- [ ] Unit tests with mocked DbContext
- [ ] Integration tests with PostgreSQL (via test fixture)
- [ ] No N+1 queries (use `.AsNoTracking()` where appropriate)

**Implementation Sequence:**
1. Define repository interface (or use existing)
2. Implement repository class
3. Add DI registration in Program.cs
4. Write comprehensive unit tests (mock DbContext)
5. Write integration tests (PostgreSQL test fixture)
6. Run tests and verify 100% pass

**Blockers:** EF Core test fixture for PostgreSQL

---

#### Task 1.1.4: Implement Tenant API Endpoints

**Objective:** Create REST endpoints for tenant management following Forge conventions.

**Technical Details:**
- Create endpoint group `/api/v1/tenants` (minimal API style)
- **POST /api/v1/tenants** – Create tenant
  - Request: `{ slug, name, ownerEmail, ownerTeam }`
  - Validation: slug format, name non-empty, email valid
  - Response: 201 Created with tenant object + Location header
  - Errors: 400 (validation), 409 (slug conflict)
  - Audit: log created_by from claims/context
- **GET /api/v1/tenants/{tenant_id}** – Retrieve tenant
  - Response: 200 OK with tenant object
  - Error: 404 (not found)
- **PATCH /api/v1/tenants/{tenant_id}** – Update tenant
  - Request: `{ name, status }`
  - Validation: status must be valid enum value
  - Response: 200 OK with updated tenant
  - Error: 404, 400 (invalid status)
  - Audit: log updated_by and change details
- **DELETE /api/v1/tenants/{tenant_id}** – Soft delete (admin only)
  - Response: 204 No Content
  - Error: 404, 403 (insufficient permissions)
- **GET /api/v1/tenants** – List tenants (paginated)
  - Query params: page, pageSize, filter (optional)
  - Response: 200 OK with paged list
  - Soft delete filter applied automatically

**Definition of Done:**
- [ ] All endpoints implemented and routable
- [ ] Request validation with FluentValidator or DataAnnotations
- [ ] Response models (CreateTenantRequest, TenantResponse, etc.)
- [ ] Proper HTTP status codes (201, 204, 400, 404, 409)
- [ ] Audit trail: created_by, updated_by logged
- [ ] Slug immutability: PATCH does not allow slug change (or silently ignores)
- [ ] Integration tests for each endpoint (happy path + error cases)
- [ ] Swagger/OpenAPI documentation auto-generated

**Implementation Sequence:**
1. Create request/response DTOs
2. Create endpoint handlers (map route → handler function)
3. Implement validation
4. Add audit logging
5. Write integration tests (call endpoints, verify responses)
6. Test with Swagger UI

**Blockers:** None

---

#### Task 1.1.5: Unit & Integration Tests for Story 1.1

**Objective:** Comprehensive test coverage for tenant entity and endpoints.

**Unit Tests (60%+ coverage):**
- Tenant entity construction, validation, immutability
- TenantSlug value object validation
- Repository CRUD operations (mocked DbContext)
- Soft delete filtering
- Duplicate slug detection

**Integration Tests (40%+ coverage):**
- End-to-end endpoint testing (POST, GET, PATCH, DELETE)
- Database persistence verification
- Slug uniqueness constraint (try creating duplicate, verify error)
- Soft delete behavior (create, delete, restore)
- Pagination (list endpoint)
- 404 on non-existent tenant

**Test Framework:** xUnit + NSubstitute (mocking)  
**Database Test Fixture:** PostgreSQL test container (Testcontainers.PostgreSQL)

**Definition of Done:**
- [ ] >80% code coverage for Story 1.1 code paths
- [ ] All unit tests pass
- [ ] All integration tests pass
- [ ] No flaky tests (run 3x, all pass)
- [ ] Test output readable (descriptive test names)
- [ ] CI passes (GitHub Actions)

**Implementation Sequence:**
1. Write unit tests first (TDD style)
2. Implement code to pass unit tests
3. Write integration tests
4. Run all tests
5. Measure coverage (goal: >80%)

**Blockers:** Test PostgreSQL container setup

---

#### Task 1.1.6: Documentation & Code Review

**Objective:** Document implementation and prepare for code review.

**Deliverables:**
- Inline code comments (why, not what)
- README.md update (how to create/manage tenants)
- Swagger documentation (auto-generated + manual descriptions)
- Commit messages following Forge convention: `feat(tenants): add tenant CRUD endpoints`

**Code Review Checklist:**
- [ ] Code follows Forge style conventions (from AGENTS.md)
- [ ] No unhandled exceptions
- [ ] All acceptance criteria met
- [ ] Tests pass
- [ ] No compiler warnings
- [ ] No secrets in logs
- [ ] No N+1 queries
- [ ] Soft delete filter applied universally

**Definition of Done:**
- [ ] PR created with clear description
- [ ] Code review completed
- [ ] All feedback addressed
- [ ] Tests pass in CI
- [ ] PR merged to `feature/1.1` branch

**Implementation Sequence:**
1. Add inline comments
2. Update README
3. Create PR
4. Address review feedback
5. Merge

**Blockers:** None

---

### Story 1.2: User Entity Implementation

**Approved Acceptance Criteria:**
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
**Dependencies:** Story 1.1 (should be complete; different entity but similar pattern)

#### Task 1.2.1: Create User Entity & EF Core Mapping

**Technical Details:**
- Create class `PressUser` in `/src/Perpaxis.Forge.Api/Data/Entities/PressUser.cs`
- Properties: UserId (GUID), Email (string), FirstName (string), LastName (string), CognitoSub (nullable GUID), Status (enum: active|suspended|deleted), CreatedAt, UpdatedAt, DeletedAt (soft delete), Metadata (JSON)
- Create value object `UserEmail` with RFC 5322 validation
- Email immutable after creation (or allow change with override audit)

**Definition of Done:**
- [ ] `PressUser` entity class compiles without warnings
- [ ] Email validation in `UserEmail` value object
- [ ] EF Core mapping configured
- [ ] Unique index on email column
- [ ] `cognito_sub` nullable
- [ ] Unit tests for entity and email validation

**Implementation Sequence:**
1. Define `PressUser` entity
2. Define `UserEmail` value object with validation
3. Configure EF Core mapping
4. Write unit tests
5. Verify no compiler warnings

**Blockers:** None

---

#### Task 1.2.2: Create EF Core Migration (Users Table)

**Objective:** Add `press_users` table to PostgreSQL.

**Technical Details:**
- Run `dotnet ef migrations add AddPressUsers --context ForgeDbContext`
- Verify migration includes:
  - `press_users` table with GUID PK, email unique index, name, status, cognito_sub nullable, metadata JSONB, deleted_at
  - Proper constraints
- Apply migration: `dotnet ef database update`
- Verify schema: `\d press_users`

**Definition of Done:**
- [ ] Migration generated and applied
- [ ] Table exists in PostgreSQL with correct schema
- [ ] Email unique index exists
- [ ] cognito_sub nullable
- [ ] Migration reversible

**Implementation Sequence:**
1. Add migration
2. Review
3. Apply locally
4. Verify schema
5. Commit

**Blockers:** None

---

#### Task 1.2.3: Implement User Repository

**Objective:** Repository for user CRUD operations.

**Technical Details:**
- Create `UserRepository : IRepository<PressUser, UserId>`
- Methods:
  - `GetAsync(UserId id)`
  - `GetByEmailAsync(string email)` – for validation
  - `ListAsync(pagination)`
  - `CreateAsync(PressUser user)`
  - `UpdateAsync(PressUser user)` – prevent email change (or audit it)
  - `DeleteAsync(UserId id)` – soft delete
  - `RestoreAsync(UserId id)` – restore
- Soft delete filters
- Logging
- DI registration

**Definition of Done:**
- [ ] Repository implements all methods
- [ ] Soft delete filter on all queries
- [ ] Email uniqueness validation (409 on duplicate)
- [ ] Logging on key operations
- [ ] Unit tests (mocked DbContext)
- [ ] Integration tests (PostgreSQL)
- [ ] No N+1 queries

**Implementation Sequence:**
1. Define repository
2. Implement methods
3. Add DI registration
4. Write comprehensive tests

**Blockers:** None

---

#### Task 1.2.4: Implement User API Endpoints

**Objective:** REST endpoints for user management.

**Technical Details:**
- **POST /api/v1/users** – Create user
  - Request: `{ email, firstName, lastName }`
  - Response: 201 Created with user object (without cognito_sub yet)
  - Errors: 400 (validation), 409 (email conflict)
  - Audit: created_by
- **GET /api/v1/users/{user_id}** – Retrieve user
  - Response: 200 OK
  - Error: 404
- **PATCH /api/v1/users/{user_id}** – Update user
  - Request: `{ firstName, lastName, status }`
  - Response: 200 OK
  - Errors: 404, 400 (invalid status)
  - Audit: updated_by, change details
- **DELETE /api/v1/users/{user_id}** – Soft delete
  - Response: 204 No Content
  - Errors: 404, 403
- **GET /api/v1/users** – List users (paginated, admin only)
  - Response: 200 OK with paged list

**Definition of Done:**
- [ ] All endpoints implemented
- [ ] Email validation and uniqueness
- [ ] Proper HTTP status codes
- [ ] Audit logging
- [ ] Email immutability (cannot change after creation)
- [ ] Integration tests for all endpoints
- [ ] Swagger docs

**Implementation Sequence:**
1. Create DTOs
2. Implement endpoints
3. Add validation
4. Add audit logging
5. Write tests

**Blockers:** None

---

#### Task 1.2.5–1.2.6: Tests & Documentation (Similar to 1.1.5–1.1.6)

**Definition of Done:**
- [ ] >80% code coverage
- [ ] All tests pass
- [ ] Code review completed
- [ ] PR merged

**Blockers:** None

---

### Story 1.3: User-Tenant Membership (N:M) Implementation

**Approved Acceptance Criteria:**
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
**Dependencies:** Stories 1.1–1.2 (Tenant and User entities must exist)

#### Task 1.3.1: Create Membership Entities & EF Core Mapping

**Technical Details:**
- Create `UserTenantMembership` entity
  - Properties: Id (GUID), UserId (FK), TenantId (FK), RoleId (FK), Status (enum), JoinedAt, ActivatedBy (nullable), Metadata (JSON)
  - Navigation properties: User, Tenant, Role
- Create `PlatformRole` entity
  - Properties: RoleId (GUID), Name (string: PlatformAdmin|TenantAdmin|TenantUser), TenantId (nullable FK), Permissions (JSON array of strings)
- Create enum `MembershipStatus` (active, suspended, revoked)
- Create enum `PermissionType` (users.create, users.read, tenants.admin, ...)
- EF Core mapping:
  - Composite unique index: (UserId, TenantId)
  - Foreign keys to User, Tenant, Role with appropriate OnDelete behavior
  - Navigation properties configured

**Definition of Done:**
- [ ] Both entities compile without warnings
- [ ] EF Core mapping configured
- [ ] Composite unique constraint configured
- [ ] Navigation properties work
- [ ] Unit tests for entity relationships

**Implementation Sequence:**
1. Define entities
2. Define enums
3. Configure EF Core mapping
4. Write unit tests
5. Verify no warnings

**Blockers:** None

---

#### Task 1.3.2: Create EF Core Migrations (Roles & Memberships)

**Technical Details:**
- Run `dotnet ef migrations add AddRolesAndMemberships --context ForgeDbContext`
- Verify migration includes:
  - `platform_roles` table with GUID PK, name, tenant_id FK nullable, permissions JSONB, created_at
  - `user_tenant_memberships` table with composite PK/FK, status, timestamps
  - Unique index (user_id, tenant_id)
- Seed default roles in migration (Up method):
  ```
  INSERT INTO platform_roles (role_id, name, tenant_id, permissions, created_at) VALUES
  ('...', 'PlatformAdmin', NULL, '["*"]', NOW()),
  ('...', 'TenantAdmin', NULL, '["tenants.admin", "users.create", ...]', NOW()),
  ('...', 'TenantUser', NULL, '["users.read", ...]', NOW())
  ```
- Apply migration: `dotnet ef database update`
- Verify schema and default roles

**Definition of Done:**
- [ ] Migration generated
- [ ] Tables exist in PostgreSQL
- [ ] Default roles seeded
- [ ] Composite unique constraint exists
- [ ] Foreign keys configured
- [ ] Migration reversible

**Implementation Sequence:**
1. Add migration
2. Add seed data (default roles)
3. Review migration
4. Apply locally
5. Verify schema and roles
6. Commit

**Blockers:** None

---

#### Task 1.3.3: Implement Membership Repository

**Objective:** Repository for membership CRUD operations.

**Technical Details:**
- Create `UserTenantMembershipRepository : IRepository<UserTenantMembership, MembershipId>`
- Methods:
  - `GetAsync(MembershipId id)`
  - `GetByUserAndTenantAsync(UserId userId, TenantId tenantId)` – retrieve membership
  - `ListByUserAsync(UserId userId, pagination)` – list all memberships for user
  - `ListByTenantAsync(TenantId tenantId, pagination)` – list members of tenant
  - `CreateAsync(UserTenantMembership membership)` – add user to tenant
  - `UpdateAsync(UserTenantMembership membership)` – update status/role
  - `DeleteAsync(MembershipId id)` – revoke membership (or soft delete?)
- Validation: prevent duplicate (UserId, TenantId)
- Logging

**Definition of Done:**
- [ ] Repository implements all methods
- [ ] Duplicate prevention (409 on duplicate assignment)
- [ ] All queries include necessary includes (User, Tenant, Role)
- [ ] Logging on key operations
- [ ] Unit tests (mocked DbContext)
- [ ] Integration tests (PostgreSQL)

**Implementation Sequence:**
1. Define repository
2. Implement methods
3. Add DI registration
4. Write comprehensive tests

**Blockers:** None

---

#### Task 1.3.4: Implement Membership API Endpoints

**Objective:** REST endpoints for membership management.

**Technical Details:**
- **POST /api/v1/users/{user_id}/tenants** – Assign user to tenant
  - Request: `{ tenantId, roleId }`
  - Response: 201 Created with membership
  - Errors: 400 (validation), 404 (user/tenant/role not found), 409 (duplicate assignment)
  - Audit: activated_by
- **GET /api/v1/users/{user_id}/tenants** – List user's tenants
  - Response: 200 OK with memberships + tenant/role details
  - Error: 404 (user not found)
- **GET /api/v1/users/{user_id}/tenants/{tenant_id}** – Get specific membership
  - Response: 200 OK
  - Errors: 404
- **PATCH /api/v1/users/{user_id}/tenants/{tenant_id}** – Update membership
  - Request: `{ status, roleId }`
  - Response: 200 OK
  - Errors: 404, 400 (invalid status)
  - Audit: who changed, what changed
- **DELETE /api/v1/users/{user_id}/tenants/{tenant_id}** – Revoke membership
  - Response: 204 No Content
  - Errors: 404, 403 (insufficient permissions)
  - Audit: revoked_by, reason (optional)

**Definition of Done:**
- [ ] All endpoints implemented
- [ ] Proper validation and error codes
- [ ] Audit logging
- [ ] Duplicate prevention
- [ ] Integration tests for all scenarios
- [ ] Swagger docs

**Implementation Sequence:**
1. Create DTOs
2. Implement endpoints
3. Add validation
4. Add audit logging
5. Write tests

**Blockers:** None

---

#### Task 1.3.5–1.3.6: Tests & Documentation

**Definition of Done:**
- [ ] >80% code coverage
- [ ] All tests pass
- [ ] Code review completed
- [ ] PR merged

**Blockers:** None

---

### Story 1.4: Transactional Outbox Pattern Implementation

**Approved Acceptance Criteria:**
- [ ] `outbox` table exists (event_id GUID PK, event_type, aggregate_id, payload JSON, published_at nullable, idempotency_key, created_at)
- [ ] `idempotency_keys` table exists (event_id FK, handler_name, processed_at)
- [ ] Events published atomically in same transaction as entity changes (tenant.created → outbox entry)
- [ ] `EventOutboxPublisher` service runs every 5 seconds
- [ ] Publisher retrieves unpublished events (WHERE published_at IS NULL)
- [ ] Publisher sends events to RabbitMQ (queued in Phase 4) → **CORRECTED: AWS SQS via Genesis IMessaging**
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
**Dependencies:** Stories 1.1–1.3 (need entity changes to generate events)

#### Task 1.4.1: Create Outbox & Idempotency Entities

**Technical Details:**
- Create `OutboxEvent` entity
  - Properties: EventId (GUID PK), EventType (string), AggregateId (GUID), Payload (JSON), PublishedAt (nullable), IdempotencyKey (string), CreatedAt (timestamp)
  - Methods: `MarkAsPublished()`, `MarkAsFailed(error)`
- Create `IdempotencyKey` entity
  - Properties: EventId (GUID FK), HandlerName (string), ProcessedAt (timestamp)
  - Unique: (EventId, HandlerName)
- Create `DeadLetterEvent` entity
  - Properties: EventId (GUID FK), ErrorCode (string), ErrorMessage (string), RetryCount (int), CreatedAt, NextRetryAt
- EF Core mapping:
  - Outbox: indexes on (PublishedAt, EventType, CreatedAt)
  - IdempotencyKey: unique index (EventId, HandlerName)
  - DeadLetterEvent: index on (NextRetryAt) for retry polling

**Definition of Done:**
- [ ] All entities compile without warnings
- [ ] EF Core mapping configured with indexes
- [ ] Relationships configured
- [ ] Unit tests for entity methods

**Implementation Sequence:**
1. Define entities
2. Configure EF Core mapping with indexes
3. Write unit tests
4. Verify no warnings

**Blockers:** None

---

#### Task 1.4.2: Create EF Core Migration (Outbox Tables)

**Technical Details:**
- Run `dotnet ef migrations add AddOutboxAndIdempotency --context ForgeDbContext`
- Verify migration includes:
  - `outbox` table with PK, indexes
  - `idempotency_keys` table with unique constraint
  - `dead_letter_events` table
- Apply locally
- Verify schema

**Definition of Done:**
- [ ] Migration generated and applied
- [ ] All tables exist with correct schema
- [ ] Indexes created
- [ ] Unique constraints configured
- [ ] Migration reversible

**Blockers:** None

---

#### Task 1.4.3: Create Event Type Definitions & Serialization

**Objective:** Define event types and ensure proper serialization.

**Technical Details:**
- Create event base class `IntegrationEvent`
  - Properties: EventId (GUID), EventType (string), AggregateId (GUID), CreatedAt (timestamp), Version (int)
- Create specific event classes:
  - `TenantCreatedEvent` (tenant_id, name)
  - `TenantUpdatedEvent` (tenant_id, field, old_value, new_value)
  - `TenantActivatedEvent` (tenant_id)
  - `TenantDeactivatedEvent` (tenant_id, reason)
  - `UserCreatedEvent` (user_id, email, name)
  - `UserUpdatedEvent` (user_id, field, old_value, new_value)
  - `UserActivatedEvent` (user_id, tenant_id)
  - `UserDeactivatedEvent` (user_id, reason)
  - `UserTenantAssignedEvent` (user_id, tenant_id, role_id)
  - `UserTenantRevokedEvent` (user_id, tenant_id)
- JSON serialization (System.Text.Json or Newtonsoft.Json):
  - Custom JsonConverter for event polymorphism (deserialize based on event_type discriminator)
  - Test serialization round-trip

**Definition of Done:**
- [ ] All event classes defined
- [ ] Serialization works (class → JSON → class)
- [ ] Polymorphic deserialization works (JSON → specific event type based on EventType field)
- [ ] Unit tests for serialization/deserialization

**Implementation Sequence:**
1. Define base event class
2. Define specific event classes
3. Create JsonConverter for polymorphic deserialization
4. Write serialization tests

**Blockers:** None

---

#### Task 1.4.4: Implement EventOutboxPublisher Service

**Objective:** Hosted service that polls outbox and publishes events to SQS.

**Technical Details:**
- Create `EventOutboxPublisher : IHostedService`
  - Constructor: inject `ForgeDbContext`, `IMessaging`, `ILogger<EventOutboxPublisher>`
  - `StartAsync()`: initialize timer (5-second interval)
  - `StopAsync()`: dispose timer
  - `PublishUnpublishedEventsAsync()`: main logic
    - Query outbox for unpublished events (batch of 100)
    - For each event:
      - Try to publish via `IMessaging.PublishAsync(eventType, payload)`
      - On success: mark `published_at = NOW()`
      - On failure: increment retry count, exponential backoff (1s, 10s, 100s)
      - After 3 retries: move to `dead_letter_events` table
      - Log all actions (success, failure, retry, DLQ)
    - Commit transaction
- Register as hosted service: `services.AddHostedService<EventOutboxPublisher>()`
- Configuration: polling interval (default 5 sec), retry attempts (default 3), backoff times (default 1s/10s/100s)

**Definition of Done:**
- [ ] Service implements IHostedService
- [ ] Timer-based polling works
- [ ] Events published to IMessaging (SQS)
- [ ] Success/failure logic implemented
- [ ] Exponential backoff correct
- [ ] Dead-letter logic works
- [ ] Logging comprehensive (no secrets)
- [ ] Unit tests (mocked DbContext, IMessaging)
- [ ] Integration tests (real DbContext, mock IMessaging)

**Implementation Sequence:**
1. Create service class
2. Implement timer and publishing logic
3. Add retry logic
4. Add dead-letter handling
5. Add DI registration
6. Write comprehensive tests

**Blockers:** None

---

#### Task 1.4.5: Implement Atomic Event Publishing in Entity Operations

**Objective:** Ensure events are created atomically with entity changes.

**Technical Details:**
- Create helper class `EventPublisher` with methods:
  ```csharp
  public class EventPublisher
  {
      public static void PublishTenantCreated(
          ForgeDbContext dbContext,
          Tenant tenant,
          string createdBy)
      {
          var @event = new TenantCreatedEvent
          {
              EventId = Guid.NewGuid(),
              EventType = "tenant.created",
              AggregateId = tenant.TenantId,
              TenantId = tenant.TenantId,
              Name = tenant.Name,
              CreatedAt = DateTime.UtcNow
          };

          var outboxEvent = new OutboxEvent
          {
              EventId = @event.EventId,
              EventType = @event.EventType,
              AggregateId = @event.AggregateId,
              Payload = JsonSerializer.Serialize(@event),
              IdempotencyKey = $"{@event.EventType}:{@event.AggregateId}",
              CreatedAt = DateTime.UtcNow
          };

          dbContext.Outbox.Add(outboxEvent);
      }
  }
  ```
- Integrate into TenantRepository/UserRepository:
  - After creating entity: `EventPublisher.PublishTenantCreated(dbContext, tenant, userId)`
  - Within same transaction: `await dbContext.SaveChangesAsync()`
  - Event and entity both committed or both rolled back (atomicity)
- Apply to all entity operations (create, update, deactivate, delete)

**Definition of Done:**
- [ ] EventPublisher helper implemented
- [ ] All entity operations call EventPublisher
- [ ] Events created in same transaction as entities
- [ ] Unit tests: verify outbox entry created with entity
- [ ] Integration tests: verify atomicity (rollback if entity save fails)

**Implementation Sequence:**
1. Create EventPublisher helper
2. Integrate into TenantRepository
3. Integrate into UserRepository
4. Integrate into MembershipRepository
5. Write tests for atomicity

**Blockers:** None

---

#### Task 1.4.6: Implement Event Validation & Schema

**Objective:** Validate event payloads and structure.

**Technical Details:**
- Create event validation logic
  - Payload JSON schema validation (or just required field checks)
  - EventType validation (match to known types)
  - AggregateId not null
  - Timestamp in reasonable range (not in future)
- Create `EventValidator` class
  - Validate before publishing
  - Log validation failures (invalid events should not be published)
- Unit tests: valid and invalid events

**Definition of Done:**
- [ ] Event validation logic implemented
- [ ] Payloads validated before publishing
- [ ] Invalid events logged but not published (or moved to DLQ)
- [ ] Unit tests for validation

**Implementation Sequence:**
1. Create EventValidator
2. Integrate into EventOutboxPublisher
3. Write tests

**Blockers:** None

---

#### Task 1.4.7: Database Indexes for Performance

**Objective:** Ensure outbox queries are performant.

**Technical Details:**
- Existing indexes (from migration):
  - (published_at, event_type)
  - (created_at) DESC for time-based queries
- Verify indexes in PostgreSQL: `\d outbox`
- Monitor query performance:
  - Unpublished events query should use index: `EXPLAIN SELECT * FROM outbox WHERE published_at IS NULL`
  - Verify "Index Scan" in plan (not "Seq Scan")

**Definition of Done:**
- [ ] Indexes exist in PostgreSQL
- [ ] Query plans use indexes (not seq scans)
- [ ] No N+1 queries in publisher

**Implementation Sequence:**
1. Verify indexes in migration
2. Apply migration
3. Test query performance
4. Monitor production

**Blockers:** None

---

#### Task 1.4.8–1.4.9: Tests & Documentation

**Unit Tests:**
- Event creation and serialization
- Outbox atomic publishing
- Event validation

**Integration Tests:**
- End-to-end: create entity → verify outbox entry → publisher publishes to SQS
- Atomicity: rollback on save failure
- Retry logic: failed publish, retry, backoff
- Dead-letter: 3 failures → move to DLQ

**Definition of Done:**
- [ ] >80% code coverage
- [ ] All tests pass
- [ ] Code review completed
- [ ] PR merged

**Blockers:** None

---

### Story 1.5: Reconciliation & Audit Framework Implementation

**Approved Acceptance Criteria:**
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
**Dependencies:** Stories 1.1–1.4 (must have entities and events)

#### Task 1.5.1: Create Audit Log Entities

**Technical Details:**
- Create `ProvisioningAuditLog` entity
  - Properties: EventId (GUID FK), Component (enum: Press|Cognito|Frappe), Status (enum: pending|success|failed), ErrorCode (nullable), ErrorMessage (nullable, redacted), RetryCount (int), Timestamp (datetime), DurationMs (long), OperatorNotes (nullable)
  - Methods: `LogSuccess(duration)`, `LogFailure(errorCode, errorMessage, retryCount)`, `AddOperatorNote(note)`
- Create `ReconciliationRun` entity (for status tracking)
  - Properties: RunId (GUID), RunAt (datetime), CompletedAt (nullable), Issues (int), ActionsNeeded (int), Status (enum: running|completed|failed)
- EF Core mapping:
  - Indexes: (component, status, timestamp)
  - Soft delete for audit logs (retention policy)

**Definition of Done:**
- [ ] Entities defined and mapped
- [ ] EF Core configuration includes indexes
- [ ] Unit tests for entity methods

**Blockers:** None

---

#### Task 1.5.2: Create EF Core Migration (Audit Tables)

**Technical Details:**
- Run `dotnet ef migrations add AddAuditAndReconciliation --context ForgeDbContext`
- Verify migration includes:
  - `provisioning_audit_log` table with indexes
  - `reconciliation_runs` table
- Apply locally
- Verify schema

**Definition of Done:**
- [ ] Migration generated and applied
- [ ] Tables exist in PostgreSQL
- [ ] Indexes created
- [ ] Migration reversible

**Blockers:** None

---

#### Task 1.5.3: Implement ProvisioningReconciliationService

**Objective:** Scheduled job that runs hourly to detect inconsistencies.

**Technical Details:**
- Create `ProvisioningReconciliationService : IHostedService`
  - Constructor: inject `ForgeDbContext`, `ILogger<ProvisioningReconciliationService>`
  - `StartAsync()`: initialize timer (1-hour interval, offset to avoid lock contention)
  - `RunReconciliationAsync()`: main logic
    - Create new `ReconciliationRun` record (status: running)
    - **Check 1: Users without Cognito**
      - Query: `SELECT user_id FROM press_users WHERE cognito_sub IS NULL AND status='active' LIMIT 1000`
      - Result: list of user_ids missing Cognito
      - Action: publish `sync.cognito_sync_needed` event for each (via outbox)
      - Log: "Found N users missing Cognito provisioning"
    - **Check 2: Tenants without Frappe**
      - Query: `SELECT tenant_id FROM tenants WHERE frappe_company_id IS NULL AND status='active' LIMIT 500`
      - Result: list of tenant_ids missing Frappe company
      - Action: publish `sync.frappe_sync_needed` event for each (via outbox)
      - Log: "Found N tenants missing Frappe company"
    - **Check 3: Consistency sample (optional, Phase 2+)**
      - Random sample 10 users, verify cognito_sub looks valid
      - Log any anomalies
    - Update `ReconciliationRun` (status: completed, issues count)
    - Alert if issues >5 (send to Slack/email, or just log ERROR level)
    - Logging:
      - Start: "Reconciliation started"
      - Each check: "Check X found Y issues"
      - End: "Reconciliation completed in Z ms"
      - Errors (non-fatal): "Check X failed: {error}" (continue with next check)
  - Register as hosted service with configurable interval
- Configuration options:
  - `Reconciliation:Enabled` (default: true)
  - `Reconciliation:IntervalSeconds` (default: 3600)
  - `Reconciliation:BatchSize` (default: 1000 for users, 500 for tenants)
  - `Reconciliation:AlertThreshold` (default: 5)

**Definition of Done:**
- [ ] Service implements IHostedService
- [ ] Timer-based polling works
- [ ] All 3 checks implemented and working
- [ ] Events published via outbox (atomic)
- [ ] Logging comprehensive
- [ ] Configuration options work
- [ ] Unit tests (mocked DbContext)
- [ ] Integration tests (real DbContext, verify checks)

**Implementation Sequence:**
1. Create service class
2. Implement timer
3. Implement each check separately
4. Add event publishing (via outbox)
5. Add DI registration
6. Write tests

**Blockers:** None

---

#### Task 1.5.4: Implement Manual Reconciliation API

**Objective:** Endpoint for operator to trigger reconciliation manually.

**Technical Details:**
- **GET /api/v1/admin/reconciliation-status** – Last reconciliation summary
  - Response: `{ lastRunAt, completedAt, issuesFound, actionsNeeded, checks: [{ name, status, itemsFound }] }`
  - Error: 403 (insufficient permissions)
- **POST /api/v1/admin/reconcile** – Trigger manual reconciliation (dry-run or repair mode)
  - Request body: `{ scope: "users|tenants|all", tenantId: "optional", dryRun: true, maxItems: 100 }`
  - Response: `{ summary: { usersChecked, usersMissingCognito, tenantsMissingFrappe }, issues: [...], actionsTaken: [...] }`
  - Errors: 400 (validation), 403 (permissions)
  - Logging: audit log entry with operator ID
- **POST /api/v1/admin/replay-event** – Replay a failed event (admin only)
  - Request: `{ eventId, handlers: ["cognito", "frappe"], dryRun: true }`
  - Response: `{ components: { cognito: { status, idempotencyKey }, frappe: { status, idempotencyKey } } }`
  - Errors: 404 (event not found), 403 (permissions)
  - Logging: audit log entry

**Definition of Done:**
- [ ] All endpoints implemented
- [ ] Proper authorization (admin only)
- [ ] Validation and error codes
- [ ] Audit logging
- [ ] Integration tests
- [ ] Swagger docs

**Implementation Sequence:**
1. Create DTOs
2. Implement endpoints
3. Add authorization
4. Add validation
5. Write tests

**Blockers:** None

---

#### Task 1.5.5–1.5.6: Tests, Documentation & Code Review

**Definition of Done:**
- [ ] >80% code coverage
- [ ] All tests pass
- [ ] Code review completed
- [ ] PR merged

**Blockers:** None

---

## Cross-Story Dependencies & Integration Points

### Dependency Graph

```
Story 1.1 (Tenant Entity)
  ↓
Story 1.2 (User Entity)
  ↓
Story 1.3 (Membership)
  ↓ (all three inform)
Story 1.4 (Outbox) ← depends on all above for events
  ↓
Story 1.5 (Reconciliation) ← depends on outbox events

Parallel possible:
- Task 1.1.5 (tests) can run in parallel with 1.2.1
- Task 1.4.1 (entities) can start while 1.3 is finishing
```

### Integration Points

| Point | Implementation |
|---|---|
| **Event Atomicity** | Entity changes + outbox entry in same transaction (1.1–1.3 + 1.4) |
| **Event Publishing** | EventOutboxPublisher calls IMessaging (1.4) |
| **IMessaging Usage** | Genesis IMessaging via SQS/SNS (Phase 5+, but setup in 1.4 for readiness) |
| **Audit Trail** | All entity operations → audit_log entries (1.1–1.3 + 1.5) |
| **Soft Delete** | All repositories exclude deleted_at IS NULL (1.1–1.3, 1.5 for validation) |

---

## Technical Assumptions & Prerequisites

### Existing Forge Infrastructure (Already Available)

- ✅ PostgreSQL database
- ✅ EF Core 10.0+ configured in ForgeDbContext
- ✅ ASP.NET Core Minimal API patterns established
- ✅ Logging (Serilog) configured
- ✅ DI container setup
- ✅ Testing infrastructure (xUnit, NSubstitute)
- ✅ GitHub Actions CI/CD

### New Setup Required (Phase 1 Prep)

- ⚠️ Genesis v4.0.7+ pinned in NuGet (verify in Directory.Packages.props)
- ⚠️ `IMessaging` registered in DI (even though no consumers in Phase 1)
- ⚠️ Testcontainers.PostgreSQL for integration tests
- ⚠️ LocalStack Docker Compose includes SQS/SNS configuration (verify docker-compose.yml)

### Configuration Changes Required

```json
{
  "Forge": {
    "Database": {
      "ConnectionString": "Host=localhost;Database=forge;Username=postgres;Password=..."
    }
  },
  "Messaging": {
    "UseLocalStack": true,
    "LocalStackUrl": "http://localhost:4566",
    "Region": "us-east-1",
    "TopicArn": "arn:aws:sns:us-east-1:000000000000:identity-events",
    "EnableTenantIsolation": true,
    "MessageRetentionPeriod": 345600,
    "VisibilityTimeout": 30
  },
  "Reconciliation": {
    "Enabled": true,
    "IntervalSeconds": 3600,
    "BatchSize": 1000,
    "AlertThreshold": 5
  }
}
```

---

## Implementation Timeline (Weeks 1–2)

### Week 1

**Days 1–2: Foundation (Stories 1.1 & 1.2 Parallel)**
- [ ] Task 1.1.1–1.1.6: Tenant entity, migration, repository, endpoints, tests
- [ ] Task 1.2.1–1.2.6: User entity, migration, repository, endpoints, tests
- Validation: Both stories pass acceptance criteria

**Days 3–4: Membership (Story 1.3)**
- [ ] Task 1.3.1–1.3.6: Membership entity, migration, repository, endpoints, tests
- Validation: Story passes acceptance criteria

**Day 5: Outbox Foundation (Story 1.4, partial)**
- [ ] Task 1.4.1–1.4.5: Outbox entity, migration, event types, publisher, atomic publishing
- In-progress checkpoint: Entities and publisher logic working

### Week 2

**Days 1–2: Outbox Completion (Story 1.4, finish)**
- [ ] Task 1.4.6–1.4.9: Event validation, indexes, tests, documentation
- Validation: Story passes acceptance criteria

**Days 3–4: Reconciliation (Story 1.5)**
- [ ] Task 1.5.1–1.5.6: Audit entities, reconciliation service, manual API, tests
- Validation: Story passes acceptance criteria

**Day 5: Integration & Code Review**
- [ ] All stories merged to `feature/phase-1` branch
- [ ] PR review completed
- [ ] All GitHub Actions checks pass
- [ ] Code coverage >80%

### Checkpoint Gates

- **End of Day 2 Week 1:** Stories 1.1 & 1.2 merged; entities and endpoints working
- **End of Week 1:** Stories 1.1–1.3 merged; N:M memberships working
- **End of Week 2:** All stories merged; Phase 1 complete and tested

---

## Testing Strategy

### Unit Tests (60% effort)

- Entity behavior (validation, state transitions, immutability)
- Repository logic (CRUD, filtering, deduplication)
- Service logic (publisher, reconciliation checks)
- Event serialization and validation
- All tests use mocked DbContext (NSubstitute)
- Target coverage: >80% per story

### Integration Tests (40% effort)

- End-to-end endpoint testing (POST, GET, PATCH, DELETE)
- Database persistence (PostgreSQL via Testcontainers)
- Transaction atomicity (entity + outbox)
- Soft delete filtering
- Event publishing flow (entity → outbox → publisher)
- Recovery scenarios (rollback, retry)
- All tests use real PostgreSQL container
- Target coverage: >80% per story

### Manual Verification (Pre-merge)

- [ ] Run application locally
- [ ] Create tenant via POST /api/v1/tenants
- [ ] Verify in PostgreSQL
- [ ] Create user via POST /api/v1/users
- [ ] Assign user to tenant via POST /api/v1/users/{id}/tenants
- [ ] Check outbox entry created
- [ ] Verify soft delete works
- [ ] Test pagination on list endpoints

---

## Risk Mitigation

| Risk | Probability | Impact | Mitigation |
|---|---|---|---|
| **EF Core migration issues** | Low | High | Test locally first; backup database |
| **Outbox atomicity failure** | Low | High | Explicit transaction tests; rollback scenarios |
| **Index performance** | Low | Medium | EXPLAIN query plans; monitor in tests |
| **Duplicate handling logic** | Medium | Medium | Comprehensive unit tests for deduplication |
| **Event serialization polymorphism** | Medium | Medium | Serialization round-trip tests |
| **Soft delete filter bypass** | Low | High | Query auditing; test for deleted rows in results |

---

## Success Criteria (Phase 1 Complete)

✅ All 5 stories pass acceptance criteria  
✅ All stories merged to feature branch  
✅ >80% code coverage  
✅ All tests pass in CI  
✅ Zero compiler warnings  
✅ Endpoints verified manually  
✅ Database schema matches approved design  
✅ No technical debt introduced  
✅ Documentation complete  
✅ Ready for Phase 2 (User & Tenant Lifecycle)

---

## Questions & Clarifications

**Q: Should we implement Genesis IMessaging registration in Phase 1 even though no consumers until Phase 5?**  
A: Yes. Register in DI container so EventOutboxPublisher can inject it. Configure SQS/SNS endpoint, but actual message sending deferred to Phase 5. This prevents last-minute registration issues.

**Q: Should Story 1.5 (reconciliation) run in Phase 1 or wait until Phase 2+?**  
A: Run in Phase 1. It audits the foundational entities (tenants, users). Reconciliation discovers inconsistencies in Phase 2+ (Cognito/Frappe), but framework should be in place from start.

**Q: Can tasks run in parallel?**  
A: Yes, with constraints:
- 1.1 and 1.2 can run in parallel (independent entities)
- 1.3 must wait for 1.1 and 1.2 (depends on Tenant & User)
- 1.4 can start once 1.1–1.3 entities are defined (needs to reference them)
- 1.5 can start once 1.4 entities are defined

**Q: What if GenesisMes messaging setup fails?**  
A: Fallback to in-memory event queue for Phase 1 (no SQS needed yet). Configure SQS properly in Phase 5 when consumers implemented.

---

## Implementation Readiness Checklist

Before starting implementation, verify:

- [ ] PostgreSQL database is accessible locally
- [ ] EF Core 10.0+ installed
- [ ] Testcontainers.PostgreSQL NuGet package available
- [ ] Genesis v4.0.7+ in Directory.Packages.props (or will be added)
- [ ] LocalStack Docker available (or will configure for Phase 5)
- [ ] CI/CD (GitHub Actions) configured and passing
- [ ] All approval documents reviewed and accepted
- [ ] Team understands approved architecture
- [ ] No architectural questions pending
- [ ] Ready to begin coding

---

## Next Steps

1. **Review this implementation plan** – Provide feedback on sequence, dependencies, task breakdown
2. **Authorize implementation** – Approve technical approach and timeline
3. **Assign tasks** – Distribute to team (can be 1–2 engineers)
4. **Begin Phase 1** – Start with Story 1.1, Day 1

---

**This implementation plan is ready for review and authorization.**

**Expected outcome:** Complete Phase 1 with all 5 stories delivering ~35 story points, >80% test coverage, zero technical debt.

