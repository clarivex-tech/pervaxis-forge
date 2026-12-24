# Frappe Specialist Skills – Implementation Checklist

**Timeline:** 8–9 weeks to production-ready. This checklist breaks down the roadmap into actionable tasks.

---

## Phase 1: Foundation (Weeks 1–2)

**Goal:** Public skills installed; Pervaxis skill skeleton created; team can load skills in Kiro.

### Week 1

- [ ] **Clone public skill repositories**
  - [ ] `git clone https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package.git ~/.kiro/skills/frappe/impertio-frappe`
  - [ ] `git clone https://github.com/venetanji/erpnext-skills.git ~/.kiro/skills/frappe/erpnext-domain`
  - [ ] Verify symlinks work in Kiro IDE
  - [ ] Test loading 1 skill from each: `/frappe-syntax-controllers`, `/erpnext-accounting`

- [ ] **Create Pervaxis skill directory structure**
  - [ ] Create `pervaxis-frappe-skill/` directory in repository
  - [ ] Create subdirectories: `references/`, `examples/`, `templates/`, `tests/`
  - [ ] Copy `README.md` template (see Section 3.2 of assessment)
  - [ ] Create `SKILL.md` entry point (frontmatter + routing index)

- [ ] **Create Kiro steering config**
  - [ ] Create `.kiro/steering/frappe-skills.md` listing all available skills
  - [ ] Add routing section (what task → what skills to load)
  - [ ] Test that Kiro agent recognizes `frappe` context (keyword detection)

- [ ] **Documentation housekeeping**
  - [ ] Add `docs/ACKNOWLEDGMENTS.md` with attribution for all public skills
  - [ ] Add link to `FRAPPE_SPECIALIST_ASSESSMENT.md` in main `DEVELOPER_GUIDE.md`
  - [ ] Add `FRAPPE_SKILLS_QUICK_REFERENCE.md` to developer resources

### Week 2

- [ ] **Write multi-tenancy reference** (`pervaxis-frappe-skill/references/multi-tenancy.md`)
  - [ ] Document DNS-based multi-tenancy (site1.local, site2.local)
  - [ ] Document IP-based multi-tenancy (alternative)
  - [ ] Show Bench config for multi-tenancy
  - [ ] Show site provisioning script template
  - [ ] Document tenant-specific fixtures + initialization
  - [ ] Example: Create site for Vertical X

- [ ] **Create multi-tenancy example app structure** (`pervaxis-frappe-skill/examples/custom-app-layout.py`)
  - [ ] Vertical-specific app directory layout
  - [ ] Tenant ID as module parameter
  - [ ] Shared vs. tenant-specific code organization
  - [ ] DocType organization for multi-tenant

- [ ] **Create Bench template for multi-tenancy** (`pervaxis-frappe-skill/templates/bench-multitenancy-config.txt`)
  - [ ] `common_site_config.json` entries
  - [ ] DNS config (if applicable)
  - [ ] Site-specific config examples

- [ ] **Internal team review**
  - [ ] Walk team through public skill repositories (30 min demo)
  - [ ] Explain architecture (layered: public + Perpaxis custom)
  - [ ] Get sign-off on reuse strategy (Impertio + venetanji primary)
  - [ ] Answer questions: Frappe Press vs. self-managed? Multi-tenancy strategy?

**Deliverable:** Kiro can load Impertio + venetanji skills; Pervaxis multi-tenancy skeleton created; team reviewed

---

## Phase 2: Core Pervaxis Skills (Weeks 3–4)

**Goal:** Core Pervaxis skills written; vertical-specific architecture patterns documented.

### Week 3

- [ ] **Write vertical-architecture reference** (`pervaxis-frappe-skill/references/vertical-architecture.md`)
  - [ ] Multi-app site design (CRM + HRMS on one site per vertical)
  - [ ] Why multi-app? (vs. separate sites)
  - [ ] App dependency management
  - [ ] Custom app layout for vertical-specific code
  - [ ] Testing multi-app sites for app conflicts
  - [ ] Example: CRM + HRMS on one site

