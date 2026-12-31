# Module Generator Domain

**Purpose**: Native module generation feature for Forge.  
**Status**: Implementation in progress (Phase 1-2).

---

## Overview

The Module Generator domain handles generation of complete BFF + UI modules from developer-submitted specifications. It's built directly into Forge (not through an agent chain) and provides deterministic, repeatable module scaffolding.

**Entry Point**: `POST /api/v1/module-generator/generate`  
**Consumer**: Launchpad UI (Module Generator feature)

---

## Architecture

```
ModuleGeneratorController
├── BffModuleGeneratorService (generates 21 C# files + contract)
├── UiModuleGeneratorService (generates 20 Angular files)
└── ModuleGeneratorContractService (in-memory contract cache)
```

---

## Services

### IBffModuleGeneratorService

Generates C# backend module code using Scriban templates.

**Output:**
- 21 C# files (controller, services, entities, validators, DTOs)
- `api-contract.json` (API specification for UI alignment)
- `README.md` (merge instructions)

**Key Methods:**
- `GenerateBffModuleAsync(request, cancellationToken)` → ZIP byte array
- `GenerateApiContractAsync(request)` → JSON string

### IUiModuleGeneratorService

Generates Angular UI module code using Scriban templates.

**Output:**
- 20 Angular files (components, state, pages, services)
- Exactly matches BFF contract (API endpoints, DTOs, pagination)

**Key Methods:**
- `GenerateUiModuleAsync(moduleName, vertical, fields, contract, cancellationToken)` → ZIP byte array
- `ValidateApiContract(contract)` → bool (throws if invalid)

### IModuleGeneratorContractService

In-memory cache for API contracts during generation session.

**Flow:**
1. BFF generation creates contract → stored in cache
2. UI generation retrieves contract → ensures alignment
3. After response sent → contract removed from cache

**Key Methods:**
- `StoreContract(moduleName, contract)` → void
- `GetContract(moduleName)` → ApiContract?
- `HasContract(moduleName)` → bool
- `RemoveContract(moduleName)` → void

---

## Data Models

### GenerateModuleRequest

```csharp
public record GenerateModuleRequest
{
    public required string ModuleName { get; init; }           // e.g., "Invoice"
    public required string Vertical { get; init; }             // e.g., "fiat-punto"
    public required IEnumerable<ModuleField> Fields { get; init; }
    public string? Description { get; init; }
    public int PageSize { get; init; } = 20;
    public bool IncludeStatus { get; init; } = true;
    public string ApiVersion { get; init; } = "v1";
}
```

### ModuleField

```csharp
public record ModuleField
{
    public required string Name { get; init; }
    public required string Type { get; init; }                 // string, int, decimal, etc.
    public bool IsRequired { get; init; }
    public int? MaxLength { get; init; }
    public decimal? MinValue { get; init; }
    public decimal? MaxValue { get; init; }
    public string? DisplayLabel { get; init; }
    public string? Description { get; init; }
    public bool IncludeInList { get; init; } = true;
    public bool IncludeInForm { get; init; } = true;
    public string? EnumValues { get; init; }
    public bool IsReadOnly { get; init; }
}
```

### ApiContract

```csharp
public record ApiContract
{
    public required string Module { get; init; }
    public required string Version { get; init; }
    public required IEnumerable<ApiEndpoint> Endpoints { get; init; }
    public required Dictionary<string, DtoDefinition> Dtos { get; init; }
    public required PaginationConfig Pagination { get; init; }
    public required Dictionary<string, string> Errors { get; init; }
}
```

---

## Workflow

### Single Request: BFF + UI Generation

```
POST /api/v1/module-generator/generate
├── Request: GenerateModuleRequest
│   ├── moduleName: "Invoice"
│   ├── vertical: "fiat-punto"
│   ├── fields: [{ name: "amount", type: "decimal", ... }]
│   └── ...
│
├── BffModuleGeneratorService.GenerateBffModuleAsync()
│   ├── Validate request
│   ├── Generate API contract (21 endpoint patterns)
│   ├── Store contract in cache
│   ├── Generate 21 C# files (Scriban templates)
│   ├── Add api-contract.json to ZIP
│   └── Return: bff/ ZIP with manifest
│
├── UiModuleGeneratorService.GenerateUiModuleAsync()
│   ├── Retrieve contract from cache
│   ├── Validate contract (required sections)
│   ├── Generate 20 Angular files (Scriban templates)
│   └── Return: ui/ ZIP
│
├── Merge BFF + UI ZIPs
│   ├── Add manifest.json
│   ├── Add README.md
│   └── Return: single module-{moduleName}.zip
│
└── Cleanup
    └── Remove contract from cache
```

---

## Key Design Decisions

1. **Single Endpoint, Sequential Generation**
   - Developer submits once
   - BFF generates first
   - Contract stored in cache
   - UI uses cached contract
   - Both merged into single ZIP

2. **API Contract as Alignment Mechanism**
   - BFF generates contract describing its endpoints
   - UI reads contract and generates matching code
   - Guarantees API/UI alignment
   - Contract included in BFF ZIP for reference

