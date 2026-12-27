# Frappe Specialist Agent/Skill Assessment & Implementation Plan

## Executive Summary

We've evaluated four public Frappe/ERPNext AI agent skill repositories for reuse and identified **strong candidates for integration** with strategic gaps requiring custom development. This document outlines:

1. **Repository Evaluation** – Quality, coverage, licensing, compatibility
2. **Gap Analysis** – What existing skills don't cover for Pervaxis
3. **Proposed Architecture** – A layered Pervaxis Frappe Specialist skill  
4. **Integration Strategy** – How to wire it into Kiro workflow and testing
5. **Knowledge Validation** – Testing against official docs and live instances

---

## 1. Repository Evaluation

### 1.1 Impertio-Studio/Frappe_Claude_Skill_Package ⭐ **PRIMARY RECOMMENDATION**

**URL:** https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package

**Stats:**
- **61 skills** organized in 7 categories (syntax, core, impl, errors, ops, agents, testing)
- **Coverage:** ~95% of Frappe Framework surface area (v14–v16)
- **Licensing:** LGPL v3 (permissive for integration, requires attribution)
- **Active:** Actively maintained, v3.0+ released 2026-03-21
- **Maintainer:** OpenAEC Foundation

**Strengths:**
- Most **comprehensive single repository** – covers all major Frappe topics
- **Error handling category** (7 skills) – detailed diagnosis guides per error type
- **Version-aware** – explicit v14/v15/v16 differences documented inline
- **Agent skills** (5) – meta-orchestrators for architecture, debugging, migration, validation
- **Quick selection guide** – decision tree maps tasks to required skills
- **Implementation workflows** (14 skills) – step-by-step guides, not just reference

**Weaknesses:**
- Focused on generic Frappe; no ERPNext domain expertise (e.g., Accounting, Selling, Stock modules)
- No multi-tenancy patterns (critical for Pervaxis)
- No Perpaxis-specific patterns (vertical isolation, tenant-specific customization)

**Verdict:** **FOUNDATIONAL – Use as base layer**

---

### 1.2 sbknext/forge-frappe-skill

**URL:** https://github.com/sbknext/forge-frappe-skill

**Stats:**
- **Core skills:** 11 hand-authored, community-safe playbooks (root level)
- **Reference corpus:** 480+ granular skills aggregated from public sources
- **Licensing:** MIT (permissive, no attribution required)
- **Active:** Maintained, aggregates from 5+ upstream sources
- **Maintainer:** Community (@sbknext)

**Strengths:**
- **Two-layer architecture** – core skills (lean, installable) + deep reference corpus (480 granular skills)
- **MCP-compatible** – works with any MCP host serving a skills directory
- **Well-curated corpus** – aggregates from Impertio, lubus, Frappe docs, community
- **Source attribution** – clear credit to upstream (Impertio provides 333 of 480)
- **Lightweight core** – 11 focused playbooks avoid bloat
- **Companion skills** – includes AEC cross-tech integration (IFC ↔ ERPNext)

**Weaknesses:**
- Heavily dependent on Impertio (333/480 skills are repackaged Impertio)
- Thin on ERPNext domain modules
- No specific guidance on multi-tenancy

**Verdict:** **COMPLEMENTARY – Use for reference corpus + MCP integration**

---

### 1.3 venetanji/erpnext-skills

**URL:** https://github.com/venetanji/erpnext-skills

**Stats:**
- **Coverage:** ERPNext business domain (Accounting, Selling, Buying, Stock, HR/Payroll, Manufacturing, Projects, Assets)
- **Structure:** 1 core skill + dense reference files for each module
- **Licensing:** MIT (stated intent, not yet added)
- **Active:** Maintained, but sparse on scripts/helpers (intentionally)
- **Maintainer:** Community (@venetanji)

**Strengths:**
- **Domain expertise** – the ONLY repository covering ERPNext module-by-module knowledge
- **Mental model** – teaches "everything is a DocType" as central concept
- **Operational knowledge** – bench CLI, API patterns, universal hard rules
- **Data model focus** – deep reference on DocTypes, fieldtypes, relationships
- **Live introspection** – includes patterns for querying a running instance to verify customizations

**Weaknesses:**
- **Sparse on scripts** – deliberately knowledge-first; automation scripts thin
- **No Frappe-only topics** – focused on ERPNext; misses pure Frappe framework skills
- **No error handling** – doesn't guide diagnosis/debugging
- **No agents** – no meta-orchestrators for complex tasks

