# Frappe Specialist Skills – Documentation Index

**Complete assessment and implementation guide for building a Perpaxis Frappe Specialist Agent/Skill.**

This folder contains the full investigation, recommendations, and actionable implementation plan. Start here and follow the links based on your role.

---

## 📋 For Decision-Makers (Start Here)

**Read first:** `FRAPPE_SPECIALIST_SUMMARY.md` (5 min)
- Executive overview
- What we found
- Proposed solution
- Timeline and cost
- Key decisions needed
- Success metrics

**Then read:** `FRAPPE_PUBLIC_SKILLS_CATALOG.md` (10 min)
- Detailed breakdown of each public repository
- Comparison matrix
- Installation instructions
- Licensing notes

---

## 🏗️ For Architects & Team Leads

**Full assessment:** `FRAPPE_SPECIALIST_ASSESSMENT.md` (60 min)
1. **Repository Evaluation** – Quality, coverage, licensing, compatibility (Section 1)
2. **Gap Analysis** – What's missing for Perpaxis (Section 2)
3. **Proposed Architecture** – Layered design (Section 3)
4. **Integration Strategy** – How to wire skills into Kiro (Section 4)
5. **Knowledge Validation** – Testing against docs + live instances (Section 5)
6. **Implementation Roadmap** – Phases 1–5 (Section 6)
7. **Recommended Skills** – Which to reuse (Section 7)
8. **Licensing & Attribution** (Section 8)
9. **Known Gaps & Future Work** (Section 9)
10. **Quick Start for Developers** (Section 10)
11. **Success Metrics** (Section 11)
12. **Repository Comparison Matrix** (Appendix)

**Implementation checklist:** `FRAPPE_SKILLS_IMPLEMENTATION_CHECKLIST.md` (30 min)
- Week-by-week tasks (Phases 1–5)
- Approval checklist
- Contingency plans
- Timeline summary

---

## 👨‍💻 For Developers (Daily Use)

**Quick reference guide:** `FRAPPE_SKILLS_QUICK_REFERENCE.md` (5–10 min lookup)
- **At a Glance** – Which skill to load for your task
- **Skill Index by Category** – All 60+ skills organized
- **ERPNext Domain Skills** – Accounting, Selling, Buying, Stock, HR
- **Perpaxis Custom Skills** – Multi-tenancy, isolation, testing
- **Common Workflows** – Pre-built skill chains
- **Troubleshooting** – What to do when stuck

**When in doubt:** Load `/frappe-agent-interpreter` and describe your task. The agent will recommend skills.

---

## 🔍 For Skill Maintainers (Ongoing)

**Public skills catalog:** `FRAPPE_PUBLIC_SKILLS_CATALOG.md` (20 min reference)
- Detailed specs for each of 4 repositories
- Coverage breakdown
- Strengths & weaknesses
- Installation instructions
- License attribution templates
- Maintenance plan (monthly, quarterly, annual)

**Full assessment, Section 5:** `FRAPPE_SPECIALIST_ASSESSMENT.md` (Knowledge Validation)
- Three-level validation strategy
- Automated validation harness (Python)
- CI/CD integration (GitHub Actions)
- How to run validation locally

---

## 📊 Document Overview

| Document | Purpose | Audience | Duration |
|----------|---------|----------|----------|
| `FRAPPE_SPECIALIST_SUMMARY.md` | Executive decision brief | Leadership, PMs | 5 min |
| `FRAPPE_SPECIALIST_ASSESSMENT.md` | Full technical assessment | Architects, team leads | 60 min |
| `FRAPPE_SKILLS_IMPLEMENTATION_CHECKLIST.md` | Actionable task list | Implementers | 30 min |
| `FRAPPE_SKILLS_QUICK_REFERENCE.md` | Developer lookup table | Developers (daily) | 5–10 min |
| `FRAPPE_PUBLIC_SKILLS_CATALOG.md` | Detailed skill specs | Maintainers, architects | 20 min |

---

## 🎯 Key Takeaways

### The Recommendation
✅ **Use Impertio + venetanji as foundation; build Perpaxis-specific skills on top**

| Skill Pack | Reuse | Why |
|-----------|-------|-----|
| Impertio-Studio/Frappe_Claude_Skill_Package | YES | 61 comprehensive skills; best-organized; active maintenance |
| venetanji/erpnext-skills | YES | ONLY source for ERPNext domain knowledge |
| sbknext/forge-frappe-skill | REFERENCE | Use for deep lookups; MCP integration optional |
| esafwan/frappe-skillhq | SECONDARY | Tools category; comparison checking |

### The Gap
❌ **No existing skills cover:**
- Multi-tenancy (each vertical = isolated site)
- Multi-app sites (CRM + HRMS on shared infrastructure)
- Tenant data isolation (query scoping, masking, audit)
- CRM ↔ HRMS integration workflows
- Frappe Press cloud operations
- Multi-site testing & validation

### The Plan
**Layered architecture:** Public skills (foundation) + Perpaxis custom skills (vertical-specific)

**Timeline:** 9 weeks to production

**Effort:** ~1 FTE for development + validation

### The Impact
- ✅ Features built in hours (not days)
- ✅ Automatic multi-site test validation
- ✅ Team doesn't memorize Frappe internals
- ✅ Faster vertical launches
- ✅ Fewer production issues

---

## 🚀 Quick Start: What To Do Next

### This Week
1. **Review** `FRAPPE_SPECIALIST_SUMMARY.md` with leadership
2. **Answer** 5 key decisions (Frappe Press? Multi-tenancy strategy? Etc.)
3. **Approve** timeline + 1 FTE budget for 9 weeks
4. **Assign** champion for Phase 1 (skill installation)

