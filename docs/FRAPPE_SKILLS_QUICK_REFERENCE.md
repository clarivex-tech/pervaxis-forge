# Frappe Specialist Skills – Quick Reference

This is a companion to `FRAPPE_SPECIALIST_ASSESSMENT.md`. **Use this sheet to find the right skill for your task.**

---

## At a Glance: Which Skill to Load?

### I'm Building Something

**Custom DocType:**
```
Load: /frappe-syntax-doctypes → /frappe-impl-controllers → /frappe-testing-unit
Validation: /frappe-errors-controllers
```

**Form UI behavior (cascading fields, filters, buttons):**
```
Load: /frappe-syntax-clientscripts → /frappe-impl-clientscripts
Debug: /frappe-errors-clientscripts
```

**API endpoint:**
```
Load: /frappe-syntax-whitelisted → /frappe-impl-whitelisted → /frappe-core-api
Debug: /frappe-errors-api
```

**Scheduled background job:**
```
Load: /frappe-syntax-scheduler → /frappe-impl-scheduler → /frappe-core-utils
```

**Print format or Email template:**
```
Load: /frappe-syntax-jinja → /frappe-syntax-print → /frappe-impl-jinja
```

**Report or Dashboard:**
```
Load: /frappe-syntax-reports → /frappe-impl-reports
```

**CRM workflow (Lead → Opportunity → Quotation → Sales Order):**
```
Load: /erpnext-selling-crm → /frappe-impl-workflow → /frappe-core-permissions
```

**HR module task (Employee, Attendance, Payroll):**
```
Load: /erpnext-hr-payroll → /frappe-syntax-hooks → /frappe-impl-serverscripts
```

**Accounting (Journal Entry, Sales Invoice, Payment):**
```
Load: /erpnext-accounting → /frappe-core-database → /frappe-core-utils
```

**Stock movement (Stock Entry, Bin, Valuation):**
```
Load: /erpnext-stock → /frappe-core-database
```

**Multi-site, multi-tenant vertical:**
```
Load: /perpaxis-architect → /perpaxis-tenant-isolation → /perpaxis-testing
```

**New vertical with CRM + HRMS:**
```
Load: /perpaxis-architect → /erpnext-selling-crm → /erpnext-hr-payroll → /perpaxis-testing
```

---

### I'm Debugging Something

**API error (401, 403, 404, 500):**
```
Load: /frappe-errors-api → /frappe-core-permissions → /frappe-core-api
```

**Permission/403 error:**
```
Load: /frappe-errors-permissions → /frappe-core-permissions
```

**DocType validation/save failure:**
```
Load: /frappe-errors-controllers → /frappe-syntax-controllers
```

**Client-side error (TypeError, frappe.call failure):**
```
Load: /frappe-errors-clientscripts → /frappe-syntax-clientscripts
```

**Database error (DuplicateEntry, LinkValidation, timeout):**
```
Load: /frappe-errors-database → /frappe-core-database
```

**Hooks not firing, scheduler not running:**
```
Load: /frappe-errors-hooks → /frappe-syntax-hooks → /frappe-agent-debugger
```

**Server Script error:**
```
Load: /frappe-errors-serverscripts → /frappe-syntax-serverscripts
```

**Tenant isolation broken (data leaking between sites):**
```
Load: /perpaxis-tenant-isolation → /frappe-errors-permissions → /perpaxis-debugger
```

**Can't deploy to multi-site (fixtures conflicting):**
```
Load: /perpaxis-testing → /frappe-ops-app-lifecycle
```

---

### I'm Operating Something

**Deploy to production (Nginx, SSL, Supervisor):**
```
Load: /frappe-ops-deployment → /frappe-ops-performance → /frappe-ops-backup
```

**Upgrade v14 → v15 or v15 → v16:**
```
Load: /frappe-ops-upgrades → /frappe-agent-migrator
```

**Set up multi-site on Frappe Press:**
```
Load: /perpaxis-architect → /press-operations → /frappe-ops-cloud
```

