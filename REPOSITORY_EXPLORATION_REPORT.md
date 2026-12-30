# Perpaxis Forge Repository Exploration Report
**Date**: December 26, 2026  
**Purpose**: Document BFF/UI module structure, generation pipelines, templates, and code patterns  
**Scope**: Code generation architecture and module scaffolding

---

## 1. BFF Module Structure (21 C# Files Pattern)

### 1.1 Location and Overview
- **Path**: `Domains/{DomainName}/` within generated BFF project
- **Reference**: `docs/BFF_DOMAIN_PATTERN_REFERENCE.md`
- **File Count**: 25-35 files total (~21 core files)
- **Architecture**: Modular, hierarchical structure with domain orchestrator

### 1.2 Canonical Structure (from Reference)
```
Domains/
├── Workspace/                                     ← DOMAIN ROOT
│   ├── WorkspaceModule.cs                        ← DOMAIN ORCHESTRATOR (DI registration)
│   ├── README.md
│   └── Core/                                     ← PRIMARY FEATURE SUB-MODULE
│       ├── Chat/
│       │   └── WorkspaceTaskChatTools.cs
│       ├── Constants/
│       │   └── WorkspaceTaskConstants.cs
│       ├── Contracts/
│       │   ├── Requests/
│       │   │   ├── CreateWorkspaceTaskRequest.cs
│       │   │   ├── UpdateWorkspaceTaskRequest.cs
│       │   │   └── ListWorkspaceTasksRequest.cs
│       │   └── Responses/
│       │       ├── WorkspaceTaskResponse.cs
│       │       └── WorkspaceTaskPageResponse.cs
│       ├── Controllers/
│       │   └── WorkspaceTasksController.cs
│       ├── Data/
│       │   ├── Configurations/
│       │   │   └── WorkspaceTaskConfiguration.cs
│       │   ├── Entities/
│       │   │   └── WorkspaceTask.cs
│       │   └── Repositories/
│       │       ├── IWorkspaceTaskRepository.cs
│       │       └── WorkspaceTaskRepository.cs
│       ├── Mappings/
│       │   └── WorkspaceTaskMappings.cs
│       ├── Services/
│       │   ├── IWorkspaceTaskService.cs
│       │   └── WorkspaceTaskService.cs
│       └── Validators/
│           ├── CreateWorkspaceTaskValidator.cs
│           ├── UpdateWorkspaceTaskValidator.cs
│           └── ListWorkspaceTasksValidator.cs
```

### 1.3 Key File Descriptions

| File | Purpose | Layer |
|------|---------|-------|
| `{Domain}Module.cs` | Domain module that orchestrates DI (implements `IDomainModule`) | Infrastructure |
| `Core/Controllers/{Entity}Controller.cs` | HTTP REST endpoints (GET, POST, PUT, DELETE) | API Layer |
| `Core/Services/I{Entity}Service.cs` | Service interface defining business logic contract | Service Interface |
| `Core/Services/{Entity}Service.cs` | Service implementation with business logic | Business Logic |
| `Core/Data/Repositories/I{Entity}Repository.cs` | Repository interface for data access pattern | Data Interface |
| `Core/Data/Repositories/{Entity}Repository.cs` | Repository implementation using Entity Framework | Data Access |
| `Core/Data/Entities/{Entity}.cs` | EF Core entity class (DbSet mapping) | Domain Model |
| `Core/Data/Configurations/{Entity}Configuration.cs` | EF Core Fluent API configuration | Persistence |
| `Core/Contracts/Requests/Create{Entity}Request.cs` | DTO for create operation | Contract |
| `Core/Contracts/Requests/Update{Entity}Request.cs` | DTO for update operation | Contract |
| `Core/Contracts/Requests/List{Entity}sRequest.cs` | DTO for pagination query | Contract |
| `Core/Contracts/Responses/{Entity}Response.cs` | DTO for single entity response | Contract |
| `Core/Contracts/Responses/{Entity}PageResponse.cs` | DTO for paginated response | Contract |
| `Core/Validators/Create{Entity}Validator.cs` | FluentValidation rules for create | Validation |
| `Core/Validators/Update{Entity}Validator.cs` | FluentValidation rules for update | Validation |
| `Core/Validators/List{Entity}sValidator.cs` | FluentValidation rules for list/filter | Validation |
| `Core/Mappings/{Entity}Mappings.cs` | AutoMapper profile or manual entity→DTO mapping | Mapping |
| `Core/Chat/{Entity}ChatTools.cs` | AI chat integration tools (read-only operations) | Integration |
| `Core/Constants/{Entity}Constants.cs` | Enums, field limits, default values | Constants |

### 1.4 Domain Module Example (WorkspaceModule.cs)
**Location**: `Domains/Workspace/WorkspaceModule.cs`

