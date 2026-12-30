# Frappe Specialist Skills – Executive Summary

## Overview

We've completed a comprehensive evaluation of four public Frappe/ERPNext AI agent skill repositories. **Result: Strong reuse opportunity with strategic custom development.**

This summary is for decision-makers. See companion documents for details:
- **Full assessment:** `FRAPPE_SPECIALIST_ASSESSMENT.md`
- **Quick reference:** `FRAPPE_SKILLS_QUICK_REFERENCE.md`
- **Implementation checklist:** `FRAPPE_SKILLS_IMPLEMENTATION_CHECKLIST.md`

---

## The Problem We're Solving

Building on Frappe is powerful but has a steep learning curve. Without domain-specific guidance, AI agents (and developers) produce code that:
- Works locally but fails in production (permission scoping, multi-tenancy)
- Violates Frappe conventions (uses deprecated APIs, wrong hooks)
- Doesn't scale to multi-site, multi-app architecture (Perpaxis's model)
- Needs manual code review and redesign (expensive, slow)

**Goal:** Give our team an AI pair-programmer that already knows Frappe + Perpaxis architecture patterns.

---

## What We Found

We evaluated 4 public skill repositories:

| Repository | Skills | Coverage | Recommendation | Why |
|-----------|--------|----------|-----------------|-----|
| **Impertio-Studio/Frappe_Claude_Skill_Package** | 61 | Frappe framework 95% | PRIMARY ✅ | Comprehensive, well-organized, actively maintained |
| **venetanji/erpnext-skills** | 1 core + refs | ERPNext domain | ESSENTIAL ✅ | Only source for ERPNext business knowledge |
| **sbknext/forge-frappe-skill** | 480 ref | Aggregated | REFERENCE | Useful for deep lookups, MCP integration |
| **esafwan/frappe-skillhq** | 69 | Frappe framework | SECONDARY | Overlaps with Impertio; tools category useful |

**Bottom line:** Use Impertio + venetanji as foundation; build Perpaxis-specific skills on top.

---

## Critical Gaps

No existing skill repository covers:

1. **Multi-tenancy architecture** (each vertical is isolated site)
2. **Multi-app sites** (CRM + HRMS on shared infrastructure)
3. **Tenant data isolation** (query scoping, masking, audit)
4. **CRM ↔ HRMS integration** (cross-module workflows)
5. **Frappe Press cloud operations** (site provisioning, monitoring)
6. **Multi-site testing** (tenant isolation validation)

These are **critical for Perpaxis** but not relevant to generic Frappe consultants.

---

## Proposed Solution: Strategic Reuse + Minimal Extension

```
┌──────────────────────────────────────────┐
│ Kiro Frappe-Capable via:                 │
├──────────────────────────────────────────┤
│ 1. Impertio (61 skills) - Direct reuse   │ Frappe framework
│ 2. venetanji (domain refs) - Direct reuse│ ERPNext business modules
│ 3. Perpaxis Extensions ONLY              │ Multi-tenancy patterns
│    (gap-filling, not duplication)        │ Tenant isolation
│                                          │ CRM↔HRMS integration
│                                          │ Press operations
└──────────────────────────────────────────┘
```

**Keep existing skills intact.** Avoid rebuilding or forking. Perpaxis extensions are small, focused reference docs only:
- Multi-tenancy architecture (1 reference)
- Tenant isolation patterns (1 reference)
- CRM ↔ HRMS workflows (1 reference)
- Frappe Press operations (1 reference)
- Multi-site testing patterns (1 reference)

**Integration strategy:**
- Clone Impertio + venetanji into `.kiro/skills/frappe/` as-is
- Create `.kiro/steering/frappe-skills.md` routing index
- Add 5 small Perpaxis extension docs (not full skill pack)
- Route tasks to public skills first; only use extensions for Perpaxis-specific gaps

---

## Expected Impact

**Before:** Building a feature takes days. Code needs review for Frappe patterns, multi-tenancy, isolation. Team learns Frappe by trial and error.

**After:**
- Features built in hours (agent generates correct code)
- Multi-site test suite catches isolation issues automatically
- Team doesn't memorize Frappe internals (agent is authoritative reference)
- New verticals launch faster (architecture patterns proven)
- Fewer production issues (validation harness detects anti-patterns pre-deploy)

**Metrics to track:**
- Developer velocity (days to feature → hours to feature)
- Production incidents related to Frappe (expect 50%+ reduction)
- Code review time (less back-and-forth)
- Onboarding time for new Frappe developers