**Provision a new vertical:**
```
Load: /press-operations → /frappe-ops-app-lifecycle → /perpaxis-testing
```

**Backup and restore:**
```
Load: /frappe-ops-backup
```

**Performance tuning (slow queries, Redis, Gunicorn):**
```
Load: /frappe-ops-performance → /frappe-core-database
```

**CI/CD setup (GitHub Actions, tests):**
```
Load: /frappe-testing-cicd → /frappe-testing-unit
```

---

## Skill Index by Category

### Syntax (How to Write It)
| Skill | Use When |
|-------|----------|
| `/frappe-syntax-clientscripts` | Writing JS for form events, field manipulation, server calls |
| `/frappe-syntax-controllers` | Writing Python document lifecycle methods |
| `/frappe-syntax-customapp` | Building custom app structure, pyproject.toml, hooks.py |
| `/frappe-syntax-doctypes` | Creating DocType JSON, field types, naming rules |
| `/frappe-syntax-hooks` | Configuring hooks.py, doc events, scheduler, permissions |
| `/frappe-syntax-hooks-events` | Understanding doc event execution order |
| `/frappe-syntax-jinja` | Writing print formats, email templates, portal pages |
| `/frappe-syntax-print` | Creating print formats, PDF generation |
| `/frappe-syntax-query-builder` | Building database queries with frappe.qb |
| `/frappe-syntax-reports` | Creating Query or Script reports |
| `/frappe-syntax-scheduler` | Scheduler events, cron expressions, background jobs |
| `/frappe-syntax-serverscripts` | Writing Server Scripts (validation, API, scheduled) |
| `/frappe-syntax-whitelisted` | Creating @frappe.whitelist() endpoints |

### Core (How It Works Inside)
| Skill | Use When |
|-------|----------|
| `/frappe-core-api` | Building/debugging API integrations (REST, RPC, webhooks) |
| `/frappe-core-cache` | Implementing Redis caching, cache invalidation |
| `/frappe-core-database` | Performing database operations, queries, transactions |
| `/frappe-core-files` | Handling uploads, attachments, S3 storage |
| `/frappe-core-logging` | Implementing logging, error tracking, Sentry |
| `/frappe-core-notifications` | Email, Assignment Rules, Auto Repeat, ToDo |
| `/frappe-core-permissions` | Understanding roles, user permissions, row-level security |
| `/frappe-core-search` | Implementing link search, global search, FTS |
| `/frappe-core-translation` | Implementing i18n, _() / __(), CSV/PO files |
| `/frappe-core-utils` | Using 140+ utility functions (date, number, string, validation) |
| `/frappe-core-workflow` | Understanding Workflow DocType, states, transitions |

### Errors (What Went Wrong)
| Skill | Use When |
|-------|----------|
| `/frappe-errors-api` | Debugging 401/403/404/417/500 errors |
| `/frappe-errors-clientscripts` | Debugging client JS errors, frappe.call failures |
| `/frappe-errors-controllers` | Debugging autoname, validate loops, recursion errors |
| `/frappe-errors-database` | Debugging DuplicateEntry, LinkValidation, deadlocks |
| `/frappe-errors-hooks` | Debugging hooks not firing, scheduler not running |
| `/frappe-errors-permissions` | Debugging 403 PermissionError, has_permission issues |
| `/frappe-errors-serverscripts` | Debugging ImportError, sandbox violations, event failures |

