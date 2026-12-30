# Press-Level User Management – Quick Reference

## Status
✅ **Analysis Complete** | 🔒 **Awaiting Approval** | No Implementation Yet

---

## The Ask

Introduce Press-level organizational management (Departments, Roles, Permissions, Groups) while reusing existing Identity Management (Tenant, User, UserTenantMembership).

---

## Key Findings

### ✅ What We CAN Reuse (Identity Phase 1)
1. **Tenant** – Multi-tenant partition (each Press is a Tenant)
2. **User** – Platform-global users (shared across Presses via memberships)
3. **UserTenantMembership** – User-to-Press assignment (already exists)
4. **Outbox** – Event publishing for organizational changes
5. **ProvisioningAuditLog** – Audit trail

### ❌ What We CANNOT Reuse
- **PlatformRole** – Designed for Forge admin roles (PlatformAdmin, TenantAdmin), not Press operations
  - Solution: Create separate **PressRole** for operational roles (Manager, Supervisor, Operator)

---

## Proposed New Entities (8 Total)

### **Core Organizational Hierarchy**
1. **Department** – Org structure (HR, Finance, Production, etc.)
   - Hierarchical (self-referential parent)
   - Tenant-scoped
   - Soft delete

2. **UserDepartment** – Assigns users to departments
   - N:M relationship
   - Primary department indicator
   - Soft delete

### **Role & Permission System**
3. **PressRole** – Operational roles (Manager, Supervisor, Operator, Viewer)
   - Tenant-scoped
   - Has permissions array (JSONB)
   - Different from PlatformRole

4. **PressPermission** – Granular permissions (users:read, reports:print, etc.)
   - Tenant-scoped
   - Code + DisplayName

5. **RolePermission** – Maps roles to permissions (N:M junction)

### **User Role Assignment**
6. **UserPressRole** – Assigns Press roles to users
   - Optional department scoping
   - Time-limited roles (ExpiresAt)
   - Soft delete

### **Operational Grouping**
7. **PressGroup** – Groups for operational access (Print Operators, Report Reviewers)
   - Tenant-scoped
   - Not hierarchical (unlike departments)
   - Soft delete

8. **UserPressGroup** – Assigns users to groups (N:M)
   - Soft delete

---

## Entity Relationships (Simple View)

```
User
 ├─ UserTenantMembership (← Existing, identity layer)
 │   └─ Tenant (← Existing)
 │
 ├─ UserDepartment (← NEW) → Department (← NEW)
 │
 ├─ UserPressRole (← NEW) → PressRole (← NEW)
 │   └─ Department? (optional scoping)
 │
 └─ UserPressGroup (← NEW) → PressGroup (← NEW)

PressRole → RolePermission → PressPermission
(N:M via junction table)
```

---

## Tenant Isolation

**Every new entity must include `TenantId` foreign key:**
- Department.TenantId
- PressRole.TenantId
- PressPermission.TenantId
- UserDepartment.TenantId
- UserPressRole.TenantId
- PressGroup.TenantId
- UserPressGroup.TenantId

**Plus: Composite unique constraints**
- (TenantId, Name) on departments, roles, groups
- (UserId, TenantId, DepartmentId) on UserDepartment
- (UserId, TenantId, PressRoleId, DepartmentId) on UserPressRole

---

## Authorization Strategy (3 Layers)

### Layer 1: Tenant Isolation (Database)
EF Core query filter auto-applies TenantId filter to all Press queries.

### Layer 2: User-Tenant Membership
Verify user is active member of tenant before accessing any Press resources.

### Layer 3: Permission Verification
Check if user's PressRole(s) include required permission.
Example: User can execute print only if has "print:execute" permission.

### Layer 4: Hierarchical Access
Department hierarchy, group membership checks, role hierarchy (Manager > Supervisor > Operator).

---

## Implementation Sequence (5 Phases)