**Verdict:** **ESSENTIAL COMPLEMENT – Provides ERPNext domain knowledge**

---

### 1.4 esafwan/frappe-skillhq

**URL:** https://github.com/esafwan/frappe-skillhq

**Stats:**
- **69 skills** organized in 7 categories (agents, core, errors, impl, ops, project, syntax, testing, tools)
- **Coverage:** Full Frappe lifecycle v14–v16
- **Licensing:** MIT
- **Active:** Actively maintained, well-documented
- **Maintainer:** Community (@esafwan)

**Strengths:**
- **Most complete skill count** – 69 skills vs. Impertio's 61
- **Tools category** – includes DOCX, PDF, PPTX, XLSX generation skills
- **Project skills** – curl, npx, REST API calls using project credentials
- **Companion skill** – doctype-skills for auto-generating DocTypes from IR/builder/validator pipeline
- **Clear organization** – categories well-defined

**Weaknesses:**
- **Heavy overlap with Impertio** – many skills cover the same topics with similar depth
- **No ERPNext domain coverage** – pure Frappe framework focus
- **Less organization** – no quick selection guide like Impertio

**Verdict:** **SECONDARY – Use for tools category + comparison checking**

---

## 2. Gap Analysis: Perpaxis-Specific Requirements Not Covered

### 2.1 Multi-Tenancy & Tenant Isolation

**Requirement:** Each Pervaxis vertical has its own Frappe site. Sites must be isolated; tenants cannot cross-contaminate data or permissions.

**Current coverage:** ❌ None of the four repos address this.
- Frappe multi-tenancy is typically DNS-based (site1.example.com, site2.example.com)
- No guidance on cross-site/cross-tenant reference patterns
- No patterns for shared code vs. tenant-specific customization

**Gap:** Need to document:
- DNS-based vs. IP-based multi-tenancy tradeoffs
- Bench site management for vertical isolation
- Tenant-specific fixtures and data initialization
- When to share custom apps vs. deploy per-site

### 2.2 Vertical-Specific Architecture (CRM + HRMS per vertical)

**Requirement:** Each vertical runs CRM + HRMS (+ future apps) on its own site. Verticals are independent.

**Current coverage:** ⚠️ Partial
- ERPNext skills cover CRM (Selling, Lead/Opportunity) and HRMS modules individually
- No guidance on deploying multiple ERPNext apps on a shared Frappe site
- No patterns for vertical-specific customization that doesn't leak to other verticals

**Gap:** Need to document:
- Multi-app site architecture (CRM + HRMS + custom apps)
- App dependency management
- Bench app installation order and config
- Testing multi-app sites for isolation

### 2.3 Tenant-Aware Custom Fields & Customization

**Requirement:** Perpaxis may need to customize DocTypes per vertical without affecting others on shared infra.

**Current coverage:** ⚠️ Partial
- Impertio covers Custom Field syntax and Server Scripts
- No patterns for tenant-aware condition logic (e.g., "hide this field if tenant_id != X")
- No guidance on customization deployment/rollback across tenants

**Gap:** Need to document:
- Custom Field expressions using tenant context
- Server Script patterns for tenant isolation
- Workflow state management across tenants
- Testing customizations in isolation

### 2.4 Data Masking & Security for Shared Infrastructure

**Requirement:** If Perpaxis uses shared infrastructure, data must be masked per tenant; queries must be automatically scoped.

**Current coverage:** ⚠️ Minimal
- Impertio mentions data masking (v16 feature)
- No patterns for automatic query filtering by tenant_id
- No guidance on audit logging per tenant

**Gap:** Need to document:
- Data masking strategy (database-level vs. application-level)
- Automatic query scoping in controllers/Server Scripts
- Audit logging and compliance per tenant
- Testing data isolation

### 2.5 Frappe Press / Cloud Infrastructure Integration

**Requirement:** Perpaxis likely runs on Frappe Press (AWS-managed). Need patterns for cloud-native operations.

**Current coverage:** ⚠️ Partial
- Impertio has ops-cloud (Frappe Cloud/Press API)
- No patterns for multi-site management via Press API
- No guidance on site provisioning, upgrades, monitoring via Press