### Implementation (Step-by-Step Guides)
| Skill | Use When |
|-------|----------|
| `/frappe-impl-clientscripts` | Building form features (visibility, filters, calcs, buttons) |
| `/frappe-impl-controllers` | Building document controllers with lifecycle hooks |
| `/frappe-impl-customapp` | Building a custom Frappe app from scratch |
| `/frappe-impl-hooks` | Configuring hooks.py in a custom app |
| `/frappe-impl-integrations` | Building OAuth, webhooks, payment gateways, data import/export |
| `/frappe-impl-jinja` | Building Jinja templates for all contexts |
| `/frappe-impl-reports` | Building Script and Query reports |
| `/frappe-impl-scheduler` | Building scheduled tasks and background jobs |
| `/frappe-impl-serverscripts` | Building Server Scripts via UI |
| `/frappe-impl-ui-components` | Building custom dialogs, list views, pages, realtime |
| `/frappe-impl-website` | Building portal pages, web forms, website routes |
| `/frappe-impl-whitelisted` | Building API endpoints with @frappe.whitelist() |
| `/frappe-impl-workflow` | Building workflows, approval chains, state transitions |
| `/frappe-impl-workspace` | Creating Workspace pages (Desk), shortcuts, cards, charts |

### Operations (Running & Deploying)
| Skill | Use When |
|-------|----------|
| `/frappe-ops-app-lifecycle` | Scaffolding apps, building assets, testing, deploying, publishing |
| `/frappe-ops-backup` | Configuring backups, restore, encryption, disaster recovery |
| `/frappe-ops-bench` | Running bench commands, managing sites, multi-tenancy |
| `/frappe-ops-cloud` | Working with Frappe Cloud/Press API, provisioning |
| `/frappe-ops-deployment` | Deploying to production, Nginx, SSL, Supervisor, Docker |
| `/frappe-ops-frontend-build` | Configuring asset bundling, build.json vs. esbuild |
| `/frappe-ops-performance` | Tuning MariaDB, Redis, Gunicorn, CDN, slow queries |
| `/frappe-ops-upgrades` | Upgrading between major versions v14→v15→v16 |
| `/frappe-ops-email-relay` | Configuring outgoing email via Google Workspace SMTP |

### Agents (Smart Orchestrators)
| Skill | Use When |
|-------|----------|
| `/frappe-agent-architect` | Designing multi-app architectures, cross-app communication |
| `/frappe-agent-debugger` | Systematic debugging via bench console, logs, pdb, profiling |
| `/frappe-agent-interpreter` | Clarifying vague requirements into concrete technical specs |
| `/frappe-agent-migrator` | Planning version upgrades, breaking changes, migration checklist |
| `/frappe-agent-validator` | Reviewing code against best practices before deploy |

### Testing (Quality & CI/CD)
| Skill | Use When |
|-------|----------|
| `/frappe-testing-cicd` | Setting up GitHub Actions, test workflows, linting, security |
| `/frappe-testing-unit` | Writing unit tests, integration tests, test fixtures |

---

## ERPNext Domain Skills

| Skill | Covers |
|-------|--------|
| `/erpnext-accounting` | GL Entry, Journal Entry, Payment Entry, invoices, multi-currency, reports |
| `/erpnext-selling-crm` | Customer, Lead, Opportunity, Quotation, Sales Order, Delivery Note, pricing |
| `/erpnext-buying` | Supplier, Material Request, RFQ, Purchase Order, Purchase Receipt, Invoice |
| `/erpnext-stock` | Item, Warehouse, Stock Entry, Stock Ledger Entry, Bin, valuation, batches |
| `/erpnext-manufacturing` | BOM, Work Order, Job Card, Production Plan, subcontracting |
| `/erpnext-hr-payroll` | Employee, Attendance, Leave, Salary, Payroll Entry, hrms app |
| `/erpnext-projects` | Project, Task, Timesheet, costing |
| `/erpnext-assets` | Asset, depreciation, maintenance |
| `/erpnext-customization` | Custom Field, Client/Server Script, Workflow, Roles, Reports, fixtures |

---

## Perpaxis Custom Skills

| Skill | Purpose |
|-------|---------|
| `/perpaxis-architect` | Design multi-site, multi-app vertical architecture |
| `/perpaxis-tenant-isolation` | Query scoping, data masking, tenant-aware logic |
| `/perpaxis-testing` | Multi-site integration tests, tenant isolation validation |
| `/perpaxis-debugger` | Debugging across multiple sites simultaneously |
| `/press-operations` | Frappe Press API, site provisioning, monitoring, upgrades |
| `/perpaxis-crm-hrms` | CRM ↔ HRMS integration workflows, employee linking |

