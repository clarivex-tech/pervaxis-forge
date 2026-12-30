# Press-Level User Management – Final Architecture

**Status**: Final Design (Awaiting Approval)

---

## Revised Entity Model (5 Entities)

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

---

### 2. **PressRole**
```
PressRole
├─ Id: Guid (PK)
├─ TenantId: Guid (FK) ← Tenant-scoped
├─ Name: string (required, unique per tenant)
├─ Permissions: List<string> (JSONB array)
├─ CreatedAt: DateTime
└─ UpdatedAt: DateTime
```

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

---

### 4. **UserPressContext**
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
└─ Composite unique: (UserId, TenantId)
```

**Addresses Point 1**: One primary department and one primary role per user per tenant.  
**Rationale**: Covers all initial Press requirements. Hierarchy or multiple roles can be added later if needed.

---

### 5. **UserPressGroup** (NEW - Minimal Junction Table)
```
UserPressGroup
├─ Id: Guid (PK)
├─ UserId: Guid (FK) ← From User table
├─ TenantId: Guid (FK) ← From Tenant table
├─ PressGroupId: Guid (FK)
├─ JoinedAt: DateTime
└─ DeletedAt: DateTime? (soft delete)
│
└─ Composite unique: (UserId, TenantId, PressGroupId)
```

**Addresses Point 2**: Groups stored as independent mapping table, not JSON.  
**Rationale**: Allows independent querying and management of group membership:
- Get all groups for a user: `WHERE UserId = X AND TenantId = Y`
- Get all users in a group: `WHERE PressGroupId = Z AND TenantId = Y`
- Add user to group: Single INSERT
- Remove user from group: Single DELETE (soft)
- Check group membership: Simple query
- No JSON parsing in service layer

---

## Entity Relationships

```
User (global)
 ├─ UserTenantMembership (existing)
 │   └─ Tenant (existing)
 │
 ├─ UserPressContext (NEW, one per tenant)
 │   ├─ Tenant (via TenantId)
 │   ├─ Department (optional, primary dept)
 │   └─ PressRole (optional, primary role)
 │
 └─ UserPressGroup (NEW, one or more per tenant)
     ├─ Tenant (via TenantId)
     └─ PressGroup

Tenant
 ├─ Department (NEW, flat list)
 ├─ PressRole (NEW, flat list)
 └─ PressGroup (NEW, flat list)