**Gap:** Need to document:
- Press API for site provisioning/management
- Automated site creation for new verticals
- Monitoring and alerting via Press
- Backup and disaster recovery across sites

### 2.6 Testing & Validation Across Multi-Tenant Sites

**Requirement:** Test suite must validate that:
1. Each site is isolated
2. Customizations don't leak to other sites
3. CRM + HRMS work together
4. Tenant-specific logic is correct

**Current coverage:** ⚠️ Minimal
- Impertio/frappe-skillhq cover unit testing patterns
- No patterns for cross-site integration tests
- No patterns for tenant isolation testing

**Gap:** Need to document:
- Multi-site test harness setup
- Fixtures for tenant-specific test data
- Integration tests for cross-app workflows (CRM ↔ HRMS)
- Automated tenant isolation validation

---

## 3. Proposed Perpaxis Frappe Specialist Skill Architecture

### 3.1 Layered Design

```
┌─────────────────────────────────────────────────────────────────┐
│ Perpaxis Frappe Specialist Skill (NEW)                          │
│ ─ Multi-tenancy & vertical architecture                         │
│ ─ Tenant isolation patterns                                     │
│ ─ Perpaxis-specific workflows (CRM + HRMS integration)          │
│ ─ Perpaxis test suites & validation                             │
└──────────────────────────────────┬──────────────────────────────┘
                                   │ inherits / extends
┌──────────────────────────────────▼──────────────────────────────┐
│ Public Frappe Skills (Reused)                                   │
│ ┌─────────────────────────────────────────────────────────────┐ │
│ │ Impertio (61) + sbknext corpus (480)                        │ │
│ │ ─ Syntax (13 skills)                                        │ │
│ │ ─ Core (12 skills)                                          │ │
│ │ ─ Errors (7 skills)                                         │ │
│ │ ─ Implementation (14 skills)                                │ │
│ │ ─ Ops (10 skills)                                           │ │
│ │ ─ Agents (5 skills)                                         │ │
│ │ ─ Testing (2 skills)                                        │ │
│ └─────────────────────────────────────────────────────────────┘ │
│ ┌─────────────────────────────────────────────────────────────┐ │
│ │ ERPNext Domain Skills (venetanji)                           │ │
│ │ ─ Accounting, Selling/CRM, Buying, Stock, Manufacturing    │ │
│ │ ─ HR/Payroll, Projects, Assets, Support, Quality            │ │
│ │ ─ Customization & admin                                     │ │
│ └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
```

### 3.2 Perpaxis Skill Structure

```
perpaxis-frappe-skill/
├── SKILL.md (entry point)
│   └─ Routing index; references below
├── AGENTS.md
│   ├─ perpaxis-architect: Multi-site, multi-app layout
│   ├─ perpaxis-debugger: Cross-site debugging
│   ├─ perpaxis-validator: Tenant isolation testing
│   └─ perpaxis-test-runner: Multi-site test harness
├── references/
│   ├─ multi-tenancy.md
│   │   ├─ DNS vs. IP-based architecture
│   │   ├─ Site provisioning & management
│   │   ├─ Bench config for multi-tenancy
│   │   └─ Tenant-aware fixtures & initialization
│   ├─ vertical-architecture.md
│   │   ├─ Multi-app site design (CRM + HRMS)
│   │   ├─ App dependency management
│   │   ├─ Custom app layout for vertical-specific code
│   │   └─ Testing multi-app sites
│   ├─ tenant-isolation.md
│   │   ├─ Query scoping by tenant_id
│   │   ├─ Data masking strategies
│   │   ├─ Custom Field expressions for tenant context
│   │   ├─ Server Script patterns for isolation
│   │   └─ Audit logging per tenant
│   ├─ crm-hrms-integration.md
│   │   ├─ Employee ↔ User linking
│   │   ├─ Lead/Opportunity workflows with HR context
│   │   ├─ Permission mapping (CRM roles ↔ HR roles)
│   │   └─ Testing cross-app workflows
│   ├─ perpaxis-testing.md
│   │   ├─ Multi-site test setup
│   │   ├─ Tenant isolation test cases
│   │   ├─ Integration test patterns
│   │   ├─ Fixtures for multi-tenant tests
│   │   └─ CI/CD for multi-site validation
│   └─ press-operations.md
│       ├─ Frappe Press API integration
│       ├─ Automated site provisioning
│       ├─ Site monitoring & alerting
│       ├─ Backup & disaster recovery
│       └─ Multi-site upgrades
├── examples/
│   ├─ custom-app-layout.py (vertical-specific structure)
│   ├─ multi-site-test.py (integration test harness)
│   ├─ tenant-scoped-controller.py (isolation pattern)
│   ├─ press-api-provisioning.py (site creation)
│   └─ crm-hrms-workflow.py (cross-app integration)
├── templates/
│   ├─ bench-multitenancy-config.txt
│   ├─ tenant-initialization-fixture.json
│   ├─ custom-app-hooks-template.py
│   └─ ci-cd-multi-site-workflow.yml
└── README.md (installation, quick start)
```