```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pervaxis.Forge.Contracts.V1;
using Pervaxis.Forge.Reference.Domains.Workspace.Core.Chat;
using Pervaxis.Forge.Reference.Domains.Workspace.Core.Controllers;
using Pervaxis.Forge.Reference.Domains.Workspace.Core.Data.Repositories;
using Pervaxis.Forge.Reference.Domains.Workspace.Core.Services;
using Pervaxis.Forge.Reference.Domains.Workspace.Core.Validators;

namespace Pervaxis.Forge.Reference.Domains.Workspace;

public sealed class WorkspaceModule : IDomainModule
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IWorkspaceTaskService, WorkspaceTaskService>();
        services.AddScoped<IWorkspaceTaskRepository, WorkspaceTaskRepository>();
        services.AddScoped<WorkspaceTaskUserFilter>();
        services.AddScoped<CreateWorkspaceTaskValidator>();
        services.AddScoped<UpdateWorkspaceTaskValidator>();
        services.AddScoped<ListWorkspaceTasksValidator>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IChatTool, WorkspaceTaskChatTools.ListWorkspaceTasks>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IChatTool, WorkspaceTaskChatTools.GetWorkspaceTask>());
    }
}
```

---

## 2. UI Module Structure (20 Angular Files Pattern)

### 2.1 Location and Overview
- **Path**: `domains/{domainPlural}/` in Perpaxis vertical UI project (e.g., fiat-punto-ui)
- **Reference**: `docs/UI_DOMAIN_PATTERN_REFERENCE.md`
- **File Count**: 20 files for Phase I single-entity CRUD
- **Technology Stack**: Angular 21 + Signals + PrimeNG + Reactive Forms

### 2.2 Canonical Structure (20 Files)
```
domains/{domainPlural}/
├── [4 config files at root]
│   ├── domain.json                             [1] Config metadata
│   ├── domain.config.json                      [2] API & runtime config
│   ├── routes.ts                               [3] Domain route definition
│   └── README.md                               [4] Documentation
├── api/
│   ├── {domain}.api.ts                         [5] HttpClient service
│   └── {domain}.api.spec.ts                    [6] API tests
├── components/
│   ├── {domain}-form/
│   │   ├── {domain}-form.component.ts          [7] Reactive form component
│   │   ├── {domain}-form.component.html        [8] Form template
│   │   ├── {domain}-form.component.scss        [9] Form styles
│   │   └── {domain}-form.component.spec.ts     [10] Form tests
│   └── {domain}-status-badge/
│       ├── {domain}-status-badge.component.ts  [11] Status display (PrimeNG badge)
│       └── {domain}-status-badge.component.spec.ts [12] Badge tests
├── constants/
│   └── {domain}.constants.ts                   [13] Enums, field limits, pagination
├── contracts/
│   └── {domain}.model.ts                       [14] TypeScript interfaces & DTOs
├── pages/
│   └── {domain}-list/
│       ├── {domain}-list.component.ts          [15] List page component
│       ├── {domain}-list.component.html        [16] List template (PrimeNG DataTable)
│       ├── {domain}-list.component.scss        [17] List styles
│       └── {domain}-list.component.spec.ts     [18] List tests
├── state/
│   ├── {domain}.state.ts                       [19] Signal-based CRUD state manager
│   └── {domain}.state.spec.ts                  [20] State tests
└── shared/
    └── components/                             [Placeholder for cross-entity components]
```

### 2.3 Key File Descriptions

| File | Purpose | Layer |
|------|---------|-------|
| `domain.json` | Metadata (name, description, version) | Config |
| `domain.config.json` | API path, port, feature flags | Config |
| `routes.ts` | Exports `DOMAIN_ROUTES` constant with lazy routes | Routing |
| `api/{domain}.api.ts` | HttpClient service with CRUD methods; uses `DOMAIN_HTTP` token | API Layer |
| `components/{domain}-form/` | Reactive Forms component for create/edit with email validator | UI Component |
| `components/{domain}-status-badge/` | Display-only badge component (PrimeNG) | UI Component |
| `constants/{domain}.constants.ts` | Enums, pagination size, field limits, status options | Constants |
| `contracts/{domain}.model.ts` | TypeScript interfaces: Entity, DTOs, Response shapes | Contracts |
| `pages/{domain}-list/` | PrimeNG DataTable with pagination, actions (create, edit, delete) | Page |
| `state/{domain}.state.ts` | Signal-based state: `signal()` for data, `loadAll()`, `create()`, etc. | State |

### 2.4 Naming Conventions

```typescript
// All kebab-case in folder names
domains/customers/
domains/invoices/

// PascalCase for class/component names
CustomerApi
CustomerListComponent
CustomerFormComponent
CustomerStateBadgeComponent
CustomerState

// Lowercase singular for entity reference in filenames
customer.api.ts
customer.constants.ts
customer.model.ts
customer.state.ts

// Lowercase plural for domain folder and routes
/api/v1/customers
/customers/list
/customers/create
```

### 2.5 Sample UI Model (customers.model.ts)
```typescript
export interface Customer {
  id: string;
  name: string;
  email: string;
  phone?: string;
  status: 'active' | 'inactive' | 'suspended';
  createdAt: Date;
  updatedAt: Date;
}

export interface CreateCustomerRequest {
  name: string;
  email: string;
  phone?: string;
}

export interface UpdateCustomerRequest {
  name: string;
  email: string;
  phone?: string;
  version: number; // For optimistic concurrency control
}

export interface CustomerPageResponse {
  items: Customer[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
```

---

## 3. Scriban Templates & Code Generation