### Week 1–2 (Phase 1)
1. Clone 3 public skill repos into `~/.kiro/skills/frappe/`
2. Create `.kiro/steering/frappe-skills.md` routing config
3. Create Perpaxis skill skeleton directory
4. Document multi-tenancy reference patterns

### Week 3+ (Phases 2–5)
1. **Phase 2:** Write core Perpaxis skills (vertical architecture, tenant isolation, CRM↔HRMS)
2. **Phase 3:** Build testing infrastructure (multi-site harness, CI/CD)
3. **Phase 4:** Validate all skills against docs + live instances
4. **Phase 5:** Train team, create knowledge base, establish maintenance

---

## 📞 Questions Answered

**Q: Why layered architecture?**  
A: Avoids duplicating work. Impertio + venetanji are battle-tested; we just need Perpaxis-specific patterns.

**Q: Why not build from scratch?**  
A: Unnecessary risk. We'd duplicate 61 skills that are already proven.

**Q: Can we use just Impertio?**  
A: No. Missing ERPNext domain knowledge and multi-tenancy patterns (critical for Perpaxis).

**Q: Will the agent replace developers?**  
A: No. It's a pair-programmer. Developers still review, design, decide. Agent generates correct code faster.

**Q: What if public skills become outdated?**  
A: Fork to our repo; plan 1–2 hrs/month maintenance. Validation harness detects drift automatically.

**Q: How long to implement?**  
A: 9 weeks, ~1 FTE. Phased rollout: foundation (2 weeks) → skills (2 weeks) → testing (2 weeks) → validation (2 weeks) → handover (1+ weeks).

**Q: What's the licensing burden?**  
A: Minimal. Impertio is LGPL v3 (requires attribution). Others are MIT. Add `docs/ACKNOWLEDGMENTS.md` and you're done.

---

## 🔗 Related Links

**Public Skills (GitHub):**
- Impertio: https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package
- venetanji: https://github.com/venetanji/erpnext-skills
- sbknext: https://github.com/sbknext/forge-frappe-skill
- esafwan: https://github.com/esafwan/frappe-skillhq

**Official Documentation:**
- Frappe Framework: https://docs.frappe.io/framework/
- ERPNext: https://docs.frappe.io/erpnext/

**Perpaxis Repository:**
- Main: https://github.com/Perpaxis/Code/pervaxis-forge

---

## 📝 Document Maintenance

**Last Updated:** 2026-01-20  
**Status:** ✅ Assessment complete; awaiting implementation approval  
**Next Review:** After Phase 1 completion (Week 2)

**Owners:**
- Assessment: Kiro (AI assistant)
- Implementation: TBD (team assignment)
- Maintenance: TBD (long-term owner)

---

## 🎓 Learning Path

### New to Frappe?
1. Read Section 2 of `FRAPPE_SPECIALIST_ASSESSMENT.md` (gap analysis)
2. Skim `FRAPPE_PUBLIC_SKILLS_CATALOG.md` (venetanji section)
3. Load `/frappe-agent-interpreter` and ask questions

### Building a custom vertical?
1. Load `/perpaxis-architect` (understand site layout)
2. Load `/erpnext-selling-crm` or `/erpnext-hr-payroll` (domain knowledge)
3. Load `/frappe-impl-controllers` (build custom logic)
4. Use `FRAPPE_SKILLS_QUICK_REFERENCE.md` as lookup table

### Debugging a multi-tenant issue?
1. Load `/perpaxis-tenant-isolation` (understand patterns)
2. Load `/perpaxis-debugger` (multi-site debugging)
3. Use `FRAPPE_SKILLS_QUICK_REFERENCE.md` troubleshooting section

### Operating Frappe Press?
1. Load `/press-operations` (Frappe Press API, site provisioning)
2. Load `/frappe-ops-deployment` (security hardening)
3. Refer to `FRAPPE_PUBLIC_SKILLS_CATALOG.md` (operations skills)

---

## ✅ Sign-Off

**Assessment Status:** ✅ **COMPLETE**

**Recommendation:** ✅ **APPROVED FOR IMPLEMENTATION** (pending team decision)

**Next Step:** Leadership review of `FRAPPE_SPECIALIST_SUMMARY.md` + answer 5 key decisions

---

## 📂 File Structure

```
docs/
├── FRAPPE_SPECIALIST_INDEX.md ................. THIS FILE (you are here)
├── FRAPPE_SPECIALIST_SUMMARY.md .............. Executive summary (5 min read)
├── FRAPPE_SPECIALIST_ASSESSMENT.md ........... Full technical assessment (60 min read)
├── FRAPPE_SKILLS_IMPLEMENTATION_CHECKLIST.md  Week-by-week tasks (30 min read)
├── FRAPPE_SKILLS_QUICK_REFERENCE.md ......... Developer lookup (5–10 min lookup)
└── FRAPPE_PUBLIC_SKILLS_CATALOG.md .......... Detailed skill specs (20 min read)
```

---

## 🎯 Success Criteria

We'll know this initiative is working when:

✅ **Team doesn't memorize Frappe internals** – they ask the agent  
✅ **CI/CD catches isolation issues** – multi-site tests validate tenant boundaries  
✅ **New verticals launch faster** – from spec to live in days, not weeks  
✅ **Fewer production issues** – agent catches anti-patterns before deploy  
✅ **Skills stay current** – validation harness detects drift from official docs  
✅ **Skills are reused** – agent invocations consistent across team  

---

**Ready to get started? Read `FRAPPE_SPECIALIST_SUMMARY.md` next.**

