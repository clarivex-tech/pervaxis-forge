# BFF Domain Pattern Reference

**Purpose**: Define the canonical BFF domain structure that all full-stack generators must follow  
**Reference Implementation**: `Domains/Workspace/` in fiat-punto-bff  
**Version**: 1.0  
**Last Updated**: 2026-01-26

---

## Overview

The BFF domain pattern is a **modular, hierarchical structure** with:
- A domain-level `{Domain}Module.cs` that orchestrates dependency injection
- A primary feature under `Core/` sub-module folder
- Each sub-module contains complete layering: Controllers → Services → Repositories → Entities → Configurations
- Allows future expansion with additional sub-modules (e.g., Absences/, TimeOff/)

**This is the ONLY valid BFF structure for Perpaxis Forge projects.**

---

## Canonical Structure

```
Domains/
├── Workspace/
│   ├── WorkspaceModule.cs                    ← DOMAIN ORCHESTRATOR (DI registration)
│   ├── README.md
│   └── Core/                                 ← PRIMARY FEATURE SUB-MODULE
│       ├── Chat/                             ← Feature-specific chat tools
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

**Total files per domain**: ~25-35 depending on complexity

---

## Critical Components

### 1. Domain Module (WorkspaceModule.cs)

**Location**: `Domains/{Domain}/{Domain}Module.cs`  
**Purpose**: Register all domain services in DI container  
**Implements**: `IDomainModule` interface  
**Responsibility**: Wire up all features (Tasks, Chat, Validators, Repositories, Services)

**Example:**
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

**Rules**:
- Must implement `IDomainModule`
- Must have `Register(IServiceCollection, IConfiguration)` method
- Register all feature services (Tasks, validators, chat tools, etc.)
- Use `TryAdd` for infrastructure (TimeProvider, filters)
- Use `AddScoped` for domain services
- Use `TryAddEnumerable` + `ServiceDescriptor` for chat tools (read-only)
- Located at domain root, NOT inside Core/

---

### 2. Core Sub-Module

**Location**: `Domains/{Domain}/Core/`  
**Purpose**: Organize all primary feature code  
**Contains**: Complete vertical slice from API → Database

**Structure inside Core/**:
```
Core/
├── Chat/              ← Chat integration tools (read-only)
├── Constants/         ← Feature constants
├── Contracts/         ← DTOs and request/response objects
│   ├── Requests/
│   └── Responses/
├── Controllers/       ← API endpoints
├── Data/              ← Database layer
│   ├── Configurations/
│   ├── Entities/
│   └── Repositories/
├── Mappings/          ← AutoMapper or manual mappings
├── Services/          ← Business logic
└── Validators/        ← Fluentvalidation or custom validators
```

---

### 3. Layering Within Core

#### 3.1 Controllers Layer
**File**: `Core/Controllers/{Feature}Controller.cs`  
**Responsibility**: HTTP endpoints, parameter binding, error responses  
**What it does**:
- Accept HTTP requests
- Call service methods
- Return HTTP responses
- Handle validation errors

```csharp
[ApiController]
[Route("api/v1/workspace/tasks")]
public sealed class WorkspaceTasksController(IWorkspaceTaskService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateWorkspaceTaskRequest request, CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetAsync), new { id = result.Id }, result);
    }
    
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await service.GetAsync(id, cancellationToken);
        if (result is null) return NotFound();
        return Ok(result);
    }
}
```

#### 3.2 Services Layer
**File**: `Core/Services/I{Feature}Service.cs` + `{Feature}Service.cs`  
**Responsibility**: Business logic, orchestration, validation rules  
**What it does**:
- Accept requests
- Validate business rules
- Call repositories
- Return responses

```csharp
public interface IWorkspaceTaskService
{
    Task<WorkspaceTaskResponse> CreateAsync(CreateWorkspaceTaskRequest request, CancellationToken cancellationToken);
    Task<WorkspaceTaskResponse?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<WorkspaceTaskPageResponse> ListAsync(ListWorkspaceTasksRequest request, CancellationToken cancellationToken);
    Task<WorkspaceTaskResponse?> UpdateAsync(Guid id, Guid expectedVersion, UpdateWorkspaceTaskRequest request, CancellationToken cancellationToken);
}