### 3.1 Template Location & Structure
- **Path**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/`
- **Templates**: `.sbn` files (Scriban syntax)
- **File Count per Template**:
  - REST API: 276 files
  - Angular Shell: 47 files
  - Angular MFE: 53 files
  - Angular Monolith: 195 files
  - Ionic Mobile: 35 files

### 3.2 Template Directory Breakdown
```
Templates/
├── rest-api/
│   ├── manifest.json.sbn
│   ├── README.md.sbn
│   ├── Dockerfile.sbn
│   ├── src/__PROJECT__/
│   │   ├── Program.cstemplate.sbn
│   │   ├── csproj.sbn
│   │   ├── Domains/                    ← Domain folders
│   │   ├── Platform/
│   │   ├── Data/
│   │   └── [appsettings files].sbn
│   ├── tests/
│   └── [workflows, scripts, docs]
├── angular-monolith/
│   ├── manifest.json.sbn
│   ├── package.json.sbn
│   ├── angular.json.sbn
│   ├── apps/__APP__/
│   │   ├── src/app/
│   │   ├── src/main.tstemplate.sbn
│   │   ├── src/index.html.sbn
│   │   └── src/styles.scss.sbn
│   └── [config files]
└── [other templates]
```

### 3.3 Manifest Template Example
**File**: `Templates/rest-api/manifest.json.sbn`

```scriban
{
  "product": "{{ model.manifest.product }}",
  "verticalSlug": "{{ model.manifest.vertical_slug }}",
  "serviceName": "{{ model.manifest.service_name }}",
  "serviceType": "RestApi",
  "multiTenancy": true,
  "initialTenantId": "{{ model.default_tenant_id }}",
  "componentPrefix": "{{ model.manifest.component_prefix }}",
  "cloudProvider": "{{ model.cloud_provider }}"{{ if model.selected_modules.size > 0 }},
  "genesisModules": [{{ for module in model.selected_modules }}
    "{{ module.name }}"{{ if !for.last }},{{ end }}{{ end }}
  ]{{ end }}{{ if model.manifest.database != null }},
  "database": {
    "engine": "{{ model.manifest.database.engine }}"
  }{{ end }}
}
```

### 3.4 Template Extensions
- `.cstemplate.sbn` → `.cs` (C# files)
- `.tstemplate.sbn` → `.ts` (TypeScript files)
- `.htmltemplate.sbn` → `.html` (HTML files)
- `.sbn` → removed (pure Scriban output)

### 3.5 Key Scriban Escaping Rules
**File**: `ScribanTemplateEngine.cs` (lines 24-32)

```csharp
// Scriban conflicts with GitHub Actions (${{ }}) and Angular templates ({{ 'expr' | pipe }})
// Solution: Escape before parsing, restore after rendering

private const string GitHubExprPlaceholder = " GH ";
private const string AngularExprPlaceholder = " NG_EXPR ";
private const string AngularIfPlaceholder = " NG_IF ";
private const string AngularForPlaceholder = " NG_FOR ";
private const string AngularSwitchPlaceholder = " NG_SWITCH ";
private const string AngularOptionalChainPlaceholder = " NG_OPTCHAIN ";
private const string AngularNonNullPlaceholder = " NG_NONNULL ";

// Before parsing:
processedText
  .Replace("${{", GitHubExprPlaceholder)
  .Replace("{{ '", AngularExprPlaceholder)
  .Replace("@if", AngularIfPlaceholder)
  .Replace("@for", AngularForPlaceholder)
  .Replace("@switch", AngularSwitchPlaceholder)
  .Replace("?.", AngularOptionalChainPlaceholder)
  .Replace(")!", AngularNonNullPlaceholder);

// After rendering: reversed
```

---

## 4. Code Generation Pipeline

### 4.1 Endpoint → Service → Generator Flow

**Endpoint (GenerationEndpoints.cs)**:
```
POST /api/v1/generate                    ← HTTP entry point
  ↓ Requires: forge.generate authorization
  → GenerateSingle() handler
    → httpContext.ResolveGeneratedBy()   ← Identify user
    → IGenerationService.GenerateAsync()
```

**Location**: `pervaxis-forge-api/src/Perpaxis.Forge.Api/Endpoints/GenerationEndpoints.cs`

**Key Endpoints**:
```csharp
public static IEndpointRouteBuilder MapGenerationEndpoints(this IEndpointRouteBuilder app)
{
    var group = app.MapGroup("/api/v1/generate")
        .WithTags("Generation")
        .RequireAuthorization();

    // POST /api/v1/generate
    group.MapPost("/", GenerateSingle)
        .WithName("GenerateService")
        .WithSummary("Generate a single service")
        .RequireAuthorization("forge.push");

    // POST /api/v1/generate/zip
    group.MapPost("/zip", GenerateZip)
        .WithName("GenerateServiceZip")
        .RequireAuthorization("forge.generate");

    // POST /api/v1/generate/batch
    group.MapPost("/batch", GenerateBatch)
        .RequireAuthorization("forge.generate");

    // POST /api/v1/generate/validate
    group.MapPost("/validate", ValidateManifest)
        .RequireAuthorization("forge.read");

    // GET /api/v1/capabilities
    app.MapGet("/api/v1/capabilities", GetCapabilities)
        .RequireAuthorization("forge.read");

    return app;
}
```

### 4.2 GenerationService → PrintGenerator Flow

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Api/Services/GenerationService.cs`

