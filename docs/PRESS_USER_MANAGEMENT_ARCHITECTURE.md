# Press-Level User Management – Architecture & Design Analysis

**Date**: 2026-01-28  
**Status**: Analysis & Design (No Implementation)  
**Scope**: Architecture proposal only. No code changes, migrations, or new frameworks.

---

## Executive Summary

The existing **Identity Management Phase 1** foundation is **reusable and extensible** for Press-level organizational management. With minimal additions to the entity model, we can support Department, Role, Permission, and Group management while maintaining tenant isolation, simplicity, and architectural consistency.

**Key Finding**: The existing `PlatformRole` entity is designed for Forge-level admin roles (PlatformAdmin, TenantAdmin, TenantUser). Press-level operational roles (Manager, Supervisor, Operator) require a **separate organizational role hierarchy** within each tenant.

---

## Part 1: Existing Identity Management Foundation (Phase 1)

### Current Entities & Their Purpose

#### **1. Tenant** (Reusable ✅)
- **Purpose**: Multi-tenant partition (each Press is a Tenant)
- **Key Fields**: `Id`, `Slug`, `Name`, `Status`, `CreatedAt`, `UpdatedAt`, `DeletedAt`
- **Soft Delete**: Yes (QueryFilter)
- **Scope**: Global, top-level container
- **Reuse Strategy**: No changes required. Each tenant (Press) can manage its own organizational structure.

#### **2. User** (Reusable ✅)
- **Purpose**: Platform-global users linked to AWS Cognito
- **Key Fields**: `Id`, `Email`, `FirstName`, `LastName`, `CognitoSub`, `Status`, `CreatedAt`, `UpdatedAt`, `DeletedAt`
- **Soft Delete**: Yes (QueryFilter)
- **Scope**: Platform-wide (not tenant-scoped)
- **Reuse Strategy**: Users are shared across tenants via memberships. No duplication. Same user can belong to multiple Presses.

#### **3. UserTenantMembership** (Reusable ✅)
- **Purpose**: N:M relationship between users and tenants
- **Key Fields**: `Id`, `UserId`, `TenantId`, `RoleId` (FK to PlatformRole), `Status`, `JoinedAt`, `ActivatedBy`, `Metadata`
- **Current RoleId**: Points to `PlatformRole` (currently only Forge-level roles)
- **Composite Unique Index**: (UserId, TenantId) prevents duplicate memberships
- **Reuse Strategy**: **This is the KEY entity for Press membership**. Can be extended via metadata or related to organizational roles (see below).

#### **4. PlatformRole** (Limited Reuse ⚠️)
- **Purpose**: Forge-level administrative roles
- **Current Roles**: PlatformAdmin, TenantAdmin, TenantUser
- **Scope**: Platform-wide + Tenant-scoped (optional TenantId)
- **Limitation**: Designed for access control, not organizational structure
- **Issue**: **Cannot reuse for Press operational roles** (Manager, Supervisor, Operator) because:
  - Permissions field is array of strings (`["tenants:read", ...]`)
  - No hierarchical role concept
  - No link to Press departments or groups
- **Reuse Strategy**: **Do NOT modify**. Create a separate organizational role hierarchy.

#### **5. UserTenantMembership.RoleId (Current)**
- **Current**: Points to PlatformRole
- **Problem**: PlatformRole is Forge-level (platform admin), not Press-level (operational)
- **Solution**: Leave unchanged for now. Add organizational role context via `Metadata` or separate lookup.

#### **6. Outbox** (Reusable ✅)
- **Purpose**: Transactional outbox pattern for event sourcing
- **Composite Key**: (TenantId, EventId)
- **Use**: Publish organizational events (user.assigned_department, role.permission_updated, etc.)
- **Reuse Strategy**: Yes, for publishing Press organizational changes.

#### **7. ProvisioningAuditLog** (Reusable ✅)
- **Purpose**: Audit trail for external system provisioning
- **Scope**: Tenant-scoped (TenantId)
- **Components**: Press, Cognito, Frappe (can extend)
- **Reuse Strategy**: Yes, for auditing organizational changes.