### 3.3 Reuse Strategy

| Repository | Integration | Scope |
|-----------|-------------|-------|
| **Impertio (Frappe_Claude_Skill_Package)** | Full reuse via symlink | Base: syntax, core, impl, ops, agents, errors, testing |
| **sbknext/forge-frappe-skill** | Partial (reference corpus) | Deep lookup; MCP integration optional |
| **venetanji/erpnext-skills** | Full reuse via symlink | ERPNext domain: Accounting, Selling, Buying, Stock, HR/Payroll, etc. |
| **esafwan/frappe-skillhq** | Reference only | Tools category (PDF, DOCX); compare vs. Impertio for gaps |
| **Perpaxis custom** | New development | Multi-tenancy, vertical architecture, isolation, testing, Press ops |

---

## 4. Integration Strategy: Kiro Workflow

### 4.1 Kiro Skill Installation

**Setup (one-time):**

```bash
# 1. Clone public repositories to central location
mkdir -p ~/.kiro/skills/frappe
cd ~/.kiro/skills/frappe

git clone https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package.git impertio-frappe
git clone https://github.com/venetanji/erpnext-skills.git erpnext-domain
git clone https://github.com/sbknext/forge-frappe-skill.git forge-reference  # optional

# 2. Create Perpaxis custom skill (in this repository)
mkdir -p perpaxis-frappe-specialist
# (populate from template, below)

# 3. Create symlinks or index in .kiro/steering/skills.md
```

**Kiro steering config (.kiro/steering/):**

```yaml
# .kiro/steering/frappe-skills.md
# Skills index for Frappe/ERPNext work

## Available Skill Packs

### Frappe Framework (Impertio, 61 skills)
- `/frappe-impl-workspace` — Workspace/Dashboard UI
- `/frappe-impl-controllers` — Document lifecycle
- `/frappe-errors-api` — API error diagnosis
- [... more ...]

### ERPNext Domain (venetanji)
- `/erpnext-accounting` — GL Entry, invoices, multi-currency
- `/erpnext-selling-crm` — Customer, Quotation, Sales Order
- `/erpnext-hr-payroll` — Employee, Attendance, Leave, Salary
- [... more ...]

### Perpaxis Multi-Tenancy (Custom)
- `/perpaxis-architect` — Multi-site & vertical architecture
- `/perpaxis-tenant-isolation` — Query scoping, data masking
- `/perpaxis-testing` — Multi-site integration tests
- [... more ...]

## Routing

**I'm building a custom vertical CRM.**
1. Load `/perpaxis-architect` to understand site layout
2. Load `/erpnext-selling-crm` for CRM domain knowledge
3. Load `/frappe-impl-hooks` for extending DocTypes
4. Load `/frappe-testing-unit` for test patterns

**I'm debugging a tenant isolation issue.**
1. Load `/perpaxis-tenant-isolation` for scoping patterns
2. Load `/perpaxis-debugger` for multi-site debugging
3. Load `/frappe-errors-permissions` for permission errors

**I'm deploying a new vertical to Frappe Press.**
1. Load `/perpaxis-architect` for initial setup
2. Load `/press-operations` for site provisioning
3. Load `/frappe-ops-deployment` for security hardening
```

### 4.2 Kiro Agent Integration

**Hook into Kiro's agent system:**

```
# In Kiro IDE, when user is in Perpaxis Frappe context:
When task involves: multi-site, tenant, vertical, isolation, CRM+HRMS
Automatically load: perpaxis-frappe-specialist skill pack

# Example: User says "Build a workflow that links CRM leads to HR prospects"
Kiro agent loads:
  - /perpaxis-architect (understand site layout)
  - /erpnext-selling-crm (Lead DocType)
  - /erpnext-hr-payroll (Employee/prospect link)
  - /frappe-impl-workflow (workflow state machine)
  - /perpaxis-testing (test multi-app integration)
```