```csharp
public sealed class GenerationService : IGenerationService
{
    private readonly ForgeDbContext db;
    private readonly IVerticalService verticalService;
    private readonly PrintGenerator printGenerator;    // ← Key component
    private readonly IPrintRepositoryService printRepositoryService;

    public async Task<GenerationResult> GenerateAsync(
        GenerationRequest request, 
        string generatedBy, 
        CancellationToken ct = default)
    {
        // 1. Load vertical & build manifest
        var vertical = await verticalService.GetAsync(request.VerticalSlug, ct);
        var manifest = BuildManifest(request, vertical);

        // 2. Apply Press Infra values if requested
        manifest = await ApplyPressInfraAsync(request, manifest, ct);

        // 3. Generate ZIP via PrintGenerator
        var zipBytes = await printGenerator.GenerateAsync(manifest, vertical.CloudProvider, ct);

        // 4. Save manifest to database & push to GitHub if requested
        // ...
    }
}
```

### 4.3 PrintGenerator Flow

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Generation/PrintGenerator.cs`

```csharp
public sealed class PrintGenerator
{
    public async Task<byte[]> GenerateAsync(
        ForgeManifest manifest, 
        string cloudProvider, 
        CancellationToken cancellationToken = default)
    {
        // 1. Validate manifest
        var validator = new ManifestValidator();
        var validationResult = validator.Validate(manifest);
        if (!validationResult.IsValid)
            throw new InvalidOperationException(string.Join("; ", validationResult.Errors));

        // 2. Resolve Genesis version
        var genesisVersion = await ResolveGenesisVersionAsync(cancellationToken);

        // 3. Resolve template root based on ServiceType
        var templateRoot = ResolveTemplateRoot(manifest.ServiceType);
        // → "Templates/rest-api" or "Templates/angular-monolith", etc.

        // 4. Build template model (DI data)
        var model = TemplateModelBuilder.Build(manifest, cloudProvider, genesisVersion);

        // 5. Generate files from templates
        var files = await fileGenerator.GenerateAsync(templateRoot, model, cancellationToken);

        // 6. Package into ZIP
        return zipPackager.Package(files);
    }

    private static string ResolveTemplateRoot(ServiceType serviceType) => serviceType switch
    {
        ServiceType.RestApi => "Templates/rest-api",
        ServiceType.AngularShell => "Templates/angular-shell",
        ServiceType.AngularMfe => "Templates/angular-microfrontend",
        ServiceType.Monolithic => "Templates/angular-monolith",
        ServiceType.Ionic => "Templates/ionic-mobile",
        ServiceType.GraphQL => "Templates/graphql",
        ServiceType.Grpc => "Templates/grpc",
        ServiceType.IdentityTokenEnrichment => "Templates/identity-token-enrichment",
        _ => throw new InvalidOperationException($"Unsupported service type: {serviceType}"),
    };
}
```

---

## 5. Template Model Builder & TemplateModel Data Flow

### 5.1 TemplateModelBuilder

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Generation/TemplateModelBuilder.cs`

```csharp
public static TemplateModelBuilder
{
    public static TemplateModel Build(
        ForgeManifest manifest, 
        string cloudProvider, 
        string genesisVersion = "3.2.0")
    {
        var selectedModules = manifest.GenesisModules
            .Select(moduleName => new SelectedModule
            {
                Name = moduleName,
                PackageName = GenesisModules.GetPackageName(moduleName, cloudProvider),
                DiExtensionName = GenesisModules.GetDiExtensionName(moduleName, cloudProvider),
                Version = genesisVersion,
                DisplayName = GenesisModules.GetById(moduleName)?.DisplayName ?? moduleName,
            })
            .ToList();

        var selectedCanvasModules = manifest.CanvasModules
            .Select(moduleName => new SelectedCanvasModule
            {
                Name = moduleName,
                PackageName = CanvasModules.GetPackageName(moduleName),
                ImportName = CanvasModules.GetImportName(moduleName),
                Version = CanvasModules.GetVersion(moduleName),
            })
            .ToList();

        return new TemplateModel
        {
            Manifest = manifest,
            DefaultTenantId = manifest.InitialTenantId?.ToString("D") ?? Guid.NewGuid().ToString("D"),
            DerivedNames = BuildDerivedNames(manifest),
            CloudProvider = cloudProvider,
            SelectedModules = selectedModules,
            SelectedCanvasModules = selectedCanvasModules,
            CurrentYear = DateTime.UtcNow.Year.ToString(),
            GenesisVersion = genesisVersion,
        };
    }
}
```

### 5.2 TemplateModel Data Structure

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templating/TemplateModel.cs`

```csharp
public sealed record TemplateModel
{
    public required ForgeManifest Manifest { get; init; }
    public required DerivedNames DerivedNames { get; init; }
    public required string CloudProvider { get; init; }
    public IReadOnlyList<SelectedModule> SelectedModules { get; init; } = [];
    public IReadOnlyList<SelectedCanvasModule> SelectedCanvasModules { get; init; } = [];
    public string CurrentYear { get; init; } = DateTime.UtcNow.Year.ToString();
    public string ForgeVersion { get; init; } = Engine.ForgeVersion.Full;
    public string ForgeBuild { get; init; } = Engine.ForgeVersion.Build;
    public string PrintedAt { get; init; } = DateTime.UtcNow.ToString("o");
    public string GenesisVersion { get; init; } = "";
    public bool AngularCognitoEnabled => true;
    public bool EntitlementsScreenEnabled => Manifest.Entitlements is not null;
    public bool WorkspaceTasksEnabled => Manifest.ServiceType == ServiceType.RestApi
        && Manifest.MultiTenancy && Manifest.Cognito is not null;
    public string AngularAppConfigJson => /* Serialized Cognito config */;
    public string DefaultTenantId { get; init; } = Guid.NewGuid().ToString("D");
}
```

---

## 6. FileGenerator & TemplateLoader

### 6.1 FileGenerator

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Generation/FileGenerator.cs`