public sealed class WorkspaceTaskService(
    IWorkspaceTaskRepository repository,
    ListWorkspaceTasksValidator listValidator,
    CreateWorkspaceTaskValidator createValidator,
    UpdateWorkspaceTaskValidator updateValidator) : IWorkspaceTaskService
{
    public async Task<WorkspaceTaskResponse> CreateAsync(CreateWorkspaceTaskRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        // ... business logic
    }
}
```

#### 3.3 Repository Layer
**File**: `Core/Data/Repositories/I{Feature}Repository.cs` + `{Feature}Repository.cs`  
**Responsibility**: Data access, EF Core queries, database operations  
**What it does**:
- Query/insert/update/delete entities
- Build EF Core queries
- Handle data persistence

```csharp
public interface IWorkspaceTaskRepository
{
    Task<WorkspaceTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<WorkspaceTask>> ListAsync(int skip, int take, string? status, CancellationToken cancellationToken);
    Task<int> CountAsync(string? status, CancellationToken cancellationToken);
    Task AddAsync(WorkspaceTask entity, CancellationToken cancellationToken);
    Task UpdateAsync(WorkspaceTask entity, CancellationToken cancellationToken);
}

public sealed class WorkspaceTaskRepository(FiatPuntoApiServiceDbContext context) : IWorkspaceTaskRepository
{
    public async Task<WorkspaceTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await context.WorkspaceTasks.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }
}
```

#### 3.4 Entity Layer
**File**: `Core/Data/Entities/{Feature}.cs`  
**Responsibility**: Domain model  
**What it does**:
- Define properties
- Use `required` and `?` for nullability
- Use `init` for immutable fields

```csharp
public sealed class WorkspaceTask
{
    public required Guid Id { get; init; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public required string Status { get; set; }
    public required Guid WorkspaceId { get; init; }
    public required Guid CreatedBy { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; set; }
    public required Guid Version { get; set; }
    public required Guid TenantId { get; init; }
}
```

#### 3.5 Configuration Layer
**File**: `Core/Data/Configurations/{Feature}Configuration.cs`  
**Responsibility**: EF Core entity mapping  
**What it does**:
- Define table name and schema
- Configure primary keys
- Set up indexes
- Configure relationships

```csharp
public sealed class WorkspaceTaskConfiguration : IEntityTypeConfiguration<WorkspaceTask>
{
    public void Configure(EntityTypeBuilder<WorkspaceTask> builder)
    {
        builder.ToTable("workspace_tasks", "forge");
        builder.HasKey(e => e.Id);
        builder.HasIndex(e => new { e.TenantId, e.WorkspaceId }).IsUnique();
        builder.HasIndex(e => e.Status);
        
        builder.Property(e => e.Title).HasMaxLength(255);
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.Property(e => e.Status).HasMaxLength(50);
    }
}
```

---

## Rules for Generators

### Rule 1: Module.cs MUST Exist
Every domain must have a `{Domain}Module.cs` at the root that:
- Implements `IDomainModule`
- Registers all feature services
- Located at `Domains/{Domain}/{Domain}Module.cs` (NOT inside Core/)

**Validation**: Check file exists and contains `IDomainModule` implementation

### Rule 2: Core Sub-Module MUST Exist
All feature code lives inside `Core/` sub-module:
- Controllers
- Services
- Repositories
- Entities
- Configurations
- Contracts
- Constants
- Validators

**Validation**: Check all 8+ subdirectories exist inside Core/

### Rule 3: Complete Layering Required
Each Core/ subdirectory MUST contain:
- Controllers/ — at least 1 controller
- Services/ — 1 interface + 1 implementation
- Data/Repositories/ — 1 interface + 1 implementation
- Data/Entities/ — 1+ entity classes
- Data/Configurations/ — 1+ configuration classes
- Contracts/Requests/ — 1+ request DTOs
- Contracts/Responses/ — 1+ response DTOs
- Constants/ — constants file
- Validators/ — 1+ validator classes

**Validation**: Check all subdirectories populated with files

### Rule 4: Namespace Consistency
All files in Core/ use consistent namespace pattern:
- Controllers: `Pervaxis.Fit.FiatPuntoApi.Domains.{Domain}.Core.Controllers`
- Services: `Pervaxis.Fit.FiatPuntoApi.Domains.{Domain}.Core.Services`
- Repositories: `Pervaxis.Fit.FiatPuntoApi.Domains.{Domain}.Core.Data.Repositories`
- Entities: `Pervaxis.Fit.FiatPuntoApi.Domains.{Domain}.Core.Data.Entities`
- etc.

**Validation**: Grep each file for expected namespace

### Rule 5: Module Registration Must Be Complete
Module.cs must register:
- All services (using `AddScoped`)
- All repositories (using `AddScoped`)
- All validators (using `AddScoped`)
- Chat tools (using `TryAddEnumerable`)
- Infrastructure (using `TryAddSingleton`)

**Validation**: Check all public classes in Core/ are registered

---

## Comparison: Wrong vs Right

### ❌ WRONG (Flat Structure)
```
Domains/Employees/
├── Controllers/EmployeesController.cs
├── Services/IEmployeeService.cs
├── Data/EmployeeConfiguration.cs
├── Models/Employee.cs
├── Dtos/EmployeeDto.cs
(NO Module.cs, NO Tasks subfolder)
```

**Problems**:
- No domain orchestrator
- No Tasks subfolder for feature organization
- Mixes concerns at domain root
- Difficult to manage multiple features
- Module registration missing

### ✅ RIGHT (Modular Hierarchy)
```
Domains/Employees/
├── EmployeesModule.cs                  ← DOMAIN ORCHESTRATOR
└── Core/
    ├── Controllers/EmployeesController.cs
    ├── Services/IEmployeeService.cs
    ├── Data/
    │   ├── Repositories/IEmployeeRepository.cs
    │   ├── Entities/Employee.cs
    │   └── Configurations/EmployeeConfiguration.cs
    ├── Contracts/
    │   ├── Requests/CreateEmployeeRequest.cs
    │   └── Responses/EmployeeResponse.cs
    ├── Constants/EmployeeConstants.cs
    └── Validators/CreateEmployeeValidator.cs
```

**Benefits**:
- Clear module organization
- Easy feature scaling (add Core/Absences/, Core/TimeOff/, etc.)
- Proper layering enforced
- Module registration centralized
- Matches Workspace reference implementation

---

## Validation Checklist

Before code is delivered, verify:

✅ Domain has `{Domain}Module.cs`  
✅ Module.cs implements `IDomainModule`  
✅ Module.cs registers all services  
✅ Core/ subfolder exists  
✅ Core/ has Controllers/  
✅ Core/ has Services/  
✅ Core/ has Data/Repositories/  
✅ Core/ has Data/Entities/  
✅ Core/ has Data/Configurations/  
✅ Core/ has Contracts/Requests/ and Responses/  
✅ Core/ has Constants/  
✅ Core/ has Validators/  
✅ All namespaces follow pattern: `Pervaxis.Fit.FiatPuntoApi.Domains.{Domain}.Core.*`  
✅ Controllers use dependency injection  
✅ Services accept request objects, not individual fields  
✅ Repositories abstract DbContext  
✅ All files have license header  

---

## Migration Path (For Existing Code)

If you have existing BFF modules that don't follow this pattern:

1. Create `{Domain}Module.cs` at domain root
2. Create `Core/` subfolder
3. Move all feature code into Core/
4. Update all namespaces to include `.Core.`
5. Register module in Program.cs or ServiceCollectionExtensions

**Example for Employees:**
```
Before: Domains/Employees/Controllers/EmployeesController.cs
After: Domains/Employees/Core/Controllers/EmployeesController.cs

Before: namespace Pervaxis.Fit.FiatPuntoApi.Domains.Employees.Controllers
After: namespace Pervaxis.Fit.FiatPuntoApi.Domains.Employees.Core.Controllers
```

---

## References

- **Reference Implementation**: `Domains/Workspace/` (fiat-punto-bff)
- **BFF Generator Instructions**: `BFF_GENERATOR_INSTRUCTIONS.md`
- **Full-Stack Steering**: `.kiro/steering/print-full-stack-generator.md`
- **Validation Checklist**: `FULLSTACK_GENERATOR_VALIDATION_CHECKLIST.md`

---

**Last Updated**: 2026-01-26  
**Version**: 1.0  
**Status**: Canonical reference for all future BFF domains

