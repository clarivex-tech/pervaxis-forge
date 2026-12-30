# Press-Level User Management – Simplified Architecture

**Status**: Simplified Design (Analysis & Design Only)

---

## Core Requirement

Manage users, departments, roles, permissions, and groups within each Press (tenant).

---

## Simplified Entity Model (4 Entities)

### 1. **Department**
```
Department
├─ Id: Guid (PK)
├─ TenantId: Guid (FK) ← Tenant-scoped
├─ Name: string (required, unique per tenant)
├─ Code: string (required, unique per tenant, slug)
├─ IsActive: bool (default: true)
├─ CreatedAt: DateTime
├─ UpdatedAt: DateTime
└─ DeletedAt: DateTime? (soft delete)
```
**Purpose**: Organizational departments (HR, Finance, Production).  
**No hierarchy**: Flat list. If hierarchy needed later, add ParentDepartmentId.

---

### 2. **PressRole**
```
PressRole
├─ Id: Guid (PK)
├─ TenantId: Guid (FK) ← Tenant-scoped
├─ Name: string (required, unique per tenant)
├─ Permissions: List<string> (JSONB array) ← E.g., ["users:read", "users:write", "reports:export"]
├─ CreatedAt: DateTime
└─ UpdatedAt: DateTime
```
**Purpose**: Define roles with direct permission lists.  
**Simple**: No hierarchy. Each role is independent.  
**No separate junction table**: Permissions stored as JSON array in role.

---

### 3. **PressGroup**
```
PressGroup
├─ Id: Guid (PK)
├─ TenantId: Guid (FK) ← Tenant-scoped
├─ Name: string (required, unique per tenant)
├─ Code: string (required, unique per tenant, slug)
├─ IsActive: bool (default: true)
├─ CreatedAt: DateTime
├─ UpdatedAt: DateTime
└─ DeletedAt: DateTime? (soft delete)
```
**Purpose**: Operational grouping (Print Operators, Approvers, Reviewers).  
**Simple**: No hierarchy, no permissions. Groups are for operational assignments only.

---

### 4. **UserPressContext** (NEW)
```
UserPressContext
├─ Id: Guid (PK)
├─ UserId: Guid (FK) ← From User table
├─ TenantId: Guid (FK) ← From Tenant table
├─ DepartmentId: Guid? (FK) ← Optional primary department
├─ PressRoleId: Guid? (FK) ← Optional primary role
├─ Metadata: Dictionary<string, object> (JSONB) ← Future extensibility
├─ CreatedAt: DateTime
├─ UpdatedAt: DateTime
└─ DeletedAt: DateTime? (soft delete)
│
├─ Relationships:
│  ├─ User (via UserId)
│  ├─ Tenant (via TenantId)
│  ├─ Department (via DepartmentId, optional)
│  └─ PressRole (via PressRoleId, optional)
│
└─ Composite unique: (UserId, TenantId)
   └─ One context per user per tenant
```
**Purpose**: Single row per user per tenant. Stores primary department + primary role + group memberships.  
**Replaces**: UserDepartment + UserPressRole + UserPressGroup junction complexity.  
**Groups**: Stored as comma-separated IDs or JSON array in Metadata.

---

## Entity Relationships

```
User (global)
 ├─ UserTenantMembership (existing)
 │   └─ Tenant (existing)
 │
 └─ UserPressContext (NEW, one per tenant)
     ├─ Tenant (via TenantId)
     ├─ Department (optional, primary dept)
     └─ PressRole (optional, primary role)

Tenant
 ├─ Department (NEW)
 ├─ PressRole (NEW)
 └─ PressGroup (NEW)
```

---

## Existing Identity Foundation (REUSED, NO CHANGES)

| Entity | Purpose | Status |
|--------|---------|--------|
| Tenant | Multi-tenant partition | ✅ Reused as-is |
| User | Platform-global users | ✅ Reused as-is |
| UserTenantMembership | User-to-tenant mapping | ✅ Reused as-is |
| PlatformRole | Forge admin roles | ✅ Not used (separate from Press roles) |
| Outbox | Event sourcing | ✅ Reused for org events (optional) |

---

## REST Endpoints

### Department
- `POST /api/v1/{tenantId}/departments` – Create
- `GET /api/v1/{tenantId}/departments` – List
- `GET /api/v1/{tenantId}/departments/{id}` – Get
- `PATCH /api/v1/{tenantId}/departments/{id}` – Update
- `DELETE /api/v1/{tenantId}/departments/{id}` – Delete (soft)