---

## 5. Knowledge Validation Strategy

### 5.1 Three-Level Validation

```
Level 1: Documentation Coherence
  ├─ All cross-references to other skills exist
  ├─ No contradictions between public + Perpaxis skills
  ├─ Code examples are syntactically valid Python/JS
  └─ Version-specific advice (v14/v15/v16) is accurate

Level 2: Official Frappe Docs Alignment
  ├─ Facts match https://docs.frappe.io/framework/
  ├─ Facts match https://docs.frappe.io/erpnext/
  ├─ APIs shown are current (not deprecated)
  └─ Hooks documented match actual Frappe version

Level 3: Live Instance Testing
  ├─ Spin up test Frappe sites (one per vertical)
  ├─ Execute skill examples against test sites
  ├─ Validate tenant isolation with test data
  ├─ Verify CRM + HRMS work together
  └─ Test multi-app site upgrade paths
```

### 5.2 Automated Validation Harness

```python
# perpaxis-frappe-skill/tests/validate_skills.py

class SkillValidator:
    """
    Validates skill documentation against:
    1. Official Frappe docs (web scraping)
    2. Running Frappe sites (API + bench console)
    3. Code examples (Python AST + execution)
    """
    
    def test_api_examples_match_docs(self):
        """Example: Verify @frappe.whitelist syntax in skills matches docs.frappe.io"""
        
    def test_doctype_names_exist_on_site(self):
        """Example: Verify all DocType references exist on a test site"""
        
    def test_tenant_isolation_queries(self):
        """Example: Run sample queries; verify tenant_id filtering works"""
        
    def test_crm_hrms_integration(self):
        """Example: Create test Lead, link to Employee, verify both sides"""
        
    def test_multi_site_fixtures(self):
        """Example: Deploy fixtures to 2 sites; verify isolation"""
        
    def test_permission_errors_catchable(self):
        """Example: Trigger permission errors from skill examples; verify they match error guides"""
```

### 5.3 Continuous Validation (CI/CD)

```yaml
# .github/workflows/validate-frappe-skills.yml

name: Validate Frappe Skills
on:
  push:
    paths:
      - perpaxis-frappe-skill/**
      - tests/validate_skills.py
  schedule:
    - cron: 0 2 * * 0  # Weekly validation

jobs:
  docs:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - name: Validate skill cross-references
        run: python tests/validate_skills.py --mode docs
        
      - name: Check API examples syntax
        run: python tests/validate_skills.py --mode syntax
        
  frappe:
    runs-on: ubuntu-latest
    services:
      mariadb:
        image: mariadb:11
        env:
          MYSQL_ROOT_PASSWORD: root
          
    steps:
      - uses: actions/checkout@v4
      - name: Set up Frappe test sites
        run: |
          bench new-site test.local --db-name test
          bench new-site tenant1.local --db-name tenant1
          bench new-site tenant2.local --db-name tenant2
          
      - name: Validate skills against live instances
        run: python tests/validate_skills.py --mode live --sites test.local,tenant1.local,tenant2.local
        
      - name: Test tenant isolation
        run: python tests/validate_skills.py --mode isolation
        
      - name: Test CRM+HRMS integration
        run: python tests/validate_skills.py --mode integration
```

---

## 6. Implementation Roadmap

### Phase 1: Foundation (Weeks 1-2)
- [ ] Clone 3 public skill repositories into Kiro skills directory
- [ ] Create symlinks in `.kiro/steering/`
- [ ] Set up Perpaxis skill template
- [ ] Document multi-tenancy reference (Day 1)

**Deliverable:** Kiro can load Impertio + venetanji skills; Perpaxis multi-tenancy skeleton exists

### Phase 2: Core Perpaxis Skills (Weeks 3-4)
- [ ] Write multi-tenancy.md (Bench config, DNS, site provisioning)
- [ ] Write vertical-architecture.md (multi-app sites, CRM+HRMS)
- [ ] Write tenant-isolation.md (query scoping, data masking, audit)
- [ ] Create example custom app structure

**Deliverable:** Agent can architect multi-site, multi-app Perpaxis layouts