### Phase 2A: Core Roles & Permissions
- [ ] PressRole + repository + endpoints
- [ ] PressPermission + repository + endpoints
- [ ] RolePermission + repository + endpoints

### Phase 2B: Organizational Structure
- [ ] Department + repository + endpoints
- [ ] UserDepartment + repository + endpoints

### Phase 2C: User Role Assignment
- [ ] UserPressRole + repository + endpoints
- [ ] Support department scoping + time-limited roles

### Phase 2D: Operational Groups
- [ ] PressGroup + repository + endpoints
- [ ] UserPressGroup + repository + endpoints

### Phase 2E: Authorization Enforcement
- [ ] Permission-checking middleware
- [ ] Update existing endpoints with [Authorize(Permission = "...")] attributes
- [ ] Cross-module integration guide

---

## Changes to Existing Code

### ✅ Required: NONE to existing Identity entities
- Tenant, User, UserTenantMembership, PlatformRole, Outbox, ProvisioningAuditLog remain unchanged

### ⚠️ Optional: UserTenantMembership.Metadata
Could store organizational context, but **not recommended** (clean separation better).

### ✅ Database: Single migration
- Tables: departments, press_roles, press_permissions, role_permissions, user_departments, user_press_roles, press_groups, user_press_groups
- Indexes: Unique constraints + FK indexes + composite indexes for queries
- Soft delete: Include DeletedAt on audit-required tables

---

## Example Use Cases

### "Create Manager Role in Finance Dept"
1. Create PressRole: name="Manager", permissions=["users:write", "reports:export"]
2. Assign manager user: UserPressRole(user, manager_role, finance_dept)
3. User can now manage users + export reports in Finance only

### "Assign User to Print Operators Group"
1. Create PressGroup: "Print Operators"
2. Add user: UserPressGroup(user, print_operators_group)
3. Access control: If resource requires group membership, user is in-group

### "Cross-Department Print"
1. User has PrintRole scoped to Production dept (default)
2. User requests print in Finance dept
3. Check: Does user have "print:cross-dept" permission?
4. If yes, allow; if no, deny

---

## Design Principles

✅ **Reusable**: Identity entities (Tenant, User) remain unchanged  
✅ **Simple**: 8 entities, no complex inheritance  
✅ **Maintainable**: Repository + DTO + Endpoint pattern (like Phase 1)  
✅ **Tenant-Isolated**: Every entity has TenantId FK  
✅ **Auditable**: Soft delete where required  
✅ **Extensible**: Metadata fields for future needs  
✅ **Secure**: Three-layer authorization (DB + membership + permissions)

---

## What We Did NOT Do

❌ Modify PlatformRole (keep it Forge-level only)  
❌ Duplicate User entity (reuse existing)  
❌ Add org entities to Tenant (separate tables)  
❌ Over-normalize permissions (use JSON array)  
❌ Create new frameworks/dependencies  
❌ Change UserTenantMembership (reuse as-is)  
❌ Add time-zone support (UTC only for now)  

---

## Files Delivered

1. **PRESS_USER_MANAGEMENT_ARCHITECTURE.md** (11 sections, 500+ lines)
   - Detailed entity specs
   - Relationship diagrams
   - Authorization strategy
   - Implementation sequence
   - Validation checklist

2. **PRESS_USER_MANAGEMENT_SUMMARY.md** (this file)
   - Quick reference
   - Key findings
   - Use cases
   - Approval gate

---

## Next Steps (Awaiting Approval)

If approved:
1. ✅ Create Phase 2A design document with detailed specs
2. ✅ Create GitHub issues for Phase 2A–2E
3. ✅ Begin implementation with PressRole + PressPermission + RolePermission
4. ✅ Follow Phase 1 patterns (repository + DTOs + endpoints)

If rejected/modified:
- Revise architecture based on feedback
- Re-analyze affected entities
- Return to approval gate

---

**Status**: ⏸️ Awaiting approval before proceeding to implementation.