### PressRole
- `POST /api/v1/{tenantId}/roles` – Create
- `GET /api/v1/{tenantId}/roles` – List
- `GET /api/v1/{tenantId}/roles/{id}` – Get
- `PATCH /api/v1/{tenantId}/roles/{id}` – Update (including permissions)
- `DELETE /api/v1/{tenantId}/roles/{id}` – Delete

### PressGroup
- `POST /api/v1/{tenantId}/groups` – Create
- `GET /api/v1/{tenantId}/groups` – List
- `GET /api/v1/{tenantId}/groups/{id}` – Get
- `PATCH /api/v1/{tenantId}/groups/{id}` – Update
- `DELETE /api/v1/{tenantId}/groups/{id}` – Delete (soft)

### UserPressContext
- `POST /api/v1/{tenantId}/users/{userId}/context` – Create context for user in tenant
- `GET /api/v1/{tenantId}/users/{userId}/context` – Get user's context
- `PATCH /api/v1/{tenantId}/users/{userId}/context` – Update (dept, role, groups)
- `POST /api/v1/{tenantId}/users/{userId}/context/groups/{groupId}` – Add to group
- `DELETE /api/v1/{tenantId}/users/{userId}/context/groups/{groupId}` – Remove from group

---

## Authorization (Simple)

### Layer 1: Tenant Isolation
- EF Core query filter: auto-scope all Press entities to TenantId
- No cross-tenant data access

### Layer 2: User-Tenant Membership
- Verify: `UserTenantMembership(UserId, TenantId, Status = "active")` exists
- If not: Return 403 Forbidden

### Layer 3: Permission Check
- Get user's context: `UserPressContext(UserId, TenantId)`
- Load role: `PressRole(context.PressRoleId)`
- Check permission: Is required permission in `PressRole.Permissions`?
- If yes: Allow; if no: Return 403 Forbidden

---

## User Group Membership Storage

**Option A: JSON Array in Metadata** (Recommended)
```json
{
  "groupIds": ["uuid1", "uuid2", "uuid3"]
}
```
**Advantage**: Simple, flexible, queryable in PostgreSQL (JSONB `@>` operator)  
**Disadvantage**: Manual JSON parsing in service layer

**Option B: Comma-Separated String**
```
"uuid1,uuid2,uuid3"
```
**Advantage**: Simplest, human-readable  
**Disadvantage**: Less queryable, requires string splitting

**Option C: Separate UserPressGroupMembership Table** (If group operations frequent)
If groups become complex later, add junction table.

**Recommendation**: Use **Option A (JSON Array)** for initial implementation. Scales better.

---

## Database Migration

Create single migration: `AddPressUserManagementEntities`

**Tables** (in order):
1. `departments` (references tenants)
2. `press_roles` (references tenants)
3. `press_groups` (references tenants)
4. `user_press_contexts` (references users + tenants + departments + press_roles)

**Constraints**:
- Unique: (TenantId, Name) on departments, roles, groups
- Unique: (UserId, TenantId) on user_press_contexts
- FK indexes on all foreign keys
- DeletedAt index for soft-delete queries

---

## Implementation Sequence (3 Phases)

### Phase 2A: Foundation (3 entities + UserPressContext)
1. Create repositories: Department, PressRole, PressGroup, UserPressContext
2. Create DTOs: CreateDepartmentRequest, UpdateDepartmentRequest, DepartmentResponse
3. Create DTOs: CreatePressRoleRequest, UpdatePressRoleRequest, PressRoleResponse
4. Create DTOs: CreatePressGroupRequest, UpdatePressGroupRequest, PressGroupResponse
5. Create DTOs: CreateUserPressContextRequest, UpdateUserPressContextRequest, UserPressContextResponse
6. Create endpoints: Department (5), PressRole (5), PressGroup (5), UserPressContext (5)
7. Single migration: `AddPressUserManagementEntities`

### Phase 2B: Group Membership
1. Add endpoints: POST/DELETE for group membership in UserPressContext
2. Update service: Handle group additions/removals
3. Response includes group list in context

### Phase 2C: Authorization
1. Add permission-checking service (simple method)
2. Update existing Press endpoints with [Authorize(Permission = "...")] attributes
3. No middleware needed; authorize at endpoint level

---

## Repositories Required