---

## Part 2: Proposed Press-Level Organizational Entities

### New Entities Required

#### **1. PressRole** (NEW)
Organizational roles within a Press (not platform roles).

```
PressRole
├── Id: Guid (PK)
├── TenantId: Guid (FK → Tenant) ← Tenant-scoped
├── Name: string (required, max 50) ← Enum: Manager, Supervisor, Operator, Viewer
├── DisplayName: string (optional) ← User-friendly name
├── Permissions: List<string> (JSONB) ← Press-level permissions (see below)
├── CreatedAt: DateTime
├── UpdatedAt: DateTime (soft delete not needed; roles are reference data)
│
└── Relationships:
    └── Memberships: ICollection<UserPressRole>
    └── Permissions: ICollection<RolePermission>
```

**Rationale**:
- Separate from `PlatformRole` (which is Forge-level admin roles)
- Tenant-scoped (each Press defines its own roles)
- Permissions tied to Press operations, not platform administration
- Soft delete not needed (roles are reference data, not audit-required)

---

#### **2. PressPermission** (NEW)
Granular permissions that Press roles can grant.

```
PressPermission
├── Id: Guid (PK)
├── TenantId: Guid (FK → Tenant) ← Tenant-scoped
├── Code: string (required, unique per tenant, max 100) ← E.g., "users:read", "reports:print"
├── DisplayName: string (required, max 255) ← E.g., "View Users"
├── Description: string (optional, max 500)
├── Category: string (max 50) ← E.g., "Users", "Reports", "Settings"
├── IsActive: bool (default: true)
├── CreatedAt: DateTime
├── UpdatedAt: DateTime
│
└── Relationships:
    └── RolePermissions: ICollection<RolePermission>
```

**Rationale**:
- Defines what can be done in Press operations
- Tenant-scoped (each Press can define custom permissions)
- Not tied to any specific role (reusable across roles)
- Core categories: Users, Reports, Print, Settings, Approvals

**Example Permissions**:
- `users:read`, `users:write`, `users:delete`
- `reports:read`, `reports:export`
- `print:execute`, `print:preview`
- `approvals:approve`, `approvals:reject`

---

#### **3. RolePermission** (NEW - Junction)
Maps Press roles to permissions.

```
RolePermission
├── Id: Guid (PK) [OR composite (RoleId, PermissionId)]
├── PressRoleId: Guid (FK → PressRole)
├── PressPermissionId: Guid (FK → PressPermission)
├── CreatedAt: DateTime
│
└── Relationships:
    └── PressRole → PressRole
    └── PressPermission → PressPermission
```

**Rationale**:
- N:M relationship between roles and permissions
- Allows flexible role definition
- Supports role hierarchy (e.g., Manager inherits Supervisor permissions)

---

#### **4. Department** (NEW)
Organizational departments within a Press.

```
Department
├── Id: Guid (PK)
├── TenantId: Guid (FK → Tenant) ← Tenant-scoped
├── Name: string (required, unique per tenant, max 100) ← E.g., "HR", "Finance", "Production"
├── Code: string (required, unique per tenant, max 50) ← Slug: "hr", "finance", "prod"
├── Description: string (optional, max 500)
├── ParentDepartmentId: Guid? (FK → Department) ← Self-referential for hierarchy
├── IsActive: bool (default: true)
├── CreatedAt: DateTime
├── UpdatedAt: DateTime
├── DeletedAt: DateTime? ← Soft delete for audit compliance
│
└── Relationships:
    ├── Tenant: Tenant
    ├── ParentDepartment: Department?
    ├── SubDepartments: ICollection<Department>
    └── Users: ICollection<UserDepartment>
```

**Rationale**:
- Represents organizational structure
- Hierarchical (self-referential ParentDepartmentId)
- Tenant-scoped (each Press defines its own departments)
- Soft delete for audit trails (compliance requirement)

**Example Departments**:
- HR (top-level)
  - Recruitment (sub)
  - Payroll (sub)