```csharp
public sealed class FileGenerator
{
    private readonly TemplateLoader templateLoader;
    private readonly ITemplateEngine templateEngine;

    public async Task<IReadOnlyCollection<GeneratedFile>> GenerateAsync(
        string templateRoot,
        TemplateModel model,
        CancellationToken cancellationToken = default)
    {
        // 1. Get all .sbn template files from templateRoot
        var resourceNames = templateLoader.GetTemplateSuffixes(templateRoot);
        var files = new List<GeneratedFile>(resourceNames.Count);

        foreach (var resourceName in resourceNames)
        {
            // 2. Skip Data/ templates when no database configured
            var normalizedResourceName = resourceName.Replace('\\', '/');
            if (model.Manifest.Database is null 
                && normalizedResourceName.Contains("/Data/", StringComparison.OrdinalIgnoreCase))
                continue;

            // 3. Load template content
            var template = await templateLoader.LoadAsync(resourceName, cancellationToken);

            // 4. Render template with model data via Scriban
            var rendered = templateEngine.Render(template, model);

            // 5. Skip empty-rendered files (conditional emission)
            if (string.IsNullOrWhiteSpace(rendered))
                continue;

            // 6. Transform path: strip .sbn, map extensions, substitute placeholders
            var relativeSuffix = TemplateLoader.GetRelativeSuffix(resourceName, templateRoot);
            var renderedPath = templateEngine.Render(relativeSuffix, model);
            var outputPath = renderedPath[..^4]  // Strip .sbn
                .Replace('\\', '/')
                .Replace(".cstemplate", ".cs")
                .Replace(".tstemplate", ".ts")
                .Replace(".htmltemplate", ".html")
                .Replace("__PROJECT__", projectName)
                .Replace("__TEST_PROJECT__", testProjectName)
                .Replace("__APP__", serviceName);

            files.Add(new GeneratedFile(outputPath, rendered));
        }

        return files;
    }
}

public sealed record GeneratedFile(string Path, string Content);
```

### 6.2 TemplateLoader

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templating/TemplateLoader.cs`

```csharp
public sealed class TemplateLoader
{
    private readonly Assembly assembly;

    public async Task<string> LoadAsync(
        string resourceSuffix, 
        CancellationToken cancellationToken = default)
    {
        // Find embedded resource by suffix match
        var resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith(resourceSuffix, StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
            throw new FileNotFoundException($"Template resource '{resourceSuffix}' was not found.");

        await using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"Template resource '{resourceSuffix}' could not be opened.");

        using var reader = new StreamReader(stream, System.Text.Encoding.UTF8, 
            detectEncodingFromByteOrderMarks: true);
        return await reader.ReadToEndAsync(cancellationToken);
    }