- [ ] **Write tenant-isolation reference** (`pervaxis-frappe-skill/references/tenant-isolation.md`)
  - [ ] Query scoping by tenant_id (examples in controller + API)
  - [ ] Data masking strategies (database vs. application)
  - [ ] Custom Field expressions using tenant context
  - [ ] Server Script patterns for tenant-aware logic
  - [ ] Workflow state management across tenants (if workflows are multi-tenant)
  - [ ] Audit logging patterns per tenant

- [ ] **Create tenant-scoped controller example** (`pervaxis-frappe-skill/examples/tenant-scoped-controller.py`)
  - [ ] DocType controller that automatically filters by tenant_id
  - [ ] Validation that respects tenant boundaries
  - [ ] Autoname logic scoped to tenant
  - [ ] Example: Custom CRM DocType for Vertical X

- [ ] **Create tenant initialization fixture template** (`pervaxis-frappe-skill/templates/tenant-initialization-fixture.json`)
  - [ ] Roles per tenant
  - [ ] User Permissions scoped to tenant
  - [ ] Default DocTypes and configuration per tenant
  - [ ] Workflow states (if any)

### Week 4

- [ ] **Write CRM ↔ HRMS integration reference** (`pervaxis-frappe-skill/references/crm-hrms-integration.md`)
  - [ ] Employee ↔ User linking (how to map HR employees to system users)
  - [ ] Lead/Opportunity workflows with HR context (e.g., recruitment pipeline)
  - [ ] Permission mapping (CRM roles ↔ HR roles)
  - [ ] Testing cross-app workflows
  - [ ] Example: Prospect (Opportunity) → Employee workflow

- [ ] **Create CRM ↔ HRMS integration example** (`pervaxis-frappe-skill/examples/crm-hrms-workflow.py`)
  - [ ] DocType controller linking Lead/Opportunity to Employee
  - [ ] Server Script creating Employee when Opportunity marked "Hired"
  - [ ] Permission logic ensuring sales team sees only their leads
  - [ ] Permission logic ensuring HR sees only their employees

- [ ] **Create custom app hooks template** (`pervaxis-frappe-skill/templates/custom-app-hooks-template.py`)
  - [ ] Hooks for CRM + HRMS integration
  - [ ] Doc events for cross-module linking
  - [ ] Scheduler events (if any)
  - [ ] Permission query conditions for tenant isolation

- [ ] **Internal agent testing**
  - [ ] Load `/perpaxis-architect` + `/vertical-architecture` reference
  - [ ] Ask agent: "Design a site for Vertical X with CRM and HRMS"
  - [ ] Verify agent generates reasonable architecture
  - [ ] Collect feedback; iterate if necessary

**Deliverable:** Core Perpaxis skills written; agent can design vertical architecture; CRM ↔ HRMS patterns documented

---

## Phase 3: Integration & Testing (Weeks 5–6)

**Goal:** Testing infrastructure, Press operations, CI/CD integration.

### Week 5