- Finance (top-level)
  - Accounts Payable (sub)
  - Accounts Receivable (sub)
- Production (top-level)

---

#### **5. UserDepartment** (NEW)
Assigns users to departments.

```
UserDepartment
├── Id: Guid (PK)
├── UserId: Guid (FK → User)
├── TenantId: Guid (FK → Tenant) ← Tenant-scoped
├── DepartmentId: Guid (FK → Department)
├── IsPrimary: bool (default: false) ← User's primary department
├── AssignedAt: DateTime
├── AssignedBy: string? (optional, who assigned)
├── RemovedAt: DateTime? ← Soft delete (soft for audit)
│
└── Relationships:
    ├── User: User
    ├── Tenant: Tenant
    └── Department: Department
```

**Rationale**:
- N:M relationship (users can belong to multiple departments)
- Primary department indicator
- Audit trail with soft delete
- Composite unique index: (UserId, TenantId, DepartmentId)

---

#### **6. UserPressRole** (NEW)
Assigns organizational roles to users within a tenant.

```
UserPressRole
├── Id: Guid (PK)
├── UserId: Guid (FK → User)
├── TenantId: Guid (FK → Tenant) ← Tenant-scoped
├── PressRoleId: Guid (FK → PressRole)
├── DepartmentId: Guid? (FK → Department) ← Optional: role scoped to department
├── AssignedAt: DateTime
├── AssignedBy: string? (optional, who assigned)
├── ExpiresAt: DateTime? (optional, time-limited role)
├── RemovedAt: DateTime? ← Soft delete (soft for audit)
│
└── Relationships:
    ├── User: User
    ├── Tenant: Tenant
    ├── PressRole: PressRole
    └── Department: Department?
```

**Rationale**:
- Assigns Press roles to users
- Optional department scoping (Manager role only in Finance dept)
- Time-limited roles (temporary assignments)
- Soft delete for audit compliance
- Composite unique index: (UserId, TenantId, PressRoleId, DepartmentId)

---

#### **7. PressGroup** (NEW)
Groups users for operational assignments and access control.

```
PressGroup
├── Id: Guid (PK)
├── TenantId: Guid (FK → Tenant) ← Tenant-scoped
├── Name: string (required, unique per tenant, max 100) ← E.g., "Print Operators", "Report Reviewers"
├── Code: string (required, unique per tenant, max 50) ← Slug
├── Description: string (optional, max 500)
├── IsActive: bool (default: true)
├── CreatedAt: DateTime
├── UpdatedAt: DateTime
├── DeletedAt: DateTime? ← Soft delete
│
└── Relationships:
    ├── Tenant: Tenant
    ├── Users: ICollection<UserPressGroup>
    └── Permissions: ICollection<GroupPermission>? (optional)
```

**Rationale**:
- Operational grouping (not based on hierarchy like departments)
- Used for specific operational assignments
- Tenant-scoped
- Example: All users in "Print Operators" group get access to print functionality

---

#### **8. UserPressGroup** (NEW - Junction)
Assigns users to Press groups.

```
UserPressGroup
├── Id: Guid (PK)
├── UserId: Guid (FK → User)
├── TenantId: Guid (FK → Tenant)
├── PressGroupId: Guid (FK → PressGroup)
├── JoinedAt: DateTime
├── RemovedAt: DateTime? ← Soft delete
│
└── Relationships:
    ├── User: User
    ├── Tenant: Tenant
    └── PressGroup: PressGroup
```

**Rationale**:
- N:M relationship (users can be in multiple groups)
- Soft delete for audit
- Composite unique index: (UserId, TenantId, PressGroupId)

---

