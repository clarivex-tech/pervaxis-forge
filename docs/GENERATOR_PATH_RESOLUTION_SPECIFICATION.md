# Generator Path Resolution Specification

**Purpose**: Define exact path resolution rules for full-stack generator to prevent intermediate folder creation  
**Scope**: BFF CRUD generator + UI domain generator  
**Status**: MANDATORY - All generators must enforce these rules  
**Last Updated**: 2026-12-28

---

## Overview

The full-stack generator was creating unnecessary intermediate folders (e.g., `perpaxis*`, vertical names) when it should place generated files **directly** in the developer-provided domain paths. This specification defines the exact path resolution algorithm.

---

## Input Specification

Developers MUST provide:

```
BFF_DOMAIN_PATH: Absolute path to Domains folder
  Example: C:\Projects\fiat-punto\src\Perpaxis.Fit.FiatPuntoApi\Domains
  Requirement: Must end with \Domains (or /Domains on Unix)

UI_DOMAIN_PATH: Absolute path to domains folder  
  Example: C:\Projects\fiat-punto-ui\src\app\domains
  Requirement: Must end with \domains (or /domains on Unix)

MODULE_NAME: Entity name (singular or plural)
  Example: products, invoices, workspace
  Requirement: One word, PascalCase or lowercase
```

---

## Path Resolution Algorithm

### BFF Path Resolution

**Input:**
```
BFF_DOMAIN_PATH = "C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains"
MODULE_NAME = "Invoices"
```

**Algorithm:**
```
1. Normalize path
   - bffPath = Normalize(BFF_DOMAIN_PATH)
   - moduleName = Capitalize(MODULE_NAME)  // "Invoices"

2. Construct module root path
   - modulePath = Join(bffPath, moduleName)
   - Result: "C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\Invoices"

3. Create module structure
   - {modulePath}\{moduleName}Module.cs
   - {modulePath}\Core\Controllers\
   - {modulePath}\Core\Services\
   - {modulePath}\Core\Data\
   - {modulePath}\Core\Contracts\
   - {modulePath}\Core\Constants\
   - {modulePath}\Core\Validators\

4. Verify NO intermediate folders
   - Scan {bffPath} for directories
   - Each directory name must be a valid module name (PascalCase)
   - Any name matching pattern ^(perpaxis|fiat-punto|fit|platform|workspace)$
     → FAIL: intermediate folder detected
```

**Output Structure:**
```
C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\
├── Customers\                           ← Module 1
│   ├── CustomersModule.cs              
│   └── Core\
├── Invoices\                            ← Module 2 (from this generation)
│   ├── InvoicesModule.cs
│   └── Core\
│       ├── Controllers\InvoicesController.cs
│       ├── Services\
│       ├── Data\
│       ├── Contracts\
│       ├── Constants\
│       └── Validators\
└── Products\                            ← Module 3
    ├── ProductsModule.cs
    └── Core\
```

---

### UI Path Resolution

**Input:**
```
UI_DOMAIN_PATH = "C:\app\src\app\domains"
MODULE_NAME = "invoices"
```

**Algorithm:**
```
1. Normalize path
   - uiPath = Normalize(UI_DOMAIN_PATH)
   - moduleName = Lowercase(MODULE_NAME)  // "invoices"

2. Construct domain root path
   - domainPath = Join(uiPath, moduleName)
   - Result: "C:\app\src\app\domains\invoices"

3. Create domain structure
   - {domainPath}\domain.json
   - {domainPath}\domain.config.json
   - {domainPath}\routes.ts
   - {domainPath}\README.md
   - {domainPath}\api\
   - {domainPath}\components\
   - {domainPath}\constants\
   - {domainPath}\contracts\
   - {domainPath}\pages\
   - {domainPath}\state\
   - {domainPath}\shared\components\

4. Verify NO intermediate folders
   - Scan {uiPath} for directories
   - Each directory name must be lowercase (domain name)
   - Any name matching pattern ^(perpaxis|fiat-punto|fit|platform|workspace)$
     → FAIL: intermediate folder detected
```