- [ ] **Write Pervaxis testing reference** (`pervaxis-frappe-skill/references/pervaxis-testing.md`)
  - [ ] Multi-site test harness setup
  - [ ] Tenant isolation test cases (verify data doesn't leak)
  - [ ] Integration test patterns (CRM + HRMS workflows)
  - [ ] Fixtures for multi-tenant tests
  - [ ] CI/CD validation for multi-site deployments
  - [ ] Example: Create 2 sites, verify isolation

- [ ] **Create multi-site test harness** (`pervaxis-frappe-skill/examples/multi-site-test.py`)
  - [ ] Pytest fixture creating N test sites dynamically
  - [ ] Helper functions for data isolation assertions
  - [ ] Integration test example (Lead on site1, verify not visible on site2)
  - [ ] Multi-app setup (CRM + HRMS installed on both)

- [ ] **Write Press operations reference** (`pervaxis-frappe-skill/references/press-operations.md`)
  - [ ] Frappe Press API for site provisioning
  - [ ] Automated site creation for new verticals
  - [ ] Site monitoring and alerting via Press
  - [ ] Backup and disaster recovery across sites
  - [ ] Multi-site upgrades (v14 → v15, etc.)

- [ ] **Create Press provisioning script** (`pervaxis-frappe-skill/examples/press-api-provisioning.py`)
  - [ ] Script to create new site via Press API
  - [ ] Install CRM + HRMS apps
  - [ ] Initialize tenant-specific fixtures
  - [ ] Run smoke tests
  - [ ] Example: `python provision_vertical.py --name vertical_x`

### Week 6

- [ ] **Create CI/CD multi-site workflow** (`pervaxis-frappe-skill/templates/ci-cd-multi-site-workflow.yml`)
  - [ ] GitHub Actions matrix for 2–3 test sites
  - [ ] Lint, unit test, integration test stages
  - [ ] Multi-site test runner
  - [ ] Tenant isolation validation
  - [ ] Test report aggregation

- [ ] **Create skill validation harness** (`pervaxis-frappe-skill/tests/validate_skills.py`)
  - [ ] `SkillValidator` class (see Section 5.2 of assessment)
  - [ ] Check API examples match official docs
  - [ ] Verify DocType names exist on test site
  - [ ] Test tenant isolation queries
  - [ ] Test CRM + HRMS integration
  - [ ] Test multi-site fixtures
  - [ ] Catch permission errors from skill examples

- [ ] **Write skill validation documentation** (`pervaxis-frappe-skill/tests/README.md`)
  - [ ] How to run validation locally
  - [ ] How validation runs in CI/CD
  - [ ] How to add new validation tests
  - [ ] How to handle validation failures

- [ ] **Create debugging reference** (`pervaxis-frappe-skill/references/pervaxis-debugger.md`)
  - [ ] Multi-site debugging techniques
  - [ ] Bench console for 2+ sites
  - [ ] Log file aggregation
  - [ ] Tenant-aware debugging (which site, which tenant?)
  - [ ] Common multi-site issues and diagnosis

**Deliverable:** Testing infrastructure complete; Press operations patterns; CI/CD ready; skill validation framework ready

---

## Phase 4: Validation & Hardening (Weeks 7–8)

**Goal:** All skills tested against live instances and official docs. Known gaps documented.

### Week 7

- [ ] **Set up test Frappe instances**
  - [ ] Provision 3 test sites:
    - [ ] `test.local` (single-site, baseline)
    - [ ] `tenant1.local` (multi-tenant site 1)
    - [ ] `tenant2.local` (multi-tenant site 2)
  - [ ] Install CRM + HRMS on tenant*.local
  - [ ] Keep these running through Phase 4

- [ ] **Run validation harness: Docs coherence**
  - [ ] All cross-references to other skills exist and are reachable
  - [ ] No contradictions between public and Perpaxis skills
  - [ ] Code examples are syntactically valid Python/JS
  - [ ] All version-specific advice (v14/v15/v16) is correct per official docs
  - [ ] Fix any validation failures (iterate)

- [ ] **Run validation harness: Official docs alignment**
  - [ ] Spot-check key APIs against https://docs.frappe.io/framework/
  - [ ] Spot-check ERPNext modules against https://docs.frappe.io/erpnext/
  - [ ] Verify no deprecated APIs in code examples
  - [ ] Verify hook names match Frappe version
  - [ ] Document any version divergence found

- [ ] **Run validation harness: Live instance testing**
  - [ ] Execute syntax examples against test.local
  - [ ] Execute ERPNext module examples against test.local
  - [ ] Validate tenant isolation with tenant1.local ↔ tenant2.local
  - [ ] Test CRM + HRMS integration on tenant*.local
  - [ ] Test multi-app site setup
  - [ ] Fix any failures

### Week 8

- [ ] **Automated validation in CI/CD**
  - [ ] Set up `.github/workflows/validate-frappe-skills.yml` (see Section 5.3 of assessment)
  - [ ] Run docs-coherence checks on every PR
  - [ ] Run live-instance checks nightly (or on-demand)
  - [ ] Add status badge to README
  - [ ] Document how to run validation locally

- [ ] **Documentation updates**
  - [ ] Update all skills with validation status
  - [ ] Document any known limitations
  - [ ] Add section: "Last validated: [date] against Frappe v[X]"
  - [ ] Create `KNOWN_GAPS.md` for future work
  - [ ] Create `VERSION_COMPATIBILITY.md` (Frappe v14/v15/v16 notes)

- [ ] **Final internal review**
  - [ ] Walk team through Perpaxis skills (30–45 min)
  - [ ] Demo agent loading skills and generating code
  - [ ] Demo multi-site test harness
  - [ ] Demo skill validation
  - [ ] Get team sign-off: Ready for production use?

- [ ] **Performance baseline**
  - [ ] Measure skill loading time in Kiro
  - [ ] Measure code generation time per task
  - [ ] Record baseline metrics for future optimization

**Deliverable:** All skills validated against docs + live instances; CI/CD running; known gaps documented; team ready

---

## Phase 5: Team Handover (Week 9+)

**Goal:** Team can use Frappe specialist agent independently. Skills maintained long-term.

### Early Week 9

- [ ] **Package Perpaxis skill for distribution**
  - [ ] Ensure all files follow standard structure
  - [ ] README includes installation instructions
  - [ ] Add LICENSE file (same as main repository)
  - [ ] Tag v1.0.0 release

- [ ] **Create quick-start runbooks** (use `FRAPPE_SKILLS_QUICK_REFERENCE.md` as template)
  - [ ] "Build a custom DocType"
  - [ ] "Deploy to production"
  - [ ] "Provision a new vertical"
  - [ ] "Debug a permission error"
  - [ ] "Upgrade Frappe version"

- [ ] **Update developer protocol**
  - [ ] Add Frappe skills section to `docs/DEVELOPER_GUIDE.md`
  - [ ] Link to `FRAPPE_SPECIALIST_ASSESSMENT.md` and quick reference
  - [ ] Add Frappe checklist to issue templates

- [ ] **Team training**
  - [ ] Live coding session: Build a simple custom DocType using skills
  - [ ] Live debugging session: Fix a permission error using skills
  - [ ] Multi-tenancy deep dive: How tenant isolation works
  - [ ] Q&A session
  - [ ] Collect feedback

- [ ] **Knowledge base setup**
  - [ ] Create wiki/FAQ for common questions
  - [ ] Add tips for skill composition (pre-built chains)
  - [ ] Document common pitfalls and how to avoid them
  - [ ] Link to public skill repos for deeper learning

### Ongoing (Week 9+)

- [ ] **Skill maintenance**
  - [ ] Monitor Frappe releases; update skills for v17+ if needed
  - [ ] Subscribe to public skill repositories for updates
  - [ ] Re-run validation harness monthly (or on upstream changes)
  - [ ] Update documentation if Frappe APIs change

- [ ] **Feedback loop**
  - [ ] Collect team feedback on skill effectiveness
  - [ ] Identify missing skills or gaps
  - [ ] Plan Phase 2 improvements (stretch goals, below)

- [ ] **Metrics tracking**
  - [ ] Track skill usage (which skills loaded most?)
  - [ ] Track development velocity (time to feature, bugs caught by validation)
  - [ ] Track team satisfaction with agent assistance

---

## Stretch Goals (Phase 5+, If Prioritized)

- [ ] **End-to-end workflow skills** (e.g., "Opportunity → Sales Order → Invoice")
  - Requires composing ERPNext module skills into business workflows

- [ ] **Advanced permission patterns** (e.g., territory-based access control)
  - Requires domain expertise in Perpaxis business rules

- [ ] **Multi-site performance tuning** guide
  - Requires testing performance across multiple sites

- [ ] **Custom ERPNext module for Perpaxis** (if doing Perpaxis-specific customizations)
  - E.g., Perpaxis Module for custom verticals

- [ ] **Integration with external systems** (CRM, HRIS, ERP)
  - E.g., Webhook and API patterns for Perpaxis integrations

---

## Approval Checklist

**Before starting Phase 1, get approval on:**

- [ ] **Frappe Press vs. self-managed Frappe?**
  - Decision impacts `press-operations.md` scope
  - If Press: Include Press API patterns
  - If self-managed: Focus on bench, Docker, Kubernetes patterns

- [ ] **Multi-tenancy strategy: DNS, IP, or other?**
  - Decision impacts `multi-tenancy.md` examples
  - Affects site provisioning scripts

- [ ] **Custom app per vertical or shared?**
  - Decision impacts `vertical-architecture.md`
  - Affects app dependency management

- [ ] **Data isolation: Database-level or application-level?**
  - Decision impacts `tenant-isolation.md` patterns
  - Affects query scoping strategy

- [ ] **Team training cadence: Scheduled or on-demand?**
  - Decision impacts Phase 5 timeline
  - Affects knowledge base scope

- [ ] **Budget for skill maintenance: Who owns it?**
  - Decision impacts long-term viability
  - Affects update frequency

---

## Sign-Off

**Phase 1 approval:**
- [ ] Anand (Pervaxis CTO)
- [ ] Team Lead (Engineering)
- [ ] Product (Requirements clarity)

**Phase 4 approval (before team rollout):**
- [ ] Anand (Perpaxis CTO)
- [ ] Security (Data isolation review)
- [ ] Ops (Press API security review if applicable)

---

## Notes & Contingencies

### If Public Skills Become Outdated
- **Action:** Fork to our repository; maintain our own version
- **Timeline:** Plan 1–2 hours/month for maintenance
- **Trigger:** Frappe version bump, deprecation warning, test failure

### If Team Adoption is Low
- **Action:** Schedule monthly "skill of the week" sessions
- **Action:** Add skill recommendations to code review (pre-generated code)
- **Action:** Collect blockers; iterate on UX

### If Validation Harness Breaks
- **Action:** Temporarily disable broken check; create issue to fix
- **Action:** Add human review step before re-enabling
- **Impact:** Can still use skills; just manual verification

### If Multi-Site Testing Proves Infeasible Locally
- **Action:** Move CI/CD validation to cloud (Frappe Press staging environment)
- **Action:** Trigger validation on PR, not on every commit
- **Impact:** Longer feedback loop; worth it if local env unstable

---

## Timeline Summary

| Phase | Duration | Key Deliverables |
|-------|----------|------------------|
| 1: Foundation | 2 weeks | Public skills installed, Perpaxis skeleton created |
| 2: Core Skills | 2 weeks | Vertical architecture, tenant isolation, CRM↔HRMS patterns |
| 3: Testing & Ops | 2 weeks | Test harness, Press operations, CI/CD |
| 4: Validation | 2 weeks | Validation against docs + live instances |
| 5: Handover | 1+ weeks | Team training, knowledge base, long-term maintenance |
| **Total** | **9 weeks** | **Production-ready Frappe specialist agent** |

---

## See Also

- Main assessment: `docs/FRAPPE_SPECIALIST_ASSESSMENT.md`
- Quick reference: `docs/FRAPPE_SKILLS_QUICK_REFERENCE.md`
- Repository evaluation: Section 1 of assessment
- Gap analysis: Section 2 of assessment
- Architecture: Section 3 of assessment

