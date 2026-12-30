# Frappe Public Skills Catalog

Detailed reference for the four evaluated public Frappe/ERPNext AI agent skill repositories.

---

## 1. Impertio-Studio/Frappe_Claude_Skill_Package ⭐ PRIMARY

**Repository:** https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package  
**Latest Release:** v3.0 (2026-03-21)  
**License:** LGPL v3  
**Maintainer:** OpenAEC Foundation  
**Status:** ✅ Actively maintained

### Key Stats
- **61 skills** organized in 7 categories
- **Coverage:** ~95% of Frappe Framework surface area
- **Versions:** v14, v15, v16
- **Installation:** `cp -r skills/source/* ~/.claude/skills/`

### Category Breakdown

| Category | Count | Purpose |
|----------|-------|---------|
| Syntax | 13 | Code syntax reference (clientscripts, controllers, doctypes, hooks, etc.) |
| Core | 11 | Cross-cutting concerns (API, database, permissions, notifications, etc.) |
| Implementation | 14 | Step-by-step build guides (forms, workflows, reports, integrations) |
| Errors | 7 | Error diagnosis guides (by error type) |
| Operations | 10 | Running & deploying (bench, deployment, upgrades, performance) |
| Agents | 5 | Smart orchestrators (architect, debugger, migrator, validator, interpreter) |
| Testing | 2 | Quality & CI/CD (unit testing, GitHub Actions) |

### Top Skills (Most Useful)

1. **frappe-agent-architect** – Design multi-app Frappe architectures
2. **frappe-errors-*** (7 skills) – Diagnose specific error types
3. **frappe-impl-controllers** – Build document lifecycle logic
4. **frappe-impl-whitelisted** – Create API endpoints
5. **frappe-core-permissions** – Understand permission system
6. **frappe-ops-deployment** – Deploy to production
7. **frappe-ops-upgrades** – Plan version upgrades

### Strengths ✅
- **Most comprehensive** – covers 95% of Frappe surface
- **Well-organized** – 7 clear categories, decision trees
- **Version-aware** – explicit v14/v15/v16 notes
- **Error-focused** – 7 skills dedicated to diagnosis (unique strength)
- **Agents included** – 5 meta-orchestrators for complex tasks
- **Active maintenance** – recent updates, responsive to issues

### Weaknesses ❌
- **No ERPNext domain** – focused on framework, not business modules
- **No multi-tenancy** – assumes single-site Frappe
- **No multi-app patterns** – assumes single app per site

### Integration Notes
- **Installation:** Clone to `~/.kiro/skills/frappe/impertio-frappe`
- **Kiro support:** Works with any Markdown-compatible skill harness
- **Licensing:** LGPL v3 requires attribution (add to docs/ACKNOWLEDGMENTS.md)
- **Symlinks:** Works with `.kiro/steering/` routing

### Example Skills
```
/frappe-impl-controllers        → Building document validation logic
/frappe-errors-permissions      → Debugging 403 errors
/frappe-ops-deployment          → Production hardening
/frappe-agent-migrator          → Version upgrade planning
```

---

## 2. venetanji/erpnext-skills ⭐ ESSENTIAL

**Repository:** https://github.com/venetanji/erpnext-skills  
**Latest Release:** Ongoing (no versioned releases)  
**License:** MIT (stated intent, not yet in repo)  
**Maintainer:** Community (@venetanji)  
**Status:** ✅ Actively maintained (sparse but focused)

### Key Stats
- **1 core skill** + dense reference files for each module
- **Coverage:** ERPNext business domain (Accounting, Selling, Buying, Stock, HR, Manufacturing, Projects, Assets, Quality, Support)
- **Versions:** v14, v15, v16
- **Installation:** `git clone https://github.com/venetanji/erpnext-skills.git ~/.kiro/skills/frappe/erpnext-domain`

### Module Coverage

| Module | Reference File | Focus |
|--------|----------------|-------|
| Core | SKILL.md + references/data-model.md | DocTypes, fieldtypes, relationships, naming, customization |
| Accounting | references/accounting.md | GL Entry, Journal Entry, Payment Entry, invoices, multi-currency |
| Selling / CRM | references/selling-crm.md | Customer, Lead, Opportunity, Quotation, Sales Order, pricing |
| Buying | references/buying.md | Supplier, Material Request, RFQ, Purchase Order, Purchase Receipt |
| Stock | references/stock.md | Item, Warehouse, Stock Entry, Stock Ledger, valuation, batches |
| Manufacturing | references/manufacturing.md | BOM, Work Order, Job Card, Production Plan, subcontracting |
| HR / Payroll | references/hr-payroll.md | Employee, Attendance, Leave, Salary, Payroll Entry (hrms app) |
| Other | references/projects-assets-support.md | Projects, Assets, Support, Quality |

