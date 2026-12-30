# Skill: Generator Path Resolution

**Purpose**: Quick reference for agents generating full-stack modules  
**When to Use**: Before writing ANY generated files  
**Reference**: `docs/GENERATOR_PATH_RESOLUTION_SPECIFICATION.md`

---

## The Rule (Simple Version)

✅ **Use the developer-provided path EXACTLY as given**

❌ **DO NOT create intermediate folders** with names like:
- `perpaxis*`
- `fiat-punto`
- `fit-vertical`
- `platform`
- vertical names
- project names

---

## BFF Generator

```
INPUT:
  BFF_DOMAIN_PATH = C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains
  MODULE_NAME = Invoices

ACTION:
  Create files at: {BFF_DOMAIN_PATH}\{MODULE_NAME}\
  Result: C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\Invoices\

✅ CORRECT:
  C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\Invoices\InvoicesModule.cs

❌ WRONG:
  C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\perpaxis-something\Invoices\InvoicesModule.cs
  C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\fiat-punto\Invoices\InvoicesModule.cs
  C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains\Perpaxis\Invoices\InvoicesModule.cs
```

---

## UI Generator

```
INPUT:
  UI_DOMAIN_PATH = C:\app\src\app\domains
  MODULE_NAME = invoices

ACTION:
  Create files at: {UI_DOMAIN_PATH}\{MODULE_NAME}\
  Result: C:\app\src\app\domains\invoices\

✅ CORRECT:
  C:\app\src\app\domains\invoices\domain.json

❌ WRONG:
  C:\app\src\app\domains\perpaxis-something\invoices\domain.json
  C:\app\src\app\domains\fiat-punto\invoices\domain.json
```

---

## Validation Before Delivery

```powershell
# BFF: Check no intermediate folders
$bffPath = "C:\app\src\Perpaxis.Fit.FiatPuntoApi\Domains"
$suspicious = Get-ChildItem $bffPath -Directory | 
  Where-Object { $_.Name -match "perpaxis|fiat-punto|fit-vertical|platform" }

if ($suspicious) {
  throw "FAIL: Intermediate folders detected: $($suspicious.Name)"
}
Write-Host "PASS: No intermediate folders"

# UI: Check no intermediate folders  
$uiPath = "C:\app\src\app\domains"
$suspicious = Get-ChildItem $uiPath -Directory | 
  Where-Object { $_.Name -match "perpaxis|fiat-punto|fit-vertical|platform" }

if ($suspicious) {
  throw "FAIL: Intermediate folders detected: $($suspicious.Name)"
}
Write-Host "PASS: No intermediate folders"
```

---

## Implementation Checklist

- [ ] Accept `BFF_DOMAIN_PATH` / `UI_DOMAIN_PATH` from input
- [ ] Validate paths are provided and exist
- [ ] Do NOT extract/parse vertical name, project name, or namespace
- [ ] Do NOT create intermediate folders
- [ ] Join path directly: `Join(domainPath, moduleName)`
- [ ] Create module structure under that path
- [ ] Validate no intermediate folders after generation
- [ ] Return error if any intermediate folders found
- [ ] Success only when files at direct path

---

## Common Mistakes

| Mistake | ❌ Wrong | ✅ Right |
|---------|---------|----------|
| Creating vertical folder | `Domains\fiat-punto\Invoices\` | `Domains\Invoices\` |
| Creating project folder | `Domains\perpaxis-forge\Invoices\` | `Domains\Invoices\` |
| Creating namespace folder | `Domains\Perpaxis\Invoices\` | `Domains\Invoices\` |
| Extracting vertical name | Using path to get "fiat-punto" | Use MODULE_NAME only |

---

## Reference

**Full Spec**: `docs/GENERATOR_PATH_RESOLUTION_SPECIFICATION.md`  
**Steering**: `.kiro/steering/print-full-stack-generator.md`  
**Prompt**: `.kiro/prompts/FULLSTACK_GENERATION_UNIVERSAL_PROMPT.md`