### Phase 3: Integration & Testing (Weeks 5-6)
- [ ] Write crm-hrms-integration.md (cross-app workflows)
- [ ] Write perpaxis-testing.md (multi-site test harness)
- [ ] Write press-operations.md (site provisioning, monitoring)
- [ ] Create test fixtures and examples

**Deliverable:** Agent can design CRM↔HRMS workflows; test harness exists

### Phase 4: Validation & Hardening (Weeks 7-8)
- [ ] Build skill validation harness (validate_skills.py)
- [ ] Set up CI/CD validation workflow
- [ ] Test all skills against live Frappe instances
- [ ] Cross-reference official docs; correct any drift
- [ ] Document known limitations + version-specific behavior

**Deliverable:** All skills validated against docs + live instances; CI/CD running

### Phase 5: Team Handover (Week 9+)
- [ ] Package as Kiro skill; document installation
- [ ] Create quick-start runbooks for common tasks
- [ ] Add skills to developer protocol (DEVELOPER_GUIDE.md)
- [ ] Train team on skill loading + agent usage

**Deliverable:** Team can use Frappe specialist agent without learning Frappe internals

---

## 7. Recommended Public Skills (Reuse Without Modification)

### Primary: Impertio-Studio/Frappe_Claude_Skill_Package

**Install:**
```bash
git clone https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package.git \
  ~/.kiro/skills/frappe/impertio-frappe
```

**Attribution:** Add to docs/ACKNOWLEDGMENTS.md:
```
Frappe Claude Skill Package (Impertio-Studio/OpenAEC Foundation)
- 61 skills covering Frappe Framework v14-v16 syntax, core, implementation, errors, operations, agents, testing
- Licensed under LGPL v3
- https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package
```

**Use when:**
- Building custom Frappe apps, controllers, client scripts
- Debugging errors (API, permissions, database, hooks)
- Setting up deployments, upgrades, performance tuning
- Writing tests and CI/CD workflows

---

### Secondary: venetanji/erpnext-skills

**Install:**
```bash
git clone https://github.com/venetanji/erpnext-skills.git \
  ~/.kiro/skills/frappe/erpnext-domain
```

**Attribution:** Add to docs/ACKNOWLEDGMENTS.md:
```
ERPNext Skills (venetanji)
- Core operating knowledge for ERPNext: data model (DocTypes), API (bench, REST/RPC), modules (Accounting, Selling, Buying, Stock, HR/Payroll, etc.)
- Licensed under MIT
- https://github.com/venetanji/erpnext-skills
```

**Use when:**
- Understanding ERPNext business domain (Accounting, Selling, Stock, HR)
- Querying/manipulating ERPNext data via bench or API
- Linking DocTypes across modules (e.g., Sales Order → Stock Entry)
- Understanding data model relationships and submission lifecycle

---

### Tertiary (Reference Only): sbknext/forge-frappe-skill + esafwan/frappe-skillhq

**Use for:** Comparison checking, tools (PDF, DOCX generation), deep reference lookups

**Don't install directly** (heavy overlap with Impertio). Reference the reference corpus as fallback.

---

## 8. Licensing & Attribution

| Skill Pack | License | Attribution |
|-----------|---------|-------------|
| Impertio-Studio/Frappe_Claude_Skill_Package | LGPL v3 | Required in source/docs |
| venetanji/erpnext-skills | MIT | Recommended |
| sbknext/forge-frappe-skill | MIT | Recommended if corpus used |
| esafwan/frappe-skillhq | MIT | Recommended if reused |

**Add to docs/ACKNOWLEDGMENTS.md** (new file or section):
```markdown
## AI Agent Skills

We use the following publicly-available AI agent skills to empower our development workflow:

- **Frappe Claude Skill Package** (Impertio-Studio/OpenAEC Foundation, LGPL v3)
  - 61 skills covering Frappe Framework v14-v16
  - https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package

- **ERPNext Skills** (venetanji, MIT)
  - ERPNext business domain knowledge and API patterns
  - https://github.com/venetanji/erpnext-skills

These skills are reused or adapted in our custom Perpaxis Frappe Specialist skill.
```

---

## 9. Known Gaps & Future Work

### Not Covered by Any Public Repository
1. **Perpaxis vertical isolation patterns** – unique to our multi-tenant design
2. **CRM ↔ HRMS integration workflows** – ERPNext skills are modular, not cross-module
3. **Frappe Press multi-site orchestration** – only Light docs available
4. **Custom vertical KPIs and reporting** – domain-specific