```

---

## Existing Identity Foundation (REUSED, NO CHANGES)

| Entity | Purpose | Status |
|--------|---------|--------|
| Tenant | Multi-tenant partition | ✅ Reused as-is |
| User | Platform-global users | ✅ Reused as-is |
| UserTenantMembership | User-to-tenant mapping | ✅ Reused as-is |
| PlatformRole | Forge admin roles | ✅ Not used |
| Outbox | Event sourcing | ✅ Reused for org events (optional) |

---

## REST Endpoints

### Department (5 endpoints)
- `POST /api/v1/{tenantId}/departments`
- `GET /api/v1/{tenantId}/departments`
- `GET /api/v1/{tenantId}/departments/{id}`
- `PATCH /api/v1/{tenantId}/departments/{id}`
- `DELETE /api/v1/{tenantId}/departments/{id}`

### PressRole (5 endpoints)
- `POST /api/v1/{tenantId}/roles`
- `GET /api/v1/{tenantId}/roles`
- `GET /api/v1/{tenantId}/roles/{id}`
- `PATCH /api/v1/{tenantId}/roles/{id}`
- `DELETE /api/v1/{tenantId}/roles/{id}`

### PressGroup (5 endpoints)
- `POST /api/v1/{tenantId}/groups`
- `GET /api/v1/{tenantId}/groups`
- `GET /api/v1/{tenantId}/groups/{id}`
- `PATCH /api/v1/{tenantId}/groups/{id}`
- `DELETE /api/v1/{tenantId}/groups/{id}`

### UserPressContext (5 endpoints)
- `POST /api/v1/{tenantId}/users/{userId}/context` – Create context
- `GET /api/v1/{tenantId}/users/{userId}/context` – Get context
- `PATCH /api/v1/{tenantId}/users/{userId}/context` – Update dept/role
- `POST /api/v1/{tenantId}/users/{userId}/context/groups` – Get user's groups
- `GET /api/v1/{tenantId}/users/{userId}/groups` – Alternative: list user's groups

### UserPressGroup (3 endpoints)
- `POST /api/v1/{tenantId}/users/{userId}/groups/{groupId}` – Add user to group
- `DELETE /api/v1/{tenantId}/users/{userId}/groups/{groupId}` – Remove user from group
- `GET /api/v1/{tenantId}/groups/{groupId}/users` – List users in group

**Total endpoints**: 23

---

## Authorization (Simple)

### Layer 1: Tenant Isolation
- EF Core query filter: auto-scope all Press entities to TenantId

### Layer 2: User-Tenant Membership
- Verify: `UserTenantMembership(UserId, TenantId, Status = "active")`

### Layer 3: Permission Check
- Get user's context: `UserPressContext(UserId, TenantId)`
- Load role: `PressRole(context.PressRoleId)`
- Check permission: Is required permission in `PressRole.Permissions`?

---

## Database Migration

Create single migration: `AddPressUserManagementEntities`

**Tables** (in order):
1. `departments` (references tenants)
2. `press_roles` (references tenants)
3. `press_groups` (references tenants)
4. `user_press_contexts` (references users + tenants + departments + press_roles)
5. `user_press_groups` (references users + tenants + press_groups)

**Constraints**:
- Unique: (TenantId, Name) on departments, roles, groups
- Unique: (UserId, TenantId) on user_press_contexts
- Unique: (UserId, TenantId, PressGroupId) on user_press_groups
- FK indexes on all foreign keys
- DeletedAt index for soft-delete queries

---

## Implementation Sequence (3 Phases)

### Phase 2A: Foundation
1. Repositories: Department, PressRole, PressGroup, UserPressContext, UserPressGroup
2. DTOs: Create, Update, Response for each entity
3. Endpoints: Department (5), PressRole (5), PressGroup (5), UserPressContext (5), UserPressGroup (3)
4. Single migration: `AddPressUserManagementEntities`

### Phase 2B: Group Membership
1. Endpoints: POST/DELETE for group membership in UserPressGroup
2. Queries: List groups for user, list users in group

### Phase 2C: Authorization
1. Permission-checking service
2. Update existing Press endpoints with permission checks

---

## Entity Count Summary

| Item | Count |
|------|-------|
| **New Entities** | 5 |
| **Existing Entities (Reused)** | 5 |
| **Total Entities** | 10 |
| **New Tables** | 5 |
| **Junction Tables** | 1 (UserPressGroup) |
| **Total REST Endpoints** | 23 |
| **Breaking Changes** | 0 |

---

## Key Decisions

✅ **Point 1 – UserPressContext**: One primary department + one primary role per user per tenant is sufficient for initial requirements. Extensible via Metadata if needed later.

✅ **Point 2 – Group Membership**: UserPressGroup junction table (not JSON) for independent query and management of group membership.

✅ **No role hierarchy**: Each role independent

✅ **No department hierarchy**: Flat list

✅ **No department-scoped permissions**: Roles are tenant-wide

✅ **No middleware**: Permission checks at endpoint level

✅ **No new frameworks**: Follow Forge conventions

---

## Comparison: Simplified (4 entities) vs. Final (5 entities)

| Aspect | Simplified | Final |
|--------|-----------|-------|
| **Entities** | 4 | 5 |
| **Tables** | 4 | 5 |
| **Group Storage** | JSON in Metadata | UserPressGroup table |
| **Group Query Flexibility** | Low (JSON parsing) | High (independent table) |
| **Group Management** | Manual JSON updates | Simple INSERT/DELETE |
| **Implementation Ease** | Simpler | Simple |
| **Maintainability** | Lower | Higher |

**Decision**: UserPressGroup junction table is minimal, necessary for practical group management, and follows Forge conventions (repository pattern).

---

## Approval Checklist

**Confirm:**
1. ✅ One primary department + one primary role per user per tenant (Point 1)?
2. ✅ UserPressGroup junction table for group membership (Point 2)?
3. ✅ 5 entities total (acceptable trade-off for practicality)?
4. ✅ Everything else unchanged?
5. ✅ Ready to proceed with Phase 2A?

---

**End of Final Architecture**