---

## Implementation Timeline

| Phase | Duration | What's Built |
|-------|----------|-------------|
| 1: Foundation | 2 weeks | Public skills installed; Perpaxis skeleton |
| 2: Core skills | 2 weeks | Architecture, isolation, CRM↔HRMS patterns |
| 3: Testing & Ops | 2 weeks | Multi-site tests, Press operations, CI/CD |
| 4: Validation | 2 weeks | Tested against docs + live instances |
| 5: Handover | 1+ weeks | Team training, knowledge base |
| **Total** | **9 weeks** | **Production-ready agent** |

**Cost:** ~1 FTE for 9 weeks (mostly Phase 2–4 development + validation).

---

## Licensing & Attribution

| Repo | License | Required | Effort |
|------|---------|----------|--------|
| Impertio | LGPL v3 | Yes | Add to docs |
| venetanji | MIT | Recommended | Add to docs |
| sbknext | MIT | Only if corpus used | Add to docs |
| esafwan | MIT | Only if reused | Add to docs |

**Action:** Add `docs/ACKNOWLEDGMENTS.md` crediting each. LGPL compliance is minimal (no source code changes, attribution only).

---

## Key Decisions Needed

Before starting implementation, confirm with team:

1. **Frappe Press vs. self-managed?**
   - Affects scope of `press-operations.md`

2. **Multi-tenancy strategy (DNS, IP, other)?**
   - Affects site provisioning patterns

3. **Custom app per vertical or shared?**
   - Affects architecture patterns

4. **Data isolation (database or application level)?**
   - Affects query scoping strategy

5. **Team training cadence (scheduled or on-demand)?**
   - Affects Phase 5 timeline

---

## Success Criteria

We'll know this is working when:

✅ **Team doesn't memorize Frappe internals** – they ask the agent  
✅ **CI/CD catches isolation issues** – multi-site tests validate tenant boundaries  
✅ **New verticals launch faster** – from spec to live in days, not weeks  
✅ **Fewer production issues** – agent catches anti-patterns before deploy  
✅ **Skills stay current** – validation harness detects drift from official docs  
✅ **Skills are reused** – agent invocations consistent across team  

---

## Risk Mitigation

| Risk | Mitigation |
|------|-----------|
| Public skills become outdated | Fork to our repo; plan 1–2 hrs/month maintenance |
| Team adoption is low | Monthly "skill of week" sessions; integrate into code review |
| Validation harness breaks | Temporarily disable check; manual review while fixing |
| Multi-site testing infeasible locally | Move to cloud (Frappe Press staging); accept longer CI feedback |
| Multi-tenancy architecture proves fragile | Phase 2 validation catches design flaws early; redesign before team adoption |

---

## Next Steps

**Immediate (this week):**
1. Review this summary + full assessment with team
2. Confirm answers to 5 key decisions (above)
3. Approve implementation timeline + budget (1 FTE, 9 weeks)
4. Identify champion to lead Phase 1 (skill installation)

**Week 1–2 (Phase 1):**
1. Clone public skill repos
2. Create Perpaxis skill skeleton
3. Set up Kiro steering config
4. Document multi-tenancy reference

**Ongoing:**
1. Validation harness detects drift
2. Team provides feedback
3. Skills maintained + updated

---

## Questions?

- **Why layered?** Avoids duplicating work; public skills are good, we just need Perpaxis-specific patterns.
- **Why not build from scratch?** Unnecessary risk; Impertio + venetanji are battle-tested by hundreds of users.
- **Can we use just Impertio?** No. Missing ERPNext domain knowledge (accounting, CRM, HR) and multi-tenancy patterns.
- **Will the agent replace developers?** No. It's a pair-programmer. Developers still review, design, decide. Agent generates correct code faster.
- **How do we keep skills current?** Validation harness + CI/CD detect drift. Maintenance burden: ~1–2 hrs/month.

---

## See Also

- **Full assessment:** `FRAPPE_SPECIALIST_ASSESSMENT.md` (11 sections, 150+ lines)
- **Quick reference:** `FRAPPE_SKILLS_QUICK_REFERENCE.md` (Decision tree + skill index)
- **Implementation checklist:** `FRAPPE_SKILLS_IMPLEMENTATION_CHECKLIST.md` (Week-by-week tasks)
- **Repository links:**
  - https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package
  - https://github.com/venetanji/erpnext-skills
  - https://github.com/sbknext/forge-frappe-skill
  - https://github.com/esafwan/frappe-skillhq

