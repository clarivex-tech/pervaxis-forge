# Core Sub-Module Structure Update

**Date**: 2026-01-26  
**Change**: Tasks/ → Core/ (universal naming)  
**Files Updated**: 6  
**Status**: ✅ Complete

---

## What Changed

Replaced **Tasks/** with **Core/** as the universal sub-module folder name for all BFF domains.

**Before (Option 1 - Ambiguous)**:
```
Domains/Employees/
├── EmployeesModule.cs
└── Tasks/              ← Specific to Workspace
    ├── Controllers/
    └── ...
```

**After (Option 3 - Universal)**:
```
Domains/Employees/
├── EmployeesModule.cs
└── Core/               ← Universal name for primary feature
    ├── Controllers/
    └── ...

Domains/Workspace/
├── WorkspaceModule.cs
├── Core/               ← Primary feature
│   ├── Controllers/
│   └── ...
├── Absences/           ← Future sub-modules
│   ├── Controllers/
│   └── ...
└── TimeOff/
    ├── Controllers/
    └── ...
```

---

## Why Core/

✅ **Universal**: Same name for all primary features  
✅ **Scalable**: New sub-modules can be added next to Core/ (Absences/, TimeOff/, etc.)  
✅ **Clear intent**: Core = essential feature, others are add-ons  
✅ **Predictable**: Generators always know to use Core/

---

## Files Updated

| File | Changes | Status |
|------|---------|--------|
| `.kiro/steering/print-full-stack-generator.md` | Tasks/ → Core/ (domain structure rule) | ✅ |
| `docs/BFF_DOMAIN_PATTERN_REFERENCE.md` | All folder trees, namespaces, examples | ✅ |
| `docs/FULLSTACK_GENERATOR_VALIDATION_CHECKLIST.md` | Issue #0 validation checks | ✅ |
| `docs/BFF_GENERATOR_INSTRUCTIONS.md` | Section 1 (directory structure, templates, examples) | ✅ |
| `docs/BFF_GENERATOR_LEARNINGS.md` | Critical Learning section | ✅ |
| `.kiro/agents/print-full-stack-generator-orchestrator.md` | Phase 4 validations | ✅ |

---

## Specific Changes

### File 1: Steering
**Location**: `.kiro/steering/print-full-stack-generator.md`

```diff
- Directory pattern: `Domains/{Domain}/Tasks/{Controllers,Services,Data,...}/`
- Test: Check domain root has `{Domain}Module.cs` file and Tasks/ subfolder exists

+ Directory pattern: `Domains/{Domain}/Core/{Controllers,Services,Data,...}/`
+ Test: Check domain root has `{Domain}Module.cs` file and Core/ sub-module exists
```

---

### File 2: Reference Documentation
**Location**: `docs/BFF_DOMAIN_PATTERN_REFERENCE.md`

**Changes**:
- Updated all 3 folder hierarchy diagrams (Tasks/ → Core/)
- Updated section "2. Core Sub-Module" (was "2. Tasks Subfolder")
- Updated all 10+ file path references in examples
- Updated Rule 2 description: "Core Sub-Module MUST Exist"
- Updated namespaces in all code examples:
  ```csharp
  // Before
  namespace Pervaxis.Fit.FiatPuntoApi.Domains.Employees.Tasks.Controllers
  
  // After
  namespace Perpaxis.Fit.FiatPuntoApi.Domains.Employees.Core.Controllers
  ```
- Updated section "Comparison: Wrong vs Right" with new folder structure

---

### File 3: Validation Checklist
**Location**: `docs/FULLSTACK_GENERATOR_VALIDATION_CHECKLIST.md`

**Changes**:
- Updated Issue #0 title and description
- Updated validation checks (look for Core/ instead of Tasks/)
- Updated success criteria text
- All validation steps now reference Core/

---

### File 4: BFF Generator Instructions
**Location**: `docs/BFF_GENERATOR_INSTRUCTIONS.md`

**Changes**:
- Updated section 1 title: "1. Domain Structure (MANDATORY)"
- Updated directory structure diagram (all Tasks/ → Core/)
- Updated Module.cs example namespaces
- Updated directory creation script (mkdir Tasks/ → mkdir Core/)
- Updated section 1.3 heading: "1.3 Directory Creation"

---

### File 5: BFF Generator Learnings
**Location**: `docs/BFF_GENERATOR_LEARNINGS.md`

**Changes**:
- Updated "Critical Learning" section explanation
- Updated reference to Core/ pattern
- Updated all namespace examples (Tasks. → Core.)

---

### File 6: Orchestrator Agent
**Location**: `.kiro/agents/print-full-stack-generator-orchestrator.md`

**Changes**:
- Updated Stage 3 validation checks (look for Core/)
- Updated validation framework description

---

## Validation

All 6 files now consistently use **Core/** instead of **Tasks/**.

**Verify**:
```powershell
# Should find 0 results (no Tasks/ references)
Get-ChildItem -Path "c:\Anand\Clarivex\Pervaxis\Code\pervaxis-forge" -Recurse -Include "*.md" | 
  Select-String "Domains.*Tasks/" | 
  Where-Object { $_.Path -notmatch "BFF_DOMAIN_STRUCTURE_FIX_SUMMARY" }
```

---

## Next Generation

When you next invoke `print-full-stack-generator`:

1. Sub-agent reads steering file
   - Sees: `Domains/{Domain}/Core/`
2. Sub-agent generates code
   - Creates `EmployeesModule.cs` at root
   - Creates `Core/` sub-module with all subdirectories
3. Sub-agent validates
   - Checks `Core/` exists
   - Checks subdirectories populated
   - All validation checks reference `Core/`
4. Code delivered with proper structure

---

## Example Structure After Next Generation

```
Domains/Employees/
├── EmployeesModule.cs                           ← Domain orchestrator
└── Core/                                         ← Primary feature sub-module
    ├── Controllers/EmployeesController.cs
    ├── Services/
    │   ├── IEmployeeService.cs
    │   └── EmployeeService.cs
    ├── Data/
    │   ├── Repositories/
    │   │   ├── IEmployeeRepository.cs
    │   │   └── EmployeeRepository.cs
    │   ├── Entities/Employee.cs
    │   └── Configurations/EmployeeConfiguration.cs
    ├── Contracts/
    │   ├── Requests/
    │   │   ├── CreateEmployeeRequest.cs
    │   │   └── UpdateEmployeeRequest.cs
    │   └── Responses/
    │       ├── EmployeeResponse.cs
    │       └── EmployeePageResponse.cs
    ├── Constants/EmployeeConstants.cs
    └── Validators/
        ├── CreateEmployeeValidator.cs
        └── UpdateEmployeeValidator.cs
```

---

## Migration Path (For Existing Code)

If you have existing BFF modules using Tasks/:

1. Rename `Tasks/` → `Core/`
2. Update all namespace references: `.Tasks.` → `.Core.`
3. Update Module.cs imports
4. Test build

---

## Success Criteria

✅ All 6 documentation files updated  
✅ Tasks/ replaced with Core/ everywhere  
✅ Namespaces updated consistently  
✅ Validation checks updated  
✅ Next generation will use Core/  

---

**Update Complete** ✅  
**Ready for Next Full-Stack Generation** ✅
