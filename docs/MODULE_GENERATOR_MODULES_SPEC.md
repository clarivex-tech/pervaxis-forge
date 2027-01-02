# Module Generator: modules, dashboard and home tiles (spec)

**Status:** agreed in discussion, not built. Issue #502. The build is a later issue.
**Builds on:** #494, #496, #498, #500 (Module Generator, Intake-style output).
**Visual reference:** [samples/module-flow-preview.html](samples/module-flow-preview.html). Open it in a browser. It is a
mock with in-memory data. The generated UI uses the print's own UI library, so only the layout and flow are binding.

## 1. Rule

Forge is a scaffold. It is not an operator. Forge generates code once and the vertical developer owns it from then on.
Forge stores nothing about modules, does not track which CRUDs exist, and does not sync with what the developer adds or
removes afterwards.

## 2. Goal

Today the generator makes one CRUD at a time with no idea of a module. Developers want:

- One sidebar link per module.
- A dashboard as the landing page of the module.
- A home page of tiles that opens each CRUD, and any other page the developer adds.
- CRUDs generated one at a time, on demand, each independent of the others.

## 3. Form

The Module Generator page keeps its current fields and adds:

| Field | Rule |
| --- | --- |
| Module name (one text box) | PascalCase letters and digits, starting with a letter, for example `Sales` or `Enrollment`. Not a C# keyword. |
| Include module shell (checkbox) | Checked by default. Tick it for the first CRUD of a module. Untick it for later CRUDs so the files the developer edited are not overwritten. |

There is no namespace box. The namespace and folder come from the vertical and the module name.

**Preview.** A read-only panel on the form shows what will be created, updated as the developer types. Nothing is
saved. For vertical `fit`, module `Sales`, entity `Product` it shows: namespace, API route, table name, BFF folder, UI
folder, and the list of files in the ZIP (with the shell files when the checkbox is ticked).

**Validation.** The server rejects a module name that is not a valid identifier, because the name becomes folder names
inside the ZIP and C# namespace parts. A name like `..\x` must never reach a ZIP entry path. Forge does not police typos
beyond that. If a developer types `Enrolment` in one request and `Enrollment` in the next, the code will not build or
route, and the developer fixes it. The preview is there so this is seen before generating.

## 4. Stateless

- No database table, API or dropdown for modules.
- For every request the developer types the module name again. The same name gives the same prefixes.
- A module is tied to one print. CRUDs are generated into the print where the module shell was generated.
- Forge does not know whether a module already exists. The checkbox handles that.

## 5. What is generated

**Derived names** (proposed, exact patterns are settled in the plan):

| Item | Example for module `Sales`, entity `Product` |
| --- | --- |
| Namespace | `Pervaxis.<Vertical>.Domains.Sales` |
| API route | `/api/v1/sales/products` |
| Table | `sales_products` |
| UI route | `/sales/products` |

**Module shell** (UI only, when the checkbox is ticked, generated once):

- Module routes with a lazy route for each child.
- Dashboard page, the landing page. Placeholder numbers and charts with a visible "placeholder" notice. The developer
  replaces them with real metrics. It has a **Go to home** link.
- Home page with a tile for each area, a **Back to dashboard** link and a breadcrumb.
- One small tiles file the developer owns. Each tile has an icon, name, description and a type (CRUD, report,
  component). An optional `group` value is allowed so tiles can be grouped later. Empty groups are hidden.
- A README that says how to add the module's one sidebar link.

The BFF needs no shell.

**CRUD slice** (every request): the same Intake-style BFF and UI slice the generator makes today, with the module
prefix on route, table and namespace, plus:

- A **snippet** to paste: the tile entry for the tiles file and the route line for the module routes. Forge never
  edits the shell, because that would overwrite tiles the developer added.
- The reviewable SQL script, as today. The developer creates the EF migration in the receiving service.

## 6. Navigation

1. The sidebar has one link per module. It opens the dashboard.
2. The dashboard has a **Go to home** link.
3. Home shows the tiles. A CRUD tile opens the CRUD list. Other tiles open whatever page the developer built.
4. The breadcrumb is `Module / Home / CRUD`, with each step back a link.

## 7. Tiles that Forge does not know

The developer may add tiles for reports, components or views. Forge does not track them and nothing needs to sync.

## 8. Out of scope

- Any module table or registry in the Forge database.
- Regenerating or updating code that was already generated.
- Quick Access (frequently used) and Recent Activity. They need usage tracking per user, which is behavior and not
  scaffolding.
- Search over tiles. It adds little with a few tiles and can be added by a developer later.
- Real dashboard metrics. The dashboard is a placeholder.
- Generating a CRUD into a different print from the one that holds the module.

## 9. Parked

- **Parent link.** Whether CRUDs in a module belong to one parent record (for example six sections that all belong to one
  person). The owner is analysing this. Until decided, every CRUD in a module is independent and any link is the
  vertical developer's work.
- File upload fields (for example pictures).
- A privacy flag for sensitive fields.

## 10. Open points for the plan

- Exact BFF folder and namespace pattern for a CRUD inside a module.
- Behavior when the module name is left blank. Proposed: same as today (a standalone CRUD, no shell).
- Preview names: computed by a small backend endpoint (one source of truth, proposed) or in the browser (simpler, may
  drift from the backend naming rules).
