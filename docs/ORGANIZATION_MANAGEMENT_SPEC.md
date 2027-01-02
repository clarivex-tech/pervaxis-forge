# Organization Management in the Platform (spec)

**Status:** agreed in discussion, not built. Issue #504. The build is a later issue.
**Follows:** [MODULE_GENERATOR_MODULES_SPEC.md](MODULE_GENERATOR_MODULES_SPEC.md) (#502).

## 1. Goal

Every print (vertical) gets a standard organization structure from day one: locations, departments, teams, designations
and employees. Forge builds it once, in the print template. No vertical builds its own.

Terms used here: **Forge** (also called Press) is the generator platform. A **print** is an app Forge generates, one per
vertical. Each vertical has its own database and its own logins. Nothing is shared between verticals.

## 2. Where it lives and who owns it

| Side | Path in the generated print |
| --- | --- |
| BFF | `Platform/Organization/` |
| UI | `platform/organization/` |

- `Platform/` is Forge-owned horizontal code. Vertical developers work only in `Domains/` and must not edit Platform.
  Because Forge owns it, a fix reaches existing verticals through a Platform upgrade (see the ownership and lifecycle
  policy that ships inside each generated print, `legacy_documents/DeveloperReference/Ownership.md`).
- The template emits it under the same condition as the existing tenancy code (`tenant_ready`), because it depends on
  tenants and tenant users.
- A vertical that needs more fields does not change Platform tables. It adds its own table in `Domains/`, keyed by the
  employee ID (for example an employee profile).
- The tenant is the root organization. There is no separate Organization table. Subsidiaries and divisions are
  Business Units, which are not in v1.

## 3. Entities in v1

Every table has `TenantId`, a unique `code` per tenant, a `status` (`active` or `inactive`), and created and updated
timestamps. Rows are tenant-scoped, not shared across tenants.

| Entity | Purpose | Links |
| --- | --- | --- |
| Location | Physical or operational place (branch, office, site). Has address and time zone. | tenant |
| Department | Sales, Finance, HR and so on. Can nest. | optional parent Department, optional Location |
| Team | A team inside a department. | Department (required) |
| Designation | A job title such as "Sales Manager". It grants no access. Security roles are separate and stay in the existing platform roles. | tenant |
| Employee | A person in the organization. | see below |

**Employee** fields and links:

- Employee number, first and last name, status, joining date, exit date. The service generates the number (`EMP-000001`, counted per tenant) when the employee is created. Nobody types it, and it never changes.
- One Department, one optional Team, one Location, one Designation.
- A manager, which is another Employee.
- An optional user link: the tenant user's Cognito username (their email). It is unique per tenant when set. Not every
  employee signs in, so an employee is never the same record as a login user. The link is validated against the
  existing platform user links when saved.

## 4. Rules

- Every read and write is filtered by the caller's tenant. A reference to a row in another tenant is rejected.
- Codes are unique within a tenant.
- **Archive, do not delete** a record that is referenced. Setting `inactive` is allowed. A hard delete of a referenced
  record is rejected with a clear error.
- The department tree must have no cycles. A department cannot be its own ancestor. Moving a department checks this.
- The tree is stored as a plain `parent_id` and read with a recursive query. No closure table or `ltree` in v1.
- An employee's team must belong to the employee's department.
- A manager must be in the same tenant, must not be the employee, and the manager chain must have no cycle.
- Updates use the same strong `If-Match` ETag (412 on mismatch, 428 when missing) as the generated CRUDs.
- Changes are written to the audit trail the platform already has.
- Input is validated at the boundary. No personal data or request bodies in logs.

## 5. API and authorization

- Routes follow the existing platform style: `api/v1/organization/locations`, `departments`, `teams`, `designations` and `employees`.
- Reading is allowed for any signed-in user of the tenant. Writing needs the tenant admin policy (`AdminOnlyPolicy`, the tenant admin group).
  `PlatformAdminPolicy` is the cross-tenant Clarivex administrator and is not used here.
- Responses use the existing paged result shape.

## 6. Read contract for domains

Domains read organization data through a small, versioned, read-only contract in `Platform/Contracts/V1`, in the same
style as the existing `IDomainQueries`. Examples: look up an employee by username, list departments, get a department
tree. Domains never use the Organization entities directly. That lets Forge change the internals without breaking
verticals.

## 7. UI

- One entry, "Organization", in the platform admin navigation.
- A screen for each of the five entities, using the same list and side drawer layout as the generated CRUDs.
- Departments show as an indented tree or list with the parent shown.
- The employee form picks Department, Team, Location, Designation and manager from the existing records.
- Follows the platform UI rules: standalone components, Signals, HTTP only through the platform API service with a mock
  of the same interface.

## 8. Migration and upgrade

- One new reviewed migration, `AddOrganization`, is appended to the template migration chain, with an updated
  model snapshot.
- Schema changes are additive only. New columns are nullable or have defaults. Nothing is renamed or dropped without a
  migration plan. The existing rule stands: never rewrite or delete applied migrations, and never replace the snapshot
  with a fresh print's starter snapshot.
- Existing verticals receive it in their next Platform upgrade.

## 9. Out of scope for v1

- Business Unit, Group and membership in several teams or departments.
- History with effective dates.
- Using the organization to limit what a user sees (data scoping) or to grant permissions. The design keeps the IDs
  needed so this can be added later.
- Import, export and an org chart view.
- Any sync with an outside HR system.
- Sharing organization data or logins across verticals.

## 10. Decided while building

- Tables are `organization_locations`, `organization_departments`, `organization_teams`, `organization_designations`, `organization_employees` and `organization_counters`. The contract is `IOrganizationQueries`.
- The migration is `20270102000000_AddOrganization`. It has no separate designer file, like the other platform migrations.
- A Platform upgrade of an existing vertical applies the migration through the same reviewed script path as the other platform migrations.