3. **Deterministic Output**
   - Same request input → same files every time
   - No agent randomness
   - Scriban templates render consistently
   - Manifest provides audit trail

4. **In-Memory Contract Cache**
   - Contracts cached during session
   - Removed after response sent
   - No persistence (stateless per request)
   - Thread-safe (lock-based synchronization)

---

## File Generation (Phase 2+)

### Template Location
`Templates/` directory in Forge.Engine assembly.

### Template Rendering
```csharp
// Pseudo-code for template rendering
var templates = LoadScribanTemplates("rest-api");  // .sbn files
var model = new TemplateModel 
{
    ModuleName = "Invoice",
    Fields = [...],
    ApiVersion = "v1"
};
var csharpFiles = RenderTemplates(templates, model);  // => { filename: content }
```

### C# Files Generated (21)

| Count | Category | Files |
|-------|----------|-------|
| 1 | Module | {Module}Module.cs |
| 1 | Controller | {Entities}Controller.cs |
| 2 | Service | I{Entity}Service.cs, {Entity}Service.cs |
| 2 | Repository | I{Entity}Repository.cs, {Entity}Repository.cs |
| 2 | Entity | {Entity}.cs, {Entity}Status.cs |
| 1 | Config | {Entity}Configuration.cs |
| 4 | Contracts | Create/Update/List/Response DTOs |
| 3 | Validators | Create/Update/List validators |
| 1 | Mappings | {Entity}Mappings.cs |
| 1 | Chat | {Entity}ChatTools.cs |
| 1 | Constants | {Entity}Constants.cs |
| 1 | README | README.md |

### Angular Files Generated (20)

| Count | Category | Files |
|-------|----------|-------|
| 4 | Config | domain.json, domain.config.json, routes.ts, README.md |
| 2 | API | {entity}.api.ts, {entity}.api.spec.ts |
| 1 | Constants | {entity}.constants.ts |
| 1 | Contracts | {entity}.model.ts |
| 2 | Form Component | component.ts/.html/.scss/.spec.ts |
| 2 | Badge Component | component.ts/.spec.ts |
| 4 | List Page | component.ts/.html/.scss/.spec.ts |
| 2 | State | {entity}.state.ts/.spec.ts |

---

## Testing

### Unit Tests

```csharp
[TestClass]
public class BffModuleGeneratorServiceTests
{
    [TestMethod]
    public async Task GenerateBffModuleAsync_ValidRequest_ReturnsZipWithFiles()
    {
        // Arrange
        var request = new GenerateModuleRequest
        {
            ModuleName = "Invoice",
            Vertical = "fiat-punto",
            Fields = new[] { new ModuleField { Name = "amount", Type = "decimal", IsRequired = true } }
        };

        // Act
        var zip = await _service.GenerateBffModuleAsync(request);

        // Assert
        Assert.IsNotNull(zip);
        Assert.IsTrue(zip.Length > 0);
        // Verify ZIP contains expected files
    }

    [TestMethod]
    public async Task GenerateApiContractAsync_ValidRequest_ReturnsJsonContract()
    {
        // Arrange
        var request = new GenerateModuleRequest { ... };

        // Act
        var json = await _service.GenerateApiContractAsync(request);

        // Assert
        var contract = JsonSerializer.Deserialize<ApiContract>(json);
        Assert.IsNotNull(contract);
        Assert.AreEqual("Invoice", contract.Module);
        Assert.IsTrue(contract.Endpoints.Any());
    }
}
```

### Integration Tests

```csharp
[TestClass]
public class ModuleGeneratorControllerTests
{
    [TestMethod]
    public async Task GenerateModule_ValidRequest_ReturnsZipFile()
    {
        // POST /api/v1/module-generator/generate
        // Verify full flow: BFF → contract → UI → merge → download
    }

    [TestMethod]
    public async Task GenerateModule_InvalidModuleName_ReturnsBadRequest()
    {
        // POST with empty moduleName
        // Verify 400 response with error message
    }
}
```

---

## Deployment

1. **Build & Test**
   ```bash
   dotnet build Perpaxis.Forge.slnx
   dotnet test tests/Perpaxis.Forge.Api.Tests/Perpaxis.Forge.Api.Tests.csproj --filter "Category!=Integration"
   ```

2. **Register Module**
   - Add `services.AddScoped<ModuleGeneratorModule>()` in `Program.cs`
   - Or auto-discovered via `IDomainModule` interface

3. **Verify Endpoint**
   - Swagger: `https://forge-api/swagger/index.html`
   - Try POST with sample request

---

## References

- **Module Generator Guide**: `docs/MODULE_GENERATOR_GUIDE.md`
- **BFF Pattern**: `docs/BFF_MODULE_STRUCTURE_21FILES.md`
- **UI Pattern**: `docs/UI_DOMAIN_PATTERN_REFERENCE.md`
- **Scriban Templates**: `Templates/rest-api/`, `Templates/angular-monolith/`
- **Contract Spec**: Generated at runtime (see `ApiContract` record)