### Gaps in Public Skills (May Fill Later)
- **End-to-end workflows** (e.g., Opportunity → SO → Delivery → Invoice) – ERPNext skills cover modules; don't chain them
- **Performance tuning for multi-site** – ops skills cover single site
- **Advanced permission patterns** (e.g., territory-based access control) – covered only at syntax level
- **Webhook and integration patterns** – covered lightly; needs Perpaxis examples

### Version Tracking
- Impertio skill pack targets v14–v16; validate when Frappe releases v17+
- ERPNext skills note version divergence (e.g., subcontracting rework v15) – maintain as versions advance
- Perpaxis custom skills should document minimum Frappe/ERPNext version requirement

---

## 10. Quick Start: Using the Skills

### For a Developer
1. **Load Perpaxis Frappe Specialist in Kiro:**
   ```
   /perpaxis-architect        # Understand site layout
   /erpnext-selling-crm       # Learn CRM domain
   /frappe-impl-controllers   # Build custom logic
   ```

2. **Ask the agent:** "Build a Lead scoring workflow for this vertical"
   - Agent loads relevant skills
   - Generates DocType, controller, workflow, test

3. **Validate:** Run multi-site test suite to ensure tenant isolation

### For an Operator
1. **Provision a new vertical:**
   ```
   /perpaxis-architect        # Plan site layout
   /press-operations          # Create site on Frappe Press
   /frappe-ops-deployment     # Harden security
   ```

2. **Ask the agent:** "Set up a new site for Vertical X with CRM and HRMS"
   - Agent provisions via Press API
   - Initializes tenant-specific fixtures
   - Runs smoke tests

---

## 11. Success Metrics

We'll know the Frappe Specialist skill is working when:

1. ✅ **Team doesn't memorize Frappe internals** – they ask the agent instead
2. ✅ **CI/CD catches isolation issues** – tests validate tenant boundaries automatically
3. ✅ **New verticals launch faster** – from spec to live in days, not weeks
4. ✅ **Fewer production issues** – agent catches anti-patterns before deploy
5. ✅ **Skills stay current** – validation harness detects drift from official docs
6. ✅ **Skills are reused across team** – agent invocations consistent, predictable

---

## Appendix: Repository Comparison Matrix

| Factor | Impertio | sbknext | venetanji | esafwan |
|--------|----------|---------|-----------|---------|
| **Skill count** | 61 | 480 (reference corpus) | 1 (core) | 69 |
| **Frappe framework** | ✅ Excellent | ✅ Excellent (aggregated) | ⚠️ Sparse | ✅ Excellent |
| **ERPNext domain** | ❌ No | ❌ No | ✅ Excellent | ❌ No |
| **Multi-tenancy** | ❌ No | ❌ No | ⚠️ Mentions | ❌ No |
| **Error diagnosis** | ✅ 7 skills | ✅ Included | ❌ No | ✅ 7 skills |
| **Agents/orchestrators** | ✅ 5 skills | ⚠️ Referenced | ❌ No | ✅ 5 skills |
| **v14/v15/v16 awareness** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes |
| **Licensing** | LGPL v3 | MIT | MIT | MIT |
| **Maintenance** | Active | Active | Active | Active |
| **Recommendation** | PRIMARY | REFERENCE | ESSENTIAL | SECONDARY |

---

## Next Steps

1. **Review this assessment** with the Pervaxis team
2. **Approve layered architecture** (public + Perpaxis custom skills)
3. **Approve reuse strategy** (Impertio + venetanji primary; sbknext/esafwan reference)
4. **Begin Phase 1** (Skill installation, steering config, multi-tenancy reference)
5. **Plan validation testing** (live Frappe instances, CI/CD)

**Timeline:** 8–9 weeks to production-ready Frappe Specialist agent.

---

## Questions & Decisions Needed

1. **Frappe Press vs. self-managed?** (affects press-operations.md scope)
2. **Multi-tenancy strategy:** DNS-based vs. IP-based vs. shared DB?
3. **Custom app per vertical or shared?** (affects architecture decisions)
4. **Team onboarding:** Hands-on training or self-service wiki?
5. **Validation frequency:** Weekly CI/CD checks or on-demand?