---

## Common Workflows (Pre-Built Chains)

### "Build a Lead scoring system"
```
/erpnext-selling-crm
  ↓ (understand Lead DocType, fields, lifecycle)
/frappe-impl-controllers
  ↓ (write validation logic, automation)
/frappe-syntax-hooks
  ↓ (hook into Lead save events)
/frappe-impl-whitelisted
  ↓ (expose scoring as API)
/frappe-testing-unit
  ↓ (write tests for scoring logic)
/perpaxis-testing
  ↓ (validate across multi-site)
```

### "Migrate from v14 to v16"
```
/frappe-ops-upgrades
  ↓ (understand breaking changes)
/frappe-agent-migrator
  ↓ (plan migration, checklists)
/frappe-core-api
  ↓ (understand API changes)
/frappe-impl-hooks
  ↓ (update hook syntax if needed)
/frappe-testing-cicd
  ↓ (set up test validation)
/perpaxis-testing
  ↓ (validate multi-site upgrade)
```

### "Set up a new vertical with CRM + HRMS"
```
/perpaxis-architect
  ↓ (plan site layout)
/press-operations
  ↓ (provision site on Frappe Press)
/frappe-ops-app-lifecycle
  ↓ (install CRM + HRMS apps)
/erpnext-selling-crm
  ↓ (understand CRM setup)
/erpnext-hr-payroll
  ↓ (understand HRMS setup)
/perpaxis-tenant-isolation
  ↓ (configure tenant-specific data)
/perpaxis-testing
  ↓ (validate vertical isolation + app integration)
```

---

## Troubleshooting

**"I don't know which skill to load"**
→ Load `/frappe-agent-interpreter`. Describe your task; it will recommend skills.

**"I'm getting a permission error"**
→ Load `/frappe-errors-permissions` first. If multi-site issue, also load `/perpaxis-tenant-isolation`.

**"Something works locally but fails on Press"**
→ Load `/press-operations`. Press has different config/environment.

**"My custom app broke after Frappe upgrade"**
→ Load `/frappe-ops-upgrades`, then load `/frappe-agent-migrator` to identify breaking changes.

**"Tenants are seeing each other's data"**
→ URGENT: Load `/perpaxis-tenant-isolation` immediately. Likely query scoping issue.

**"Tests pass locally but fail in CI/CD"**
→ Load `/frappe-testing-cicd`. Likely environment/fixture issue.

**"I don't understand the ERPNext data model"**
→ Load `/erpnext-*` skill for your domain (e.g., `/erpnext-accounting`). It teaches the mental model.

---

## Skill Load Time

**Fast** (< 5 seconds): Syntax, Core, Errors
**Medium** (5–15 seconds): Implementation, Operations, Testing
**Slow** (15–30 seconds): Agents, Complex chains

**Pro tip:** Load agents first if you're unsure. They route you to specific skills.

---

## Offline Use

All Frappe skills are **local markdown files**. If your Frappe instance is offline:
1. Skills remain available in Kiro
2. Code examples are **still valid** (no network needed)
3. You cannot call the agent to validate against live instances
4. Use validation harness once internet is restored

---

## Giving Feedback

If a skill is:
- **Wrong** – mismatches official docs
- **Outdated** – uses deprecated API
- **Incomplete** – missing a scenario you need
- **Confusing** – unclear examples

→ Open an issue on the upstream repository (Impertio, venetanji, etc.) with details.

For **Perpaxis-specific** issues:
→ Open an issue on this repository (pervaxis-forge).

---

## See Also

- Main assessment: `docs/FRAPPE_SPECIALIST_ASSESSMENT.md`
- Repository comparison: Section 11 of assessment
- Validation strategy: Section 5 of assessment
- Implementation roadmap: Section 6 of assessment