**Output Structure:**
```
C:\app\src\app\domains\
├── customers\                           ← Domain 1
│   ├── domain.json
│   ├── customer\
│   │   ├── api\
│   │   ├── components\
│   │   ├── constants\
│   │   ├── contracts\
│   │   ├── pages\
│   │   ├── state\
│   │   └── shared\components\
│
├── invoices\                            ← Domain 2 (from this generation)
│   ├── domain.json
│   ├── domain.config.json
│   ├── routes.ts
│   ├── README.md
│   ├── invoices\
│   │   ├── api\
│   │   ├── components\
│   │   ├── constants\
│   │   ├── contracts\
│   │   ├── pages\
│   │   ├── state\
│   │   └── shared\components\
│
└── products\                            ← Domain 3
    ├── domain.json
    ├── products\
    │   └── ...
```

---

## Validation Checklist

Before generating any code, the generator MUST verify:

### Pre-Generation Validation

- [ ] `BFF_DOMAIN_PATH` is provided and exists
- [ ] `BFF_DOMAIN_PATH` ends with `\Domains` (not `\Domains\perpaxis-*`)
- [ ] `UI_DOMAIN_PATH` is provided and exists
- [ ] `UI_DOMAIN_PATH` ends with `\domains` (lowercase)
- [ ] `MODULE_NAME` is provided and is one word
- [ ] No existing module folder at target path (unless updating)

### Post-Generation Validation

**BFF:**
- [ ] Module file exists at `{BFF_DOMAIN_PATH}\{MODULE_NAME}\{MODULE_NAME}Module.cs`
- [ ] Core/ folder exists at `{BFF_DOMAIN_PATH}\{MODULE_NAME}\Core\`
- [ ] All subdirectories created under Core/ (not at module root)
- [ ] NO folders matching `^(perpaxis|fiat-punto|fit|platform)` in `{BFF_DOMAIN_PATH}`
- [ ] No `{BFF_DOMAIN_PATH}\perpaxis*\` folders exist
- [ ] `dotnet build` runs with 0 errors

**UI:**
- [ ] domain.json exists at `{UI_DOMAIN_PATH}\{MODULE_NAME}\domain.json`
- [ ] routes.ts exists at `{UI_DOMAIN_PATH}\{MODULE_NAME}\routes.ts`
- [ ] Entity folder exists at `{UI_DOMAIN_PATH}\{MODULE_NAME}\{ENTITY_NAME}\`
- [ ] NO folders matching `^(perpaxis|fiat-punto|fit|platform)` in `{UI_DOMAIN_PATH}`
- [ ] No `{UI_DOMAIN_PATH}\perpaxis*\` folders exist
- [ ] `npm run build` runs with 0 errors

---

## Common Mistakes & Corrections

### Mistake 1: Creating Vertical Name Folder

**❌ WRONG:**
```
Developer provides: BFF_DOMAIN_PATH = C:\app\src\...\Domains
Generator creates: C:\app\src\...\Domains\fiat-punto\Invoices\
Result: Extra "fiat-punto" folder created
```

**✅ RIGHT:**
```
Developer provides: BFF_DOMAIN_PATH = C:\app\src\...\Domains
Generator creates: C:\app\src\...\Domains\Invoices\
Result: Module placed directly under domain path
```

### Mistake 2: Creating Project Name Folder

**❌ WRONG:**
```
Developer provides: BFF_DOMAIN_PATH = C:\app\src\...\Domains
Generator creates: C:\app\src\...\Domains\perpaxis-forge\Invoices\
Result: Extra "perpaxis-forge" folder created
```

**✅ RIGHT:**
```
Developer provides: BFF_DOMAIN_PATH = C:\app\src\...\Domains
Generator creates: C:\app\src\...\Domains\Invoices\
Result: Module placed directly under domain path
```

### Mistake 3: Creating Namespace-Based Folder

**❌ WRONG:**
```
Developer provides: BFF_DOMAIN_PATH = C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains
Generator creates: C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\Perpaxis\Invoices\
Result: Extra "Perpaxis" folder (namespace prefix extracted)
```

**✅ RIGHT:**
```
Developer provides: BFF_DOMAIN_PATH = C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains
Generator creates: C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\Invoices\
Result: Module placed directly under domain path
```

### Mistake 4: Double Nesting "Domains" Folder

**❌ WRONG:**
```
Developer provides: BFF_DOMAIN_PATH = C:\app\src\...\Domains
Generator creates: C:\app\src\...\Domains\Domains\Invoices\
Result: Extra "Domains" folder created
```

**✅ RIGHT:**
```
Developer provides: BFF_DOMAIN_PATH = C:\app\src\...\Domains
Generator creates: C:\app\src\...\Domains\Invoices\
Result: Module placed directly under domain path
```

---

## Testing Path Resolution

### Manual Verification

```powershell
# Test 1: Verify no intermediate folders
$bffPath = "C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains"
$suspicious = Get-ChildItem $bffPath -Directory | 
  Where-Object { $_.Name -match "^(perpaxis|fiat-punto|fit-vertical|platform|workspace)" }

