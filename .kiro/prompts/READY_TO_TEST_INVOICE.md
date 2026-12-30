# Ready to Test: Invoice Module Generation

**Status**: ✅ All preparation complete  
**Date**: 2026-01-26  
**Next**: Copy the prompt below and invoke the sub-agent

---

## What We've Done

1. ✅ Analyzed UI structure (Workspace + Employees)
2. ✅ Established universal pattern (works for 1 entity OR 50+ entities)
3. ✅ Updated documentation (7 reference + validation docs)
4. ✅ Created 4-parameter prompt template
5. ✅ Defined 36 validation rules (11 BFF + 25 UI)
6. ✅ Removed hardcoded paths from all prompts

**Ready to test**: Invoice module generation

---

## The Test Prompt

Copy this exact prompt and invoke `print-full-stack-generator`:

```
Generate a full-stack module for Perpaxis Forge (Invoice Management).

PARAMETERS:
- UI_REPO_PATH: C:\Anand\Clarivex\Pervaxis\Forge\punto-frontend
- BFF_REPO_PATH: C:\Anand\Clarivex\Pervaxis\Forge\print-repos
- MODULE_NAME: invoices
- FIELDS_SPEC:
  Entity: Invoice
  Fields:
    - id: string (readonly, auto-generated)
    - amount: number (required, >0)
    - description: string (required, max 500)
    - status: enum['pending','paid','overdue'] (required)
    - dueDate: Date (required)
    - clientName: string (required)
    - notes: string (optional)
  Features: list, create, edit, delete, pagination

REQUIREMENTS:
1. UI: Universal domain pattern
   - Create domains/invoices/ folder
   - Structure: invoices/ entity + config files + shared/components/
   - 20 files total
   - Reference: docs/UI_DOMAIN_PATTERN_REFERENCE.md

2. BFF: Module.cs + Core/ pattern
   - Create Domains/Invoices/ folder
   - InvoicesModule.cs at root (IDomainModule)
   - All features in Core/ subfolders
   - Reference: docs/BFF_DOMAIN_PATTERN_REFERENCE.md

3. Database: EF Core migration
   - Migration for invoices table
   - InvoiceConfiguration.cs (IEntityTypeConfiguration)

4. Validation: Run ALL checks
   - Run pre-delivery checks from docs/FULLSTACK_GENERATOR_VALIDATION_CHECKLIST.md
   - All 36 checks MUST PASS before returning code
   - Do NOT return if any check fails

5. Builds:
   - UI: npm run domains:prepare && npm run build (0 errors)
   - BFF: dotnet build (0 errors)
   - Report build results

DELIVERABLES:
- Complete UI domain (20 files)
- Complete BFF domain (Module.cs + Core/)
- Database migration
- Build verification results
- Validation checklist results (all 36 pass)
- Ready-to-use code
```

---

## What to Expect

**Sub-agent will auto-detect:**
- Namespace from BFF .csproj (e.g., `Perpaxis.Fit.FiatPuntoApi`)
- DbContext class and namespace
- CORS origin from appsettings.Development.json
- NuGet package versions
- npm package versions

**Sub-agent will create:**
- 20 UI files in `domains/invoices/`
- Module.cs + Core/ BFF structure
- Database migration file
- All with proper headers, naming, structure

**Sub-agent will validate:**
- Run all 36 checks
- Run builds
- Report any failures (stop if failures found)
- Return only if all pass

---

## Success Indicators

After sub-agent completes:

✅ **UI files**: 20 files in `domains/invoices/`  
✅ **BFF files**: InvoicesModule.cs + Core/ structure  
✅ **DB migration**: File created for invoices table  
✅ **Validation**: 36/36 checks pass  
✅ **UI build**: `npm run domains:prepare && npm run build` → success  
✅ **BFF build**: `dotnet build` → success  

---

## If Validation Fails

**Rule**: Sub-agent MUST NOT return code that fails validation.

Sub-agent will:
1. Identify which check failed
2. Apply fix immediately
3. Re-run failed check
4. Only return when all pass

**You should NOT**: Accept code with validation failures.

---

## After Generation

1. **Review generated files**
   - UI: Check structure matches `docs/UI_DOMAIN_PATTERN_REFERENCE.md`
   - BFF: Check Module.cs + Core/ present

2. **Verify builds**
   - UI: `npm run domains:prepare && npm run build` (should still pass)
   - BFF: `dotnet build` (should still pass)

3. **Test in browser** (optional for now)
   - Navigate to `http://localhost:4203/invoices/list`
   - Should show empty invoice list

4. **Create PR** (after all tests pass)
   - Follow `docs/DEVELOPER_PROTOCOL.md`
   - Branch: `feature/invoices`
   - Title: `feat(invoices): add invoice management module`

---

## Reference Docs

**Before running test, review these:**
- `docs/UI_DOMAIN_PATTERN_REFERENCE.md` — What the UI should look like
- `docs/BFF_DOMAIN_PATTERN_REFERENCE.md` — What the BFF should look like
- `docs/FULLSTACK_GENERATOR_VALIDATION_CHECKLIST.md` — All 36 validation checks
- `.kiro/steering/print-full-stack-generator.md` — Steering file (what sub-agent follows)

---

## Ready?

Yes. Copy the prompt above and invoke:

```
Invoke sub-agent: print-full-stack-generator
Prompt: [Copy from "The Test Prompt" section above]
```

---

**Next**: Run the test, review results, push changes.