## Part 3: Entity Relationship Diagram

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                       IDENTITY MANAGEMENT (REUSED)                         │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  User (global)                UserTenantMembership              Tenant      │
│    ├─ Id                        ├─ Id                          ├─ Id        │
│    ├─ Email (unique)            ├─ UserId (FK)                ├─ Slug      │
│    ├─ CognitoSub               ├─ TenantId (FK)              ├─ Name      │
│    ├─ FirstName                ├─ RoleId (FK to Platform)    ├─ Status    │
│    ├─ LastName                 ├─ Status                     ├─ Metadata  │
│    └─ Metadata                 └─ Metadata                   └─ DeletedAt │
│       ▲                           │                              ▲         │
│       │                           ├──────────────────────────────┘         │
│       │                           │                                        │
│       └───────────────────────────┘                                        │
│                                                                             │
│  PlatformRole (Forge-level only)                 Outbox (Event Sourcing)   │
│    ├─ Id                                           ├─ TenantId (composite)  │
│    ├─ Name: enum                                   ├─ EventId (composite)   │
│    ├─ TenantId? (optional)                         ├─ EventType             │
│    ├─ Permissions: array                           ├─ Payload (JSONB)       │
│    └─ Not used for Press operations                └─ PublishedAt           │
│                                                                             │
└─────────────────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────────────────┐
│               PRESS-LEVEL ORGANIZATION (NEW ENTITIES)                      │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  Department                        UserDepartment                          │
│    ├─ Id                           ├─ Id                                   │
│    ├─ TenantId (FK)                ├─ UserId (FK)                          │
│    ├─ Name (unique per tenant)     ├─ TenantId (FK)                        │
│    ├─ Code (slug)                  ├─ DepartmentId (FK)                    │
│    ├─ ParentDepartmentId? (self)   ├─ IsPrimary                            │
│    └─ DeletedAt (soft)             ├─ AssignedAt                           │
│       ▲                             └─ RemovedAt (soft)                    │
│       │                                ▲                                   │
│       └────────────────────────────────┘                                   │
│                      (Hierarchy)                                           │
│                                                                             │
│  PressRole                         UserPressRole                           │
│    ├─ Id                           ├─ Id                                   │
│    ├─ TenantId (FK)                ├─ UserId (FK)                          │
│    ├─ Name: enum                   ├─ TenantId (FK)                        │
│    ├─ DisplayName                  ├─ PressRoleId (FK)                     │
│    └─ Permissions: array (JSONB)   ├─ DepartmentId? (FK) ← Optional scoping│
│       │                            ├─ ExpiresAt?                          │
│       │                            └─ RemovedAt (soft)                    │
│       │                                                                    │
│       └────────────────────────────┐                                      │
│                                   │                                      │
│  PressPermission ◄────────────────RolePermission                         │
│    ├─ Id                           ├─ Id                                 │
│    ├─ TenantId (FK)                ├─ PressRoleId (FK)                   │
│    ├─ Code (unique per tenant)     └─ PressPermissionId (FK)             │
│    ├─ DisplayName                                                        │
│    ├─ Category                     PressGroup                            │
│    └─ IsActive                       ├─ Id                              │
│                                      ├─ TenantId (FK)                   │
│                                      ├─ Name (unique per tenant)         │
│                                      ├─ Code (slug)                      │
│                                      └─ DeletedAt (soft)                 │
│                                         ▲                               │
│                                         │                               │
│                                      UserPressGroup ◄─────┐            │
│                                         ├─ UserId (FK)    │            │
│                                         ├─ TenantId (FK)  │            │
│                                         ├─ GroupId (FK)   │            │
│                                         └─ RemovedAt      │            │
│                                                           │            │
│                                 (Users in multiple groups)             │
│                                                                        │
│  All new entities:                                                   │
│  ├─ Tenant-scoped via TenantId (FK)                                 │
│  ├─ Soft delete where audit required                               │
│  ├─ Composite unique indexes for integrity                         │
│  └─ JSONB for Permissions (PostgreSQL)                             │
│                                                                     │
└──────────────────────────────────────────────────────────────────────┘
```

---

## Part 4: Access Control Strategy

### Authorization Layers

#### **Layer 1: Tenant Isolation (Database)**
All Press-level tables must include `TenantId` foreign key:
- `Department.TenantId` → Prevents user in Tenant A accessing Tenant B's departments
- `PressRole.TenantId` → Prevents Tenant A's role being used in Tenant B
- `UserPressRole.TenantId` → Composite key ensures role assignment is tenant-scoped
- `UserPressGroup.TenantId` → Groups are tenant-scoped

**Implementation**: EF Core query filter at DbContext level (apply automatically to all queries).

```csharp
// Example filter (future implementation):
modelBuilder.Entity<PressRole>(e => {
    e.HasQueryFilter(r => r.TenantId == CurrentTenantId); // Auto-applied
});
```

#### **Layer 2: User-Tenant Membership**
Before accessing any Press resources, verify user is a member of the tenant:
- `UserTenantMembership` exists with `UserId`, `TenantId`, `Status = "active"`
- If membership does not exist or is `suspended`/`revoked`, deny access to entire Press

**Implementation**: Middleware or service-level check.

#### **Layer 3: Permission Verification**
For specific operations (e.g., user management, print execution):
- Fetch user's `UserPressRole` entries for current tenant
- Collect permissions from related `PressRole` → `RolePermission` → `PressPermission`
- Validate that required permission is in the set
- Support department scoping: if role is scoped to Finance dept, permission only applies in Finance

**Implementation**: Authorization attribute or service-level helper.

```csharp
// Example (future):
[Authorize(Permission = "users:write")]
public async Task<IActionResult> UpdateUser(Guid userId, UpdateUserRequest request)
{
    // Only succeeds if current user has "users:write" permission in current tenant
}
```

#### **Layer 4: Cross-Resource Access**
Some resources require additional checks:
- **User managing another user**: User must have `users:write` AND higher role than target user
- **User accessing department data**: User's department OR parent departments (hierarchical)
- **User accessing group resources**: User must be in that group OR have `groups:manage` permission

---

## Part 5: Entity Model Changes Required

### Minimal Changes to Existing Identity Foundation

#### ✅ **NO CHANGES** to existing entities:
- `Tenant` (reused as-is)
- `User` (reused as-is)
- `UserTenantMembership` (reused as-is, RoleId remains pointing to PlatformRole)
- `PlatformRole` (Forge-level only, not touched)
- `Outbox` (reused as-is)
- `ProvisioningAuditLog` (reused as-is)

#### ⚠️ **OPTIONAL Enhancement** to `UserTenantMembership`:
Could add optional organizational context via `Metadata` field:
```json
{
  "pressRoleId": "uuid",
  "primaryDepartmentId": "uuid"
}
```
**Rationale**: Avoids foreign key complexity; Press roles linked via metadata lookups.

**Recommendation**: Leave as-is initially. Store organizational role assignments in separate `UserPressRole` table for clean separation of concerns.

---

## Part 6: Implementation Sequence

### Phase 2A: Core Entities (Recommended first batch)

**1. PressRole** (organizational roles)
- Repository, DTOs, 5 REST endpoints (POST, GET, GET/:id, PATCH, DELETE)
- Example roles: Manager, Supervisor, Operator, Viewer

**2. PressPermission** (permissions)
- Repository, DTOs, 5 REST endpoints
- Example permissions: users:read, users:write, reports:export, print:execute

**3. RolePermission** (junction)
- Repository, 3 endpoints (POST to assign, GET to list, DELETE to remove)
- Tie roles to permissions

**Dependencies**: None (depends only on Tenant)

### Phase 2B: Organizational Structure

**4. Department** (organizational hierarchy)
- Repository, DTOs, 5 REST endpoints
- Support parent/child relationships
- Soft delete for audit compliance

**5. UserDepartment** (department membership)
- Repository, DTOs, 5 REST endpoints
- Assign users to departments
- Support primary department

**Dependencies**: Department requires Tenant; UserDepartment requires User + Department

### Phase 2C: User Role Assignment

**6. UserPressRole** (user to role mapping)
- Repository, DTOs, 6+ endpoints
- POST to assign role
- GET to list user's roles or role holders
- PATCH to update (e.g., add department scoping)
- DELETE or POST/:id/revoke to remove
- POST/:id/expire to set time limit

**Dependencies**: UserPressRole requires User + Tenant + PressRole + Department (optional)

### Phase 2D: Operational Grouping

**7. PressGroup** (operational groups)
- Repository, DTOs, 5 REST endpoints

**8. UserPressGroup** (user to group mapping)
- Repository, DTOs, 4 endpoints (POST, GET, DELETE, bulk operations)

**Dependencies**: PressGroup + UserPressGroup require Tenant + User

### Phase 2E: Authorization & Access Control (Separate track)

**9. Update existing endpoints** to enforce Press-level permissions
- Add `[Authorize(Permission = "...")]` attributes
- Implement permission verification service
- Add tenant isolation checks
- Update error handling (401 Unauthorized, 403 Forbidden, 404 Not Found)

**10. Middleware & Security** (separate)
- Tenant context extraction from JWT or header
- Tenant membership verification
- Authorization attribute implementation

---

## Part 7: Database Migration Strategy

### Single Migration: `AddPressUserManagementEntities`

**Tables to create** (in dependency order):
1. `departments` (self-referential, can include NULL parent)
2. `press_roles`
3. `press_permissions`
4. `role_permissions` (junction)
5. `user_departments` (references users + departments)
6. `user_press_roles` (references users + roles + departments)
7. `press_groups`
8. `user_press_groups` (references users + groups)

**Indexes**:
- Unique constraints: (TenantId, Name) on departments, roles, groups
- FK indexes on all TenantId, UserId, DepartmentId, RoleId references
- Composite indexes for common queries: (TenantId, UserId), (TenantId, Status)

**Soft delete**: Include `DeletedAt` column on departments, user_departments, user_press_roles, user_press_groups, press_groups

---

## Part 8: Reusability & Cross-Module Integration

### How Other Press Modules Will Integrate

#### **Example: Print Module**
```csharp
// In PrintController
[Authorize(Permission = "print:execute")]
public async Task<IActionResult> ExecutePrint(PrintJobRequest request)
{
    // User must have "print:execute" permission
    // If permission is scoped to Production dept, only applies there
}