if ($suspicious) {
  Write-Error "Intermediate folders detected: $($suspicious.Name -join ', ')"
} else {
  Write-Host "✅ No intermediate folders found"
}

# Test 2: Verify module structure
$modulePath = Join-Path $bffPath "Invoices"
if (Test-Path "$modulePath\InvoicesModule.cs") {
  Write-Host "✅ Module.cs at correct path"
} else {
  Write-Error "Module.cs NOT found at: $modulePath\InvoicesModule.cs"
}

if (Test-Path "$modulePath\Core\") {
  Write-Host "✅ Core/ subfolder exists"
} else {
  Write-Error "Core/ subfolder NOT found"
}

# Test 3: Run build
Push-Location $bffRoot
dotnet build
if ($LASTEXITCODE -eq 0) {
  Write-Host "✅ Build successful"
} else {
  Write-Error "Build failed"
}
Pop-Location
```

### Automated Testing

Add to CI/CD pipeline:
```yaml
- name: Validate Generator Path Resolution
  run: |
    # Check no intermediate folders
    unexpectedFolders=$(find Domains -maxdepth 1 -type d -regex '.*/(perpaxis|fiat-punto|fit-vertical|platform)')
    if [ -n "$unexpectedFolders" ]; then
      echo "❌ Intermediate folders found: $unexpectedFolders"
      exit 1
    fi
    
    # Verify each module has Module.cs at root (not in subfolder)
    for module in Domains/*/; do
      if [ ! -f "${module}$(basename $module)Module.cs" ]; then
        echo "❌ Module.cs not found at: ${module}$(basename $module)Module.cs"
        exit 1
      fi
    done
    
    echo "✅ Path resolution validation passed"
```

---

## Implementation for Generator Agents

### For print-bff-crud-generator

```csharp
// 1. Accept input paths
string bffDomainPath = inputs["BFF_DOMAIN_PATH"];  // "C:\...\Domains"
string moduleName = inputs["MODULE_NAME"];          // "Invoices"

// 2. Validate paths
ValidatePath(bffDomainPath, "BFF_DOMAIN_PATH");
if (!bffDomainPath.EndsWith("Domains")) {
    throw new ArgumentException("BFF_DOMAIN_PATH must end with \\Domains");
}

// 3. Construct module path (NO intermediate folders)
string modulePath = Path.Combine(bffDomainPath, moduleName);
// Result: "C:\...\Domains\Invoices"

// 4. Create structure
Directory.CreateDirectory(Path.Combine(modulePath, "Core", "Controllers"));
Directory.CreateDirectory(Path.Combine(modulePath, "Core", "Services"));
// ... other Core/ subdirectories

// 5. Write files
WriteFile(Path.Combine(modulePath, $"{moduleName}Module.cs"), moduleContent);
WriteFile(Path.Combine(modulePath, "Core", "Controllers", $"{moduleName}sController.cs"), controller);
// ... other files

// 6. Validate no intermediate folders
var dirs = Directory.GetDirectories(bffDomainPath);
var suspicious = dirs.Where(d => 
    Path.GetFileName(d).Match(@"^(perpaxis|fiat-punto|fit-vertical|platform)$"));
if (suspicious.Any()) {
    throw new Exception($"Intermediate folders detected: {string.Join(", ", suspicious)}");
}
```

### For print-ui-module-generator

```typescript
// 1. Accept input paths
const uiDomainPath = inputs["UI_DOMAIN_PATH"];  // "C:\...\domains"
const moduleName = inputs["MODULE_NAME"];        // "invoices"

// 2. Validate paths
validatePath(uiDomainPath, "UI_DOMAIN_PATH");
if (!uiDomainPath.endsWith("domains")) {
    throw new Error("UI_DOMAIN_PATH must end with /domains (lowercase)");
}

// 3. Construct domain path (NO intermediate folders)
const domainPath = path.join(uiDomainPath, moduleName);
// Result: "C:\...\domains\invoices"

// 4. Create structure
mkdir(path.join(domainPath, "api"));
mkdir(path.join(domainPath, "components"));
// ... other folders

// 5. Write files
writeFile(path.join(domainPath, "domain.json"), domainConfig);
writeFile(path.join(domainPath, "routes.ts"), routes);
// ... other files

// 6. Validate no intermediate folders
const dirs = readdirSync(uiDomainPath, { withFileTypes: true })
    .filter(d => d.isDirectory())
    .map(d => d.name)
    .filter(name => /^(perpaxis|fiat-punto|fit-vertical|platform)$/.test(name));

if (dirs.length > 0) {
    throw new Error(`Intermediate folders detected: ${dirs.join(", ")}`);
}
```

---

## Troubleshooting

### Issue: Generated files in wrong location

**Symptoms:**
- Files found at: `C:\...\Domains\perpaxis-something\Invoices\`
- Expected at: `C:\...\Domains\Invoices\`

**Root Cause:**
- Generator extracting vertical/project name from input path
- Generator auto-detecting and creating intermediate folder

**Solution:**
1. Check BFF_DOMAIN_PATH input - should end with `\Domains` only
2. Add validation to reject paths with extra folder levels
3. Simplify path resolution: use provided path directly, no auto-detection

### Issue: Multiple intermediate folders

**Symptoms:**
- Structure: `C:\...\Domains\perpaxis\fit\Invoices\`
- Multiple levels of unnecessary nesting

**Root Cause:**
- Generator processing path string character-by-character or segment-by-segment
- Creating folders for each path segment incorrectly

**Solution:**
1. Debug path resolution algorithm
2. Verify Path.Combine() or path.join() usage (not string concatenation)
3. Test with simple 2-segment paths first

### Issue: Path works locally but fails in CI/CD

**Symptoms:**
- Generation succeeds on developer machine
- Fails in CI/CD pipeline with path not found errors

**Root Cause:**
- Path separator differences (\ on Windows, / on Unix)
- Absolute vs relative path handling
- Environment path resolution differences

**Solution:**
1. Use Path.Combine() / path.join() for all path operations
2. Normalize paths before validation: `Path.GetFullPath(inputPath)`
3. Test with both / and \ separators

---

## References

- **Steering File**: `.kiro/steering/print-full-stack-generator.md`
- **Prompt Template**: `.kiro/prompts/FULLSTACK_GENERATION_UNIVERSAL_PROMPT.md`
- **BFF Pattern**: `docs/BFF_DOMAIN_PATTERN_REFERENCE.md`
- **UI Pattern**: `docs/UI_DOMAIN_PATTERN_REFERENCE.md`
- **Validation Checklist**: `docs/FULLSTACK_GENERATOR_VALIDATION_CHECKLIST.md`