    public IReadOnlyCollection<string> GetTemplateSuffixes(string templateRoot)
    {
        // Returns all .sbn template files under templateRoot as full embedded resource names
        // Resource names follow the structure: Templates/rest-api/src/__PROJECT__/Program.cstemplate.sbn
        // This ensures no collisions between same-named templates in different roots
        
        var root = templateRoot.Trim().Replace('\\', '/');
        var resourceNames = assembly.GetManifestResourceNames();

        return resourceNames
            .Where(name =>
            {
                var normalized = name.Replace('\\', '/');
                return normalized.EndsWith(".sbn", StringComparison.OrdinalIgnoreCase)
                    && normalized.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase);
            })
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    internal static string GetRelativeSuffix(string fullResourceName, string templateRoot)
    {
        // Strips templateRoot prefix and trailing .sbn for path transformation
        // Example:
        //   Input: "Templates/rest-api/src/__PROJECT__/Program.cstemplate.sbn"
        //   Output: "src/__PROJECT__/Program.cstemplate.sbn"
        
        var root = templateRoot.Trim().Replace('\\', '/');
        var normalizedFull = fullResourceName.Replace('\\', '/');
        var prefix = root + "/";
        if (normalizedFull.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            return normalizedFull[prefix.Length..];
        return fullResourceName;
    }
}
```

---

## 7. ZIP Packaging Mechanism

### 7.1 ZipPackager

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Generation/ZipPackager.cs`

```csharp
public sealed class ZipPackager
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    public byte[] Package(IEnumerable<GeneratedFile> files)
    {
        ArgumentNullException.ThrowIfNull(files);

        using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var file in files)
            {
                // Create entry for each file with Optimal compression
                var entry = archive.CreateEntry(file.Path, CompressionLevel.Optimal);
                using var stream = entry.Open();
                using var writer = new StreamWriter(stream, Utf8NoBom);
                writer.Write(file.Content);  // Write file content
            }
        }

        return output.ToArray();  // Return ZIP as byte[]
    }
}
```

**Key Details**:
- Uses `System.IO.Compression.ZipArchive` (built-in .NET)
- Compression level: `Optimal`
- Encoding: UTF-8 without BOM
- Returns in-memory byte array (no disk I/O)
- Each `GeneratedFile(path, content)` becomes one archive entry

---

## 8. API Contract Generation & Passing

### 8.1 Contract Specification
**File**: `docs/BFF_UI_ARCHITECTURE_CONTRACT.md`

The contract is a JSON file describing:
- **Endpoints**: paths, methods, query params, request/response shapes
- **DTOs**: field types, validation rules, constraints
- **Pagination**: format, default page size, response shape
- **Error Codes**: 400, 404, 409, 412, 428, 500+

### 8.2 Contract Flow (Proposed)
```
Phase 1: BFF Generation
  → Outputs manifest.json + api-contract.json
         ↓
Phase 2: Contract Validation (Orchestrator)
  → Validates contract exists and is valid
         ↓
Phase 3: UI Generation (Consumes Contract)
  → Reads BFF's api-contract.json
  → Generates API service matching contract
  → Generates forms/state matching contract DTOs
         ↓
Phase 4: Validation
  → Verify UI code matches contract expectations
```

### 8.3 Sample Contract JSON Structure
```json
{
  "module": "products",
  "version": "1.0",
  "endpoints": [
    {
      "path": "/api/v1/products",
      "method": "GET",
      "query": ["page", "pageSize", "search", "status"],
      "response": {
        "type": "ProductPageResponse",
        "shape": {
          "items": "ProductDto[]",
          "page": "number",
          "pageSize": "number",
          "totalCount": "number",
          "totalPages": "number"
        }
      },
      "errors": [400, 500]
    },
    {
      "path": "/api/v1/products/{id}",
      "method": "GET",
      "response": {
        "type": "ProductDto",
        "shape": { "id": "UUID", "name": "string", "price": "decimal" }
      },
      "errors": [404, 500]
    }
  ],
  "dtos": {
    "ProductDto": {
      "id": { "type": "UUID", "readonly": true },
      "name": { "type": "string", "maxLength": 150, "required": true },
      "price": { "type": "decimal", "min": 0.01, "max": 999999.99, "required": true }
    }
  },
  "pagination": {
    "pageParam": "page",
    "pageSizeParam": "pageSize",
    "defaultPageSize": 20,
    "maxPageSize": 100,
    "responseShape": {
      "items": "T[]",
      "page": "number",
      "pageSize": "number",
      "totalCount": "number",
      "totalPages": "number"
    }
  },
  "errors": {
    "400": "Bad Request",
    "404": "Not Found",
    "409": "Conflict",
    "412": "Precondition Failed (version mismatch)",
    "500": "Internal Server Error"
  }
}
```

---

## 9. Naming Convention & Derivation

### 9.1 NamingConvention Utility

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Naming/NamingConvention.cs`

```csharp
public static class NamingConvention
{
    // Helper methods
    public static string ToPascalCase(string kebab)
    {
        // Converts "my-service-name" → "MyServiceName"
        return string.Join(
            string.Empty,
            kebab.Split('-', StringSplitOptions.RemoveEmptyEntries)
                .Select(segment => char.ToUpperInvariant(segment[0]) + segment[1..].ToLowerInvariant()));
    }

    public static string StripServiceSuffix(string name)
    {
        // Removes trailing "-service" if present
        return name.EndsWith("-service", StringComparison.OrdinalIgnoreCase)
            ? name[..^8]
            : name;
    }

    public static string GetFirstSegment(string name)
    {
        // Gets "my" from "my-service-name"
        var hyphenIndex = name.IndexOf('-');
        return hyphenIndex < 0 ? name : name[..hyphenIndex];
    }

    public static DerivedNames DeriveDotNetNames(string product, string serviceName)
    {
        // Input: product="fiat", serviceName="customer-service"
        // Output: DerivedNames {
        //   DotNetNamespace = "Pervaxis.Fiat.Customer",
        //   DotNetClassName = "CustomerService",
        //   ProjectFile = "Pervaxis.Fiat.Customer.csproj",
        //   ApiBaseRoute = "/api/v1/customer",
        //   DatabaseSchema = "customer"
        // }

        var strippedName = StripServiceSuffix(serviceName);
        var firstSegment = GetFirstSegment(serviceName);
        var productPascal = ToPascalCase(product);
        var strippedPascal = ToPascalCase(strippedName);

        return new DerivedNames
        {
            DotNetNamespace = $"Pervaxis.{productPascal}.{strippedPascal}",
            DotNetClassName = $"{strippedPascal}Service",
            ProjectFile = $"Pervaxis.{productPascal}.{strippedPascal}.csproj",
            ApiBaseRoute = $"/api/v1/{firstSegment}",
            DatabaseSchema = firstSegment,
            // ... more derived names
        };
    }

    public static DerivedNames DeriveAngularShellNames(string product, string serviceName)
    {
        // For shell: kebab-case product + service → "fiat-shell"
        // Component: "FiatShellComponent"
        // Route: "/fiat"
    }