### Top Skills (Most Useful)

1. **data-model.md** – Mental model of everything = DocType
2. **api.md** – How to query/manipulate data via bench, REST, Python ORM
3. **selling-crm.md** – Customer, Lead, Opportunity workflow
4. **hr-payroll.md** – Employee, attendance, payroll
5. **customization.md** – Custom Fields, Server Scripts, Workflows, Roles

### Strengths ✅
- **ONLY repository covering ERPNext domain** – Accounting, Selling, Buying, Stock, HR modules
- **Mental model teaching** – "Everything is a DocType" core concept
- **Operational knowledge** – bench CLI, API patterns, universal hard rules
- **Data model focus** – deep understanding of DocTypes, relationships, lifecycles
- **Live introspection patterns** – teaches how to query running instance for customizations
- **Minimal duplication** – complements (doesn't duplicate) Impertio framework skills

### Weaknesses ❌
- **Sparse on scripts** – deliberately knowledge-first; automation scripts thin
- **No Frappe-only topics** – focused on ERPNext, misses pure framework skills
- **No error handling** – doesn't guide diagnosis/debugging (use Impertio errors for that)
- **No agents** – no meta-orchestrators
- **No testing patterns** – assumes you know pytest

### Integration Notes
- **Installation:** Clone to `~/.kiro/skills/frappe/erpnext-domain`
- **Licensing:** MIT – just add to docs/ACKNOWLEDGMENTS.md
- **Complementary to Impertio:** Use Impertio for framework patterns; use venetanji for domain knowledge
- **Routing:** Load this skill when task involves ERPNext modules (Accounting, HR, etc.)

### Example Skills
```
/erpnext-selling-crm            → Lead → Opportunity → Sales Order workflow
/erpnext-accounting             → Journal Entry, Payment Entry, GL Entry
/erpnext-hr-payroll             → Employee, Attendance, Salary, Payroll Entry
/erpnext-stock                  → Item, Stock Entry, Stock Ledger, valuation
```

### Must-Read Section
**"Universal hard rules (apply to almost every task)"** in SKILL.md:
- docstatus = lifecycle (0=Draft, 1=Submitted, 2=Cancelled)
- Ledgers are read-only and derived
- POST/insert is NOT idempotent
- Never set naming_series counters by hand
- Cancel, don't delete, submitted docs
- Permissions differ by API (frappe.get_all vs. frappe.get_list)
- Multi-currency is explicit
- Validate the period is open

---

## 3. sbknext/forge-frappe-skill

**Repository:** https://github.com/sbknext/forge-frappe-skill  
**Latest Release:** Ongoing (no versioned releases)  
**License:** MIT  
**Maintainer:** Community (@sbknext)  
**Status:** ✅ Actively maintained

### Key Stats
- **11 core skills** (community-safe, hand-authored)
- **480+ reference corpus skills** (aggregated from 5 sources)
- **Versions:** v13–v15 (some v16)
- **Installation (Core only):** `npx skills add https://github.com/sbknext/forge-frappe-skill/frappe-app-development`

### Two-Layer Architecture

**Core Skills (11, root directory):**
1. frappe-app-development – App scaffolding
2. frappe-doctype-design – Field types, naming
3. frappe-hooks – hooks.py configuration
4. frappe-background-jobs – Enqueue, RQ, job dedup
5. frappe-rest-api – REST API endpoints, auth
6. frappe-permissions – Roles, user permissions, row-level security
7. frappe-database-orm – get_all/get_list, Query Builder, performance
8. frappe-client-scripting – Form events, field manipulation
9. frappe-report-development – Query & Script reports
10. frappe-bench-cli – Bench commands, site management
11. frappe-testing – Unit & integration tests

**Reference Corpus (480, skills/ directory):**
- 333 from Impertio (re-packaged)
- 124 from Frappe docs + community
- 13 from lubus (net-new depth)
- 8 from vyogotech
- 2 others

### Strengths ✅
- **Two-layer design** – core skills are lean; corpus is deep reference
- **MCP-compatible** – works with any MCP host serving skills directory
- **Well-curated corpus** – aggregates from multiple sources
- **Source attribution** – clear credit to upstream
- **Lightweight core** – 11 focused playbooks
- **Companion skills** – includes AEC cross-tech (IFC ↔ ERPNext)

### Weaknesses ❌
- **Heavy Impertio dependence** – 333/480 skills are Impertio re-packaged
- **Thin on ERPNext domain** – focused on framework
- **Less organized** – not as clear categorization as Impertio
- **No validation strategy** – corpus is static

### Integration Notes
- **Installation:** Clone to `~/.kiro/skills/frappe/forge-reference` (reference only, not production)
- **Use case:** Deep reference lookups, MCP integration testing
- **Don't use:** As primary skill pack (use Impertio instead, avoid duplication)
- **Consider:** Only if you need MCP-specific tooling

### Example Skills (Core)
```
/frappe-app-development         → Scaffold and architect custom apps
/frappe-doctype-design          → Field types, naming series, child tables
/frappe-background-jobs         → Frappe.enqueue, RQ, timeouts, idempotency
```

---

## 4. esafwan/frappe-skillhq

**Repository:** https://github.com/esafwan/frappe-skillhq  
**Latest Release:** v2.0+ (ongoing development)  
**License:** MIT  
**Maintainer:** Community (@esafwan)  
**Status:** ✅ Actively maintained

### Key Stats
- **69 skills** organized in 7 categories
- **Coverage:** Full Frappe lifecycle v14–v16
- **Companion skill:** doctype-skills (auto-generate DocTypes from IR)
- **Installation:** `git clone https://github.com/esafwan/frappe-skillhq.git ~/.ai-skills/frappe-skillhq`

### Category Breakdown

| Category | Count | Purpose |
|----------|-------|---------|
| Agents | 5 | Architect, debugger, interpreter, migrator, validator |
| Core | 12 | API, cache, database, files, logging, notifications, permissions, search, translation, utils, workflow, data-access |
| Errors | 7 | API, clientscripts, controllers, database, hooks, permissions, serverscripts |
| Implementation | 14 | Clientscripts, controllers, customapp, hooks, integrations, jinja, reports, scheduler, serverscripts, ui-components, website, whitelisted, workflow, workspace |
| Ops | 10 | App lifecycle, backup, bench, cloud, deployment, email-relay, frontend-build, performance, upgrades, website-deploy |
| Project | 3 | curl (HTTP requests), npx (Node CLI), REST API (JS/TS/Python/shell) |
| Syntax | 13 | Clientscripts, controllers, customapp, doctypes, hooks, hooks-events, jinja, print, query-builder, reports, scheduler, serverscripts, whitelisted |
| Testing | 2 | CICD, unit testing |
| Tools | 4 | DOCX, PDF, PPTX, XLSX generation |

### Top Skills (Most Useful, Unique vs Impertio)

1. **Agents (5)** – Same as Impertio
2. **Tools (4)** – Document generation (DOCX, PDF, PPTX, XLSX)
3. **Project (3)** – curl, npx, REST API calls using project credentials
4. **Companion doctype-skills** – Auto-generate DocTypes from IR → builder → validator → repair pipeline

### Strengths ✅
- **Most comprehensive skill count** – 69 vs. Impertio's 61
- **Tools category** – Document generation (unique)
- **Project skills** – Project-aware curl, npx, REST API (nice for CI/CD)
- **Companion doctype-skills** – Auto-generation pipeline for DocTypes
- **Clear organization** – Well-structured, readable

### Weaknesses ❌
- **Heavy overlap with Impertio** – Many skills cover same topics with similar depth
- **No ERPNext domain coverage** – Pure Frappe framework focus
- **Less organized than Impertio** – No quick selection guide

### Integration Notes
- **Installation:** Clone to `~/.kiro/skills/frappe/esafwan-frappe`
- **Use case:** Comparison checking, tools category, document generation
- **Don't use as primary:** Use Impertio instead (better organized, more community usage)

### Example Skills (Unique to this Pack)
```
/frappe-tools-docx              → Generate DOCX documents
/frappe-tools-pdf               → Generate PDFs
/frappe-project-curl            → HTTP requests with project credentials
/frappe-project-rest-api        → REST API calls from JS/TS/Python/shell
```

---

## Comparison Matrix

| Factor | Impertio | sbknext | venetanji | esafwan |
|--------|----------|---------|-----------|---------|
| **Skills count** | 61 | 480 (ref) | 1 core | 69 |
| **Frappe framework** | ✅ Excellent | ✅ Excellent | ⚠️ Sparse | ✅ Excellent |
| **ERPNext domain** | ❌ No | ❌ No | ✅ Excellent | ❌ No |
| **Multi-tenancy** | ❌ No | ❌ No | ⚠️ Mentions | ❌ No |
| **Error diagnosis** | ✅ 7 skills | ✅ Included | ❌ No | ✅ 7 skills |
| **Agents/orchestrators** | ✅ 5 skills | ⚠️ Referenced | ❌ No | ✅ 5 skills |
| **Tools (PDF/DOCX)** | ❌ No | ❌ No | ❌ No | ✅ 4 skills |
| **v14/v15/v16 awareness** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes |
| **Organization quality** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐ | ⭐⭐⭐⭐ | ⭐⭐⭐⭐ |
| **Active maintenance** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes |
| **Licensing** | LGPL v3 | MIT | MIT | MIT |
| **Recommendation** | PRIMARY | REFERENCE | ESSENTIAL | SECONDARY |

---

## Installation Quick Start

### For Impertio (Primary)
```bash
# Clone to Kiro skills directory
git clone https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package.git \
  ~/.kiro/skills/frappe/impertio-frappe

# Or symlink into Claude Code
ln -sfn ~/.kiro/skills/frappe/impertio-frappe/skills ~/.claude/skills/frappe-impertio
```

### For venetanji (Essential)
```bash
# Clone to Kiro skills directory
git clone https://github.com/venetanji/erpnext-skills.git \
  ~/.kiro/skills/frappe/erpnext-domain

# Or symlink into Claude Code
ln -sfn ~/.kiro/skills/frappe/erpnext-domain/skills/erpnext ~/.claude/skills/erpnext
```

### For sbknext (Reference Only)
```bash
# Clone for reference corpus
git clone https://github.com/sbknext/forge-frappe-skill.git \
  ~/.kiro/skills/frappe/forge-reference

# Or install specific core skills
npx skills add https://github.com/sbknext/forge-frappe-skill/frappe-app-development
```

### For esafwan (Secondary, Tools)
```bash
# Clone for tools and comparison
git clone https://github.com/esafwan/frappe-skillhq.git \
  ~/.kiro/skills/frappe/esafwan-frappe
```

---

## License Attribution

Add to `docs/ACKNOWLEDGMENTS.md`:

```markdown
## AI Agent Skills

We use the following publicly-available AI agent skills:

### Frappe Claude Skill Package (Impertio-Studio/OpenAEC Foundation)
- 61 skills covering Frappe Framework v14-v16
- Licensed under LGPL v3
- https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package
- Repository: Impertio-Studio/Frappe_Claude_Skill_Package
- License: LGPL v3
- Attribution: Required (see LGPL v3 terms)

### ERPNext Skills (venetanji)
- Core operating knowledge for ERPNext: data model, API, modules
- Licensed under MIT
- https://github.com/venetanji/erpnext-skills

### Forge Frappe Skill (sbknext) [Reference Corpus]
- Aggregated reference collection (480 skills)
- Licensed under MIT
- https://github.com/sbknext/forge-frappe-skill
- Primary source: Impertio (333), Frappe docs (124), lubus (13), others

### Frappe SkillHQ (esafwan) [Tools & Reference]
- 69 skills covering Frappe Framework v14-v16
- Licensed under MIT
- https://github.com/esafwan/frappe-skillhq
- Recommended for tools category (PDF, DOCX generation)
```

---

## Maintenance Plan

### Monthly
- [ ] Check upstream repositories for updates
- [ ] Run validation harness against test instances
- [ ] Update any skills that reference deprecated APIs

### Quarterly
- [ ] Review skill usage metrics (which skills loaded most?)
- [ ] Collect team feedback on skill effectiveness
- [ ] Plan gap-filling Perpaxis custom skills

### Annually
- [ ] Validate all skills against official Frappe docs
- [ ] Plan for major Frappe version changes (v15 → v16, etc.)
- [ ] Re-run full validation harness

---

## See Also

- **Full assessment:** `FRAPPE_SPECIALIST_ASSESSMENT.md`
- **Quick reference:** `FRAPPE_SKILLS_QUICK_REFERENCE.md`
- **Implementation checklist:** `FRAPPE_SKILLS_IMPLEMENTATION_CHECKLIST.md`
- **Executive summary:** `FRAPPE_SPECIALIST_SUMMARY.md`