1. **IDepartmentRepository** / **DepartmentRepository**
   - GetById, GetByTenant, Create, Update, Delete (soft)

2. **IPressRoleRepository** / **PressRoleRepository**
   - GetById, GetByTenant, Create, Update, Delete

3. **IPressGroupRepository** / **PressGroupRepository**
   - GetById, GetByTenant, Create, Update, Delete (soft)

4. **IUserPressContextRepository** / **UserPressContextRepository**
   - GetByUserAndTenant, Create, Update (dept, role, groups)
   - AddToGroup, RemoveFromGroup

---

## Reuse of Existing Identity Foundation

**What stays unchanged:**
- Tenant (multi-tenant partition)
- User (platform-global)
- UserTenantMembership (user-to-tenant mapping)
- PlatformRole (Forge admin only)
- Outbox (optional for org events)

**Why no changes needed:**
- Press roles are separate from PlatformRole
- Authorization via UserPressContext, not PlatformRole
- Tenant isolation via existing TenantId pattern

---

## Key Decisions

✅ **4 entities instead of 8**: Removed unnecessary junction tables  
✅ **No role hierarchy**: Each role independent  
✅ **No department hierarchy**: Flat list of departments  
✅ **No department-scoped permissions**: Roles are tenant-wide  
✅ **Groups in Metadata**: Simpler than separate tables  
✅ **UserPressContext**: Single row per user per tenant (consolidates dept, role, groups)  
✅ **No middleware**: Permission checks at endpoint level  
✅ **No new frameworks**: Follow Forge conventions (repo + DTO + endpoint)

---

## Avoided Complexity

❌ Role hierarchy (Manager > Supervisor > Operator)  
❌ Department hierarchy  
❌ Department-scoped permissions  
❌ Separate RolePermission junction table  
❌ Separate UserDepartment table  
❌ Separate UserPressRole table  
❌ Separate UserPressGroup table  
❌ Permission hierarchy or inheritance  
❌ Middleware-based authorization  
❌ Authorization attributes on every method  
❌ Outbox event publishing (optional for now)

---

## Example Flow

### Create User in Press with Role and Department

```
1. POST /api/v1/{tenantId}/users/{userId}/context
   {
     "departmentId": "hr-dept-id",
     "pressRoleId": "manager-role-id",
     "groupIds": ["approvers-group-id"]
   }

2. Service creates UserPressContext row
   {
     "id": "uuid",
     "userId": "user-id",
     "tenantId": "tenant-id",
     "departmentId": "hr-dept-id",
     "pressRoleId": "manager-role-id",
     "metadata": {
       "groupIds": ["approvers-group-id"]
     }
   }

3. User now has:
   - Membership in tenant (via UserTenantMembership)
   - Department: HR
   - Role: Manager (with permissions from PressRole)
   - Groups: Approvers
```

### Check Permission

```
1. User requests: POST /api/v1/{tenantId}/approve-report

2. Endpoint checks:
   a) Is user member of tenant? (UserTenantMembership)
   b) Get user's context (UserPressContext)
   c) Get user's role (PressRole)
   d) Is "reports:approve" in role.Permissions?
   e) If yes: Proceed; if no: 403 Forbidden
```

---

## Comparison: Before vs. After

| Aspect | Original (8 entities) | Simplified (4 entities) |
|--------|----------------------|------------------------|
| **Entities** | 8 | 4 |
| **Tables** | 8 | 4 |
| **Junctions** | 3 (UserDept, UserRole, UserGroup) | 0 (groups in JSON) |
| **Role Hierarchy** | Yes (Manager > Supervisor > Operator) | No (flat) |
| **Department Hierarchy** | Yes (parent/child) | No (flat) |
| **Dept-Scoped Permissions** | Yes | No |
| **UserPressContext** | No | Yes (consolidates dept+role+groups) |
| **Groups Storage** | Separate table | JSON in metadata |
| **Implementation Time** | ~3 weeks | ~1 week |
| **Maintenance** | Higher | Lower |
| **Extensibility** | Planned | Via metadata |

---

## Next: Approval Required

**Confirm:**
1. ✅ 4 entities sufficient?
2. ✅ No role/department hierarchies?
3. ✅ Groups in Metadata (JSON)?
4. ✅ UserPressContext pattern (consolidate dept+role+groups)?
5. ✅ Simple authorization (no middleware)?
6. ✅ Proceed with Phase 2A?

---

**End of Simplified Architecture**
