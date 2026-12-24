# Frappe Specialist Skills Routing

This steering file auto-loads Frappe/ERPNext skills when working on tasks in the Pervaxis Forge repository.

## Overview

When you request a Frappe-related task in Kiro, this routing file enables automatic skill loading:

1. **Impertio Frappe Package** (61 core skills) — syntax, patterns, common tasks
2. **venetanji ERPNext Domain** — domain-specific workflows, CRM/HRMS knowledge
3. **Pervaxis Extensions** — multi-tenancy, tenant isolation, Pervaxis-specific patterns

## Setup on a New Machine

**One-time setup (required on each machine):**

```bash
# Create Kiro skills directory
mkdir -p ~/.kiro/skills/frappe
cd ~/.kiro/skills/frappe

# Clone public Frappe skill packages
git clone https://github.com/Impertio-Studio/Frappe_Claude_Skill_Package.git impertio
git clone https://github.com/venetanji/erpnext-skills.git erpnext-domain

# Symlink Pervaxis docs (macOS/Linux)
ln -s /path/to/pervaxis-forge/docs pervaxis

# Or on Windows (run PowerShell as Administrator)
$pervaximPath = "C:\path\to\pervaxis-forge\docs"
New-Item -ItemType SymbolicLink -Path "$env:USERPROFILE\.kiro\skills\frappe\pervaxis" -Target $pervaximPath -Force
```

After this one-time setup, Kiro will automatically find all Frappe skills for this repository.

## Skill Loading Rules

### When to Auto-Load

Kiro auto-loads Frappe skills when your request contains any of these keywords:

- **Frappe** (DocType, site, bench, Frappe app development)
- **ERPNext** (ERP workflow, CRM, HRMS, Selling, Buying, Stock)
- **CRM** (Lead, Opportunity, Quotation, Sales Order, Customer)
- **HRMS** (Employee, Attendance, Payroll, Leave, Shift)
- **Frappe site** (provisioning, Press, multi-site)
- **multi-tenant** (tenant isolation, data masking, site separation)
- **Bench config** (Frappe framework configuration)
- **DocType** (custom document types)
- **Whitelisted methods** (Frappe API endpoints)

### Skill Loading Order

Skills load in this priority order:

1. **Perpaxis extensions** (most specific to this project)
2. **venetanji ERPNext domain** (domain knowledge)
3. **Impertio Frappe Package** (foundational syntax and patterns)

This ensures project-specific patterns take precedence over generic Frappe knowledge.

## Example Requests

**Request:** "Build a CRM integration for Pervaxis"
- Auto-loads: `/pervaxis/multi-tenancy` + `/pervaxis/crm-hrms-integration` + `/erpnext-domain/selling-crm` + `/impertio/frappe-impl-workflow`

**Request:** "Add multi-site testing to Pervaxis Press"
- Auto-loads: `/pervaxis/multi-site-testing` + `/pervaxis/press-operations` + `/impertio/frappe-testing-unit`

**Request:** "Create a custom DocType with tenant isolation"
- Auto-loads: `/pervaxis/tenant-isolation` + `/impertio/frappe-syntax-doctypes` + `/impertio/frappe-impl-controllers`

**Request:** "Set up Frappe site provisioning"
- Auto-loads: `/pervaxis/press-operations` + `/impertio/frappe-core-api`

## Reference Docs

For detailed guidance on which skills to use, see:

- `docs/FRAPPE_SKILLS_QUICK_REFERENCE.md` — Quick lookup by task type
- `docs/FRAPPE_SKILLS_IMPLEMENTATION_CHECKLIST.md` — Implementation patterns for Perpaxis

## Architecture

```
Pervaxis Forge (this repo)
├── .kiro/steering/frappe-skills.md (this file)
│   └── Auto-loads skills when keywords detected
├── docs/
│   ├── FRAPPE_SKILLS_QUICK_REFERENCE.md (which skill for what task)
│   └── FRAPPE_SKILLS_IMPLEMENTATION_CHECKLIST.md (how to implement)
│
Your Local Machine (~/.kiro/skills/frappe/)
├── impertio/ (61 Frappe core skills)
├── erpnext-domain/ (ERPNext domain knowledge)
└── pervaxis/ (symlink to this repo's docs/)
```

When you request a task, Kiro:
1. Reads this steering file
2. Detects keywords in your request
3. Auto-loads matching skills from `~/.kiro/skills/frappe/`
4. References `docs/FRAPPE_SKILLS_*.md` for Perpaxis patterns
5. Generates code with all best practices enforced

## For New Team Members

**Joining the team? Follow this onboarding:**

1. Clone `pervaxis-forge` repo
2. Run the one-time setup above (`mkdir ~/.kiro/skills/frappe` + clone 2 repos)
3. Open any file in Perpaxis Forge and request a Frappe task
4. Kiro auto-loads all skills — no manual configuration needed

## Troubleshooting

**Q: Frappe skills not loading?**
- Verify: `~/.kiro/skills/frappe/impertio/` and `~/.kiro/skills/frappe/erpnext-domain/` exist
- Check: Symlink to `perpaxis` points to the correct `docs/` path
- Restart: Kiro IDE or CLI after creating symlink

**Q: Skills loading but not Perpaxis patterns?**
- Ensure symlink is correct: `ls -la ~/.kiro/skills/frappe/perpaxis`
- Verify: `FRAPPE_SKILLS_QUICK_REFERENCE.md` exists in the symlink target

**Q: Different results on different machines?**
- Ensure all machines have the same public skill repos cloned
- Verify symlink paths are correct for each OS (Windows/macOS/Linux)
- Check: `.kiro/steering/frappe-skills.md` is the same (pulled from develop)

## Updates

This steering file is committed to the `develop` branch. When updated:

1. Pull latest from `develop`
2. Kiro auto-detects the updated steering rules
3. No manual skill re-installation needed

---

**Last updated:** December 2026
**Repository:** https://github.com/clarivex-tech/pervaxis-forge
**Related PRs:** #480 (Frappe specialist skills), #482 (Steering configuration)