// In PrintService
var userDept = await _userDeptRepository.GetPrimaryDepartmentAsync(userId, tenantId);
if (userDept?.DepartmentId != request.TargetDepartmentId)
{
    // Cross-department access check: does user have "print:cross-dept"?
}
```

#### **Example: Reports Module**
```csharp
// Reports can be scoped to departments
var accessibleReports = await _reportRepository
    .GetByTenantAndDepartmentAsync(tenantId, userDept.DepartmentId);

// Or grouped by user's groups
var groupReports = await _reportRepository.GetByGroupAsync(userGroups);
```

#### **Example: User Management Module**
```csharp
[Authorize(Permission = "users:write")]
public async Task<IActionResult> UpdateUser(Guid userId, UpdateUserRequest request)
{
    // Verify user has role hierarchy to manage target user
    var targetUserRoles = await _userPressRoleRepository.GetByUserAndTenantAsync(userId, tenantId);
    if (!CanManageUser(currentUser, targetUserRoles))
    {
        return Forbid();
    }
}
```

---

## Part 9: Design Principles Applied

### ✅ **Consistency with Forge Conventions**
- Repository pattern (all 8 entities have repository interfaces + implementations)
- Record types for DTOs
- Async/await throughout
- Structured logging
- License headers on all files
- Soft delete with query filters (where audit-required)

### ✅ **Tenant Isolation**
- Every new entity has `TenantId` foreign key
- Composite indexes enforce uniqueness per tenant
- EF Core query filters auto-apply tenant context
- No cross-tenant data visible

### ✅ **Simplicity & Maintainability**
- 8 new entities (not 15+)
- Clear separation: Forge-level (PlatformRole) vs. Press-level (PressRole)
- No new frameworks or abstractions
- No redundant inheritance or decorator patterns
- JSON for permissions (simple, flexible, queryable in PostgreSQL)

### ✅ **Extensibility**
- Metadata fields on User + Membership for future enhancements
- PressPermission.Category allows grouping by functional area
- UserPressRole.ExpiresAt supports temporary assignments
- Department hierarchy supports arbitrary org structures

### ✅ **Auditability**
- Soft delete on audit-required entities
- Outbox/event pattern for organizational changes
- Timestamps (CreatedAt, UpdatedAt, AssignedAt, etc.)
- AssignedBy fields for who made changes

---

## Part 10: Avoided Pitfalls

### ❌ **What We Did NOT Do**

1. **Did not modify PlatformRole**: It's for Forge admin, not Press operations
2. **Did not add org entities to Tenant**: Tenant remains a simple tenant partition
3. **Did not create multiple User copies**: Single User entity shared across all tenants
4. **Did not over-normalize permissions**: Using JSON array in PressRole.Permissions is simpler than separate lookup tables
5. **Did not add authorization attributes**: That's a separate implementation phase
6. **Did not change UserTenantMembership.RoleId**: It still points to PlatformRole; Press roles are separate
7. **Did not create a Permission Hierarchy table**: Press roles hold permission arrays directly (simpler for small permission sets)
8. **Did not add Time-Zone support yet**: UTC timestamps only; regional requirements are future work

---

## Part 11: Validation Checklist (Pre-Implementation)

Before starting Phase 2A, validate:

- [ ] All new entities have TenantId foreign key
- [ ] Composite unique indexes cover (TenantId, Name) or (TenantId, Code)
- [ ] Soft delete entities include DeletedAt and EF query filter
- [ ] Foreign key relationships are correct (no missing FKs)
- [ ] No new frameworks or external dependencies introduced
- [ ] Existing Identity entities are NOT modified
- [ ] Repository interfaces follow existing pattern (Get, List, Create, Update, Delete)
- [ ] DTOs use record types
- [ ] All endpoints grouped under `/api/v1/` with proper tags
- [ ] Authorization requirement on all endpoints
- [ ] License headers on all new files
- [ ] No G# string interpolation errors (C# only)
- [ ] DbContext migration covers all 8 tables in correct dependency order

---

## Summary Table

| Entity | Purpose | Tenant-Scoped | Soft Delete | Status |
|--------|---------|---------------|------------|--------|
| Tenant | Multi-tenant partition | N/A (top-level) | Yes | Existing ✅ |
| User | Platform users (global) | No (via membership) | Yes | Existing ✅ |
| UserTenantMembership | User-tenant mapping | Yes | No | Existing ✅ |
| PlatformRole | Forge admin roles | Optional | No | Existing ✅ |
| Outbox | Event sourcing | Yes | No | Existing ✅ |
| **Department** | Org structure | Yes | Yes | **NEW** |
| **PressRole** | Press operational roles | Yes | No | **NEW** |
| **PressPermission** | Permissions | Yes | No | **NEW** |
| **RolePermission** | Role-permission mapping | Via FK | No | **NEW** |
| **UserDepartment** | User-department assignment | Yes | Yes | **NEW** |
| **UserPressRole** | User-role assignment | Yes | Yes | **NEW** |
| **PressGroup** | Operational groups | Yes | Yes | **NEW** |
| **UserPressGroup** | User-group membership | Yes | Yes | **NEW** |

---

## Conclusion

The existing Identity Management Phase 1 foundation is **robust and reusable**. With 8 new entities and no changes to existing tables, we can support a complete Press-level organizational structure while maintaining architectural consistency, tenant isolation, and simplicity.

**Key Decisions**:
1. ✅ Reuse Tenant, User, UserTenantMembership, Outbox as-is
2. ✅ Create separate Press-level role hierarchy (PressRole) instead of extending PlatformRole
3. ✅ Use JSONB for permissions (simple, flexible)
4. ✅ Soft delete on organizational entities (audit compliance)
5. ✅ 8-entity implementation sequence (Phase 2A → 2E)

**Next Step**: Await approval to proceed with Phase 2A (PressRole, PressPermission, RolePermission).

---

**End of Analysis**
