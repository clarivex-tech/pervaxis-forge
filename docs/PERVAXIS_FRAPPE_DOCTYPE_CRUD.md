# Frappe DocType CRUDA with AI agents

Version 2.1 (2026-12-22). Replaces the draft prompt "PERVAXIS_FRAPPE_DOCTYPE_CRUD.md" v2.0, corrected against the
repositories.

## Where the instructions live

Every generated print carries its own agent instructions, rendered for that print (namespace, paths, the other
print's repository):

| Print | Read first | Frappe skill |
|---|---|---|
| BFF (`<vertical>-bff`, REST API) | `agent/INDEX.md`, `agent/PLAYBOOK.md` | `agent/skills/frappe-doctype-crud.md` |
| UI (`<vertical>-ui`, Angular monolith, PrimeNG) | `agent/INDEX.md`, `agent/PLAYBOOK.md` | `agent/skills/frappe-doctype-crud.md` |

The skills come from the Forge templates (`pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/rest-api/agent/`
and `.../angular-monolith/agent/`); change them there. Prints generated before this version do not have them; copy
them in by PR if needed.

A BFF print generated **without Frappe** gets a skill that tells the agent to stop: it has no `IFrappeClient`.

## How to start a feature

Give the BFF agent, in the BFF repository:

```
Add CRUDA for the Frappe DocType <DocType> as feature <Feature>, entity <Entity>.
Follow agent/INDEX.md and agent/skills/frappe-doctype-crud.md. Stop after the assessment and wait for my OK.
Fields: <list, or "read from the DocType">. Links / child tables: <...>. Submittable: <yes/no>.
Allowed groups per action: read <groups>, create <groups>, update <groups>, delete <groups>.
Business rules: <...>. Environment: <dev/stage/prod>.
```

Then give the UI agent, in the UI repository, the BFF agent's handoff (route/DTO table, ETag rule, docstatus values,
groups per action) and: "Add the <Feature> domain for it. Follow agent/INDEX.md and
agent/skills/frappe-doctype-crud.md. Stop after the assessment and wait for my OK."

Both work on a feature branch and open a PR into `develop`; merging `develop` into `main` deploys.

## Preconditions (the skills check them)

- The BFF print was generated with Frappe (registers `IFrappeClient` from `Pervaxis.Genesis.Integrations.Frappe`).
- The Press Infra Integrations stack is deployed for the environment (Frappe address and secret in SSM). The wizard
  cannot switch it on yet (#371).
- The DocType has a Company field. Tenant isolation is "the tenant's Company from `TenantCompanyLink`, on every
  call"; DocTypes without a Company (for example Customer, Item) need an agreed rule first.

## What changed from v2.0, and why

| v2.0 said | Repositories show | v2.1 |
|---|---|---|
| The UI is Pervaxis Canvas | The UI print uses PrimeNG directly; no `@pervaxis/canvas-*` package | The UI is the UI print |
| Read `COMPONENT_SPECIFICATION.md`, `PERVAXIS_UI_STANDARD.md` | Neither exists in any repository | The UI print's playbook, `DomainPortability.md` |
| Read `AGENTS.md`, `PRINT_BFF_ASSESSMENT.md`, `docs/PRINT_CRUD_SPECIFICATION.md` in the BFF | Those are in `pervaxis-forge`; prints have `agent/` and `.claude/` | The print's own `agent/` files |
| Every print can use the Genesis Frappe client | Only prints generated with Frappe | Precondition, with a stop version of the skill |
| Explicit submit and cancel; read DocType metadata | `IFrappeClient` has get, list, create, update, delete only | Drafts only; submit and cancel are a framework gap; metadata via `DocType` documents or the spec |
| Filter every read by Company | Not every DocType has a Company; the BFF uses one service token, so Frappe's User Permissions do not apply | Precondition; the BFF filter is the only guard |
| Follow Workspace's ETag | Workspace uses a quoted UUID | Same rules (428, 400, 412, 404 first) with an opaque ETag from `modified` |
| Workspace for paging and filtering | Workspace pages only and returns `hasMore`; the client has no total | `page`/`pageSize` → `Offset`/`PageSize` + 1, `hasMore`; allow-listed filters and sort are new |
| Roles PlatformAdmin, TenantAdmin, TenantUser | The BFF has `AdminOnly` and `PlatformAdmin` policies only | Writes use `AdminOnly`; TenantAdmin/TenantUser policies are a Platform change for the owner |
| Frappe environment DEV/TEST/STAGING | Press Infra uses dev/stage/prod | dev/stage/prod |

## Known gaps (framework work, not feature work)

- `IFrappeClient`: no submit or cancel, no metadata call, no total count.
- BFF policies for TenantAdmin and TenantUser.
- Correlation ID in UI messages exists only in prints generated after #424.
- Not yet tried end to end on a real DocType; the first feature built with these skills should update them.