    public static DerivedNames DeriveAngularMfeNames(string product, string serviceName)
    {
        // For MFE remote: "customer-mfe"
        // Component: "CustomerMfeComponent"
        // Route: "/customer"
    }
}
```

### 9.2 ServiceType Enum

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Manifest/ServiceType.cs`

```csharp
public enum ServiceType
{
    RestApi = 1,
    Worker = 2,
    ScheduledJob = 3,
    Library = 4,
    AngularShell = 5,
    AngularMfe = 6,
    AngularMfeRemote = 6,  // Alias
    GraphQL = 7,
    Grpc = 8,
    Monolithic = 9,        // Angular monolith
    Ionic = 10,             // Ionic mobile app
    IdentityTokenEnrichment = 11,
}
```

---

## 10. Launchpad Feature Module Structure

### 10.1 Reference Feature Modules

**Location**: `pervaxis-forge-launchpad/apps/launchpad/src/app/features/`

**Available Features**:
- `auth/` — Authentication & authorization flows
- `clusters/` — Kubernetes cluster management
- `deployments/` — Service deployment management
- `monitoring/` — Observability and metrics
- `pipeline/` — CI/CD pipeline visualization
- `resources/` — AWS resource browser
- `security/` — Security policies and rules
- `service-generation/` — Module generation wizard (key feature)
- `settings/` — Application settings
- `unauthorized/` — Error handling
- `vertical-dashboard/` — Vertical overview
- `vertical-enrollment/` — Vertical onboarding
- `vertical-workspace/` — Vertical workspace management

### 10.2 Service Generation Feature Structure

**Location**: `pervaxis-forge-launchpad/apps/launchpad/src/app/features/service-generation/`

```
service-generation/
├── components/
│   ├── generation-wizard-v2.component.ts    ← Main wizard UI
│   ├── generation-wizard.component.ts       ← Legacy variant
│   └── [step components]
├── utils/
│   └── [form builders, validators]
├── [steps]/
│   ├── generation-step.component.ts
│   ├── database-step.component.ts
│   ├── github-integration.component.ts
│   ├── infrastructure-step.component.ts
│   ├── module-creation-step.component.ts
│   ├── press-infra-step.component.ts
│   ├── preview-step.component.ts
│   ├── service-setup-step.component.ts
│   ├── infra-output-step.component.ts
│   └── [others]
├── generation.state.ts                      ← Signals-based state
└── generation-wizard-v2.component.spec.ts
```

**Key Files**:
- `generation-wizard-v2.component.ts` — Multi-step wizard orchestrator
- `generation.state.ts` — Signal-based state machine for wizard steps & form data
- Step components — Individual form pages (each handles one aspect: DB, GitHub, etc.)

---

## 11. ForgeManifest Structure

### 11.1 Main Manifest Model

**File**: `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Manifest/ForgeManifest.cs`

```csharp
public sealed record ForgeManifest
{
    public required string Product { get; init; }              // e.g., "fiat"
    public required string VerticalSlug { get; init; }         // e.g., "fiat-punto"
    public required string ServiceName { get; init; }          // e.g., "customer-service"
    public required ServiceType ServiceType { get; init; }     // RestApi, AngularMonolith, etc.
    public required string ComponentPrefix { get; init; }      // e.g., "fp" (2-5 letters)
    public required string CloudProvider { get; init; }        // "AWS", "Azure", "GCP"
    public int LocalPort { get; init; } = 4201;               // Dev port for vertical
    public IReadOnlyList<string> GenesisModules { get; init; } = [];           // "messaging", "caching"
    public IReadOnlyList<string> CanvasModules { get; init; } = [];            // "workspace"
    public IReadOnlyList<string> UiTargets { get; init; } = [];                // "web", "mobile"
    public DatabaseConfig? Database { get; init; }             // { engine: "postgresql" }
    public EntitlementsConfig? Entitlements { get; init; }     // Feature catalog
    public FrappeConfig? Frappe { get; init; }                 // Frappe ERP integration
    public QueueConfig? Queue { get; init; }                   // Message queue (SQS)
    public ApiConfig? Api { get; init; }                       // API versioning
    public AngularConfig? Angular { get; init; }               // Angular-specific options
    public ManifestMetadata? Metadata { get; init; }           // author, version, etc.
    public AuthConfig? Auth { get; init; }                     // Authentication setup
    public ResilienceConfig? Resilience { get; init; }         // Retry policies
    public ObservabilityConfig? Observability { get; init; }   // Logging, tracing
    public ValidationConfig? Validation { get; init; }         // Data validation rules
    public BackgroundJobConfig? BackgroundJobs { get; init; }  // Background job scheduling
    public UtilitiesConfig? Utilities { get; init; }           // Utility libraries
    public bool MultiTenancy { get; init; } = false;           // Multi-tenant mode
    public bool? IncludeWorkspaceTasks { get; init; }          // Include reference domain
    public Guid? InitialTenantId { get; init; }                // Seed tenant ID
    public CognitoConfig? Cognito { get; init; }               // AWS Cognito setup
    public AngularAuthConfig? AngularAuth { get; init; }       // Angular auth provider
    public TokenEnrichmentConfig? TokenEnrichment { get; init; } // Identity token enrichment
    public string? UsageTableName { get; init; }               // DynamoDB usage table

    public IReadOnlyList<string> GetEffectiveUiTargets() =>
        ServiceType == ServiceType.Monolithic && UiTargets.Count == 0 
            ? ["web"] 
            : UiTargets;  // Default monolithic to web
}
```

---

## 12. Summary: Generation Request → ZIP Output

### 12.1 Complete Request-to-Output Flow

```
1. USER REQUEST
   POST /api/v1/generate
   {
     "verticalSlug": "fiat-punto",
     "name": "customer-service",
     "type": "RestApi",
     "uiTargets": ["web"],
     "database": { "engine": "postgresql" },
     "genesisModules": ["messaging"],
     ...
   }

2. ENDPOINT VALIDATION
   GenerationEndpoints.GenerateSingle()
   ├─ Requires forge.generate authorization
   ├─ Calls IGenerationService.GenerateAsync()

3. SERVICE PREPARATION
   GenerationService.GenerateAsync()
   ├─ Load vertical metadata
   ├─ BuildManifest(request, vertical)
   ├─ ApplyPressInfraAsync() [optional]
   ├─ Call PrintGenerator.GenerateAsync()

4. GENERATOR ORCHESTRATION
   PrintGenerator.GenerateAsync(manifest, cloudProvider)
   ├─ Validate manifest (ManifestValidator)
   ├─ Resolve Genesis version (NuGetVersionResolver)
   ├─ ResolveTemplateRoot(manifest.ServiceType)
   │  → "Templates/rest-api" or "Templates/angular-monolith"
   ├─ TemplateModelBuilder.Build()
   │  → Creates TemplateModel with DerivedNames, SelectedModules
   ├─ FileGenerator.GenerateAsync()
   │  └─ For each .sbn template:
   │     ├─ TemplateLoader.LoadAsync()     [Load from assembly]
   │     ├─ ScribanTemplateEngine.Render() [Process Scriban syntax]
   │     ├─ Transform path (strip .sbn, substitute __PROJECT__)
   │     └─ Create GeneratedFile(path, content)
   ├─ ZipPackager.Package()
   │  └─ Create ZipArchive, add all GeneratedFiles, return byte[]
   └─ Return byte[] (ZIP content)

5. OUTPUT HANDLING
   GenerationService [continued]
   ├─ Save manifest to database
   ├─ PushToGitHub() [if requested]
   ├─ Return GenerationResult to caller

6. RESPONSE
   200 OK
   {
     "serviceName": "customer-service",
     "gitHubRepoUrl": "https://github.com/clarivex-tech/fiat-punto-customer-service",
     "artifacts": [
       {
         "target": "backend",
         "serviceType": "RestApi",
         "zipEntry": "customer-service-backend.zip"
       },
       {
         "target": "web",
         "serviceType": "AngularMonolith",
         "zipEntry": "customer-service-web.zip"
       }
     ]
   }
```

---

## Key File Paths Summary

| Component | File Path |
|-----------|-----------|
| **Generation Endpoint** | `pervaxis-forge-api/src/Pervaxis.Forge.Api/Endpoints/GenerationEndpoints.cs` |
| **Generation Service** | `pervaxis-forge-api/src/Pervaxis.Forge.Api/Services/GenerationService.cs` |
| **Print Generator** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Generation/PrintGenerator.cs` |
| **File Generator** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Generation/FileGenerator.cs` |
| **ZIP Packager** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Generation/ZipPackager.cs` |
| **Template Loader** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templating/TemplateLoader.cs` |
| **Scriban Engine** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templating/ScribanTemplateEngine.cs` |
| **Template Model** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templating/TemplateModel.cs` |
| **Template Model Builder** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Generation/TemplateModelBuilder.cs` |
| **Manifest** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Manifest/ForgeManifest.cs` |
| **Service Type** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Manifest/ServiceType.cs` |
| **Naming Convention** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Naming/NamingConvention.cs` |
| **Template Root** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/` |
| **REST API Template** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/rest-api/` (276 files) |
| **Angular Monolith Template** | `pervaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/angular-monolith/` (195 files) |
| **Generation Launchpad** | `pervaxis-forge-launchpad/apps/launchpad/src/app/features/service-generation/` |
| **BFF Pattern Docs** | `docs/BFF_DOMAIN_PATTERN_REFERENCE.md` |
| **UI Pattern Docs** | `docs/UI_DOMAIN_PATTERN_REFERENCE.md` |
| **Contract Specification** | `docs/BFF_UI_ARCHITECTURE_CONTRACT.md` |
| **Generator Instructions (BFF)** | `docs/BFF_GENERATOR_INSTRUCTIONS.md` |
| **Generator Instructions (UI)** | `docs/UI_GENERATOR_INSTRUCTIONS.md` |

---

## Conclusion

The Perpaxis Forge repository employs a **sophisticated, multi-layered code generation architecture**:

1. **BFF modules** follow a strict 25-35 file pattern with layered architecture (Controller → Service → Repository → Entity → Config)
2. **UI modules** follow a strict 20-file pattern with Signals-based state management and PrimeNG components
3. **Templates** are Scriban-based, stored as embedded resources, with sophisticated escaping for Angular/GitHub syntax conflicts
4. **Generation pipeline** flows: Request → Manifest → TemplateModel → FileGenerator → ZipPackager → Output
5. **Contract passing** (proposed) enables BFF-first generation with UI contract consumption
6. **ZIP packaging** uses built-in .NET compression with Optimal settings and UTF-8 encoding
7. **Naming conventions** are deterministic and derive all names from product + service name inputs

This architecture enables rapid, consistent, production-ready code scaffolding for multi-tenant SaaS platforms.
