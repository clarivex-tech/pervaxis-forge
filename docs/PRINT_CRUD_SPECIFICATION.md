# Complete Specification: Generating Print CRUD Operations

**Status:** Technical Reference  
**Audience:** Agents generating print domain services  
**Scope:** Complete patterns for creating CRUD endpoints in generated prints  

---

## 1. Architecture Deep Dive: Generated Print Layers

Generated prints follow a **layered architecture** with strict separation of concerns. Agents must understand each layer to generate correct code.

### 1.1 Platform Layer: Shared Infrastructure

**Purpose:** Auth, tenancy, middleware, database connection, outbox.  
**Responsibility:** Every request must have a tenant ID, every database query must enforce multi-tenant isolation.

**Key Classes:**

| Class | Purpose | Used By |
|---|---|---|
| `ITenantContext` | Extract tenant ID from JWT | Services, repositories |
| `CognitoTokenValidator` | Validate JWT signature | Middleware (startup) |
| `TenantClaimGuard` | Extract + validate tenant claim | Attribute on controllers |
| `IUserContext` | User identity (sub, roles) | Services for audit |
| `{DbContext}` | EF Core DbContext with all DbSet<T> | Repositories |
| `IOutboxService` | Async consistency for Frappe syncs | Domain services |
| `IDomainModule` | Load domain modules at startup | ForgeHost |

**Initialization Order:**
1. Cognito user pool ID, endpoint from SSM
2. Load token validators (public keys from Cognito)
3. Register middleware (validate token, extract tenant)
4. Load domain modules (Chat, Workspace, custom modules)
5. Database: read connection string from SSM, secret from Secrets Manager, run migrations
6. Health checks (Cognito, database, Frappe if used)
7. API ready

### 1.2 Domain Layer: Business Logic

**Purpose:** Domain-specific CRUD, workflows, integrations.  
**Responsibility:** Each domain module owns its controllers, services, repositories, entities.

**Example: WorkspaceTask Domain**

```
Domains/Workspace/
├── WorkspaceModule.cs             # IDomainModule implementation
├── Contracts/
│   ├── Requests/
│   │   ├── CreateWorkspaceTaskRequest.cs
│   │   ├── UpdateWorkspaceTaskRequest.cs
│   │   └── ListWorkspaceTasksRequest.cs
│   └── Responses/
│       ├── WorkspaceTaskResponse.cs
│       └── WorkspaceTaskPageResponse.cs
├── Controllers/
│   └── WorkspaceTasksController.cs
├── Services/
│   ├── IWorkspaceTaskService.cs
│   └── WorkspaceTaskService.cs
├── Data/
│   ├── Entities/
│   │   └── WorkspaceTask.cs
│   ├── Repositories/
│   │   ├── IWorkspaceTaskRepository.cs
│   │   └── WorkspaceTaskRepository.cs
│   └── Mappings/
│       └── WorkspaceTaskMappings.cs
└── Validators/
    ├── CreateWorkspaceTaskValidator.cs
    ├── UpdateWorkspaceTaskValidator.cs
    └── ListWorkspaceTasksValidator.cs
```

### 1.3 Data Layer: Database Access

**Purpose:** Repositories, migrations, outbox, DbContext.  
**Responsibility:** Enforce multi-tenant isolation, manage transactions, handle retries.

---

## 2. Multi-Tenancy in Generated Prints: Complete Pattern

### 2.1 Tenant Identity: From JWT to ITenantContext

**Flow:**
```
1. User logs in → Cognito (hosted UI)
   Username + Password
         ↓
2. Cognito issuance → JWT with claims
   Header: { alg: "RS256", typ: "JWT" }
   Payload: {
     "sub": "user-uuid",
     "tenant_id": "tenant-uuid",           ← Set by Press Infra pre-token Lambda
     "scope": "openid profile email",
     "exp": <timestamp>
   }
         ↓
3. UI sends JWT → BFF (/api/v1/...)
   Authorization: Bearer <jwt>
         ↓
4. CognitoTokenValidator validates signature
   public key from Cognito endpoint (/keys)
         ↓
5. TenantContext extracts tenant_id claim
   public class TenantContext : ITenantContext
   {
       public Guid TenantId { get; }  ← Extracted from "tenant_id" claim
       public IReadOnlyList<string> Roles { get; }  ← From "scope"
   }
         ↓
6. Controller receives ITenantContext (DI)
   [HttpGet("{id}")]
   public async Task<IActionResult> Get(Guid id, ITenantContext tenant)
   {
       // tenant.TenantId is now available, automatically extracted
   }
```

**Key Assumption:** Cognito pre-token Lambda (Press Infra responsibility) sets the `tenant_id` claim. This is NOT done by the print. If the claim is missing or invalid, the token is rejected.

### 2.2 EF Core Query Filters: Automatic Multi-Tenant Enforcement

**Problem:** Every query to EF Core must enforce `.Where(x => x.TenantId == tenantId)`. Forgetting this = cross-tenant data leak.

**Solution:** EF Core Query Filters (automatic WHERE clause on every query).

**Implementation in DbContext:**

```csharp
public class PlatformDbContext : DbContext
{
    private readonly ITenantContext? _tenantContext;

    public PlatformDbContext(DbContextOptions<PlatformDbContext> options, ITenantContext? tenantContext = null)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<WorkspaceTask> WorkspaceTasks { get; set; }
    public DbSet<ChatMessage> ChatMessages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Define multi-tenant query filter for WorkspaceTask
        modelBuilder.Entity<WorkspaceTask>()
            .HasQueryFilter(w => w.TenantId == _tenantContext!.TenantId);

        // Define multi-tenant query filter for ChatMessage
        modelBuilder.Entity<ChatMessage>()
            .HasQueryFilter(c => c.TenantId == _tenantContext!.TenantId);

        // ... other configuration
    }
}
```

**What this means:**
- Every `_context.WorkspaceTasks.ToListAsync()` automatically becomes `...WHERE TenantId = @p0`
- Agents CANNOT forget tenant isolation in queries
- Queries accidentally join or project across tenants? The filter still applies

**Agent responsibility:** Ensure every entity has a `TenantId` property (Guid).

### 2.3 Tenant Entity Isolation: Testing

**Mandatory Test (before any PR is merged):**

```csharp
[Fact]
public async Task Create_InsertsTenantId()
{
    // Setup: two tenants
    var tenant1 = Guid.NewGuid();
    var tenant2 = Guid.NewGuid();
    var context = CreateContextWithTenant(tenant1);
    var service = new WorkspaceTaskService(context.Object, /* ... */);
    var request = new CreateWorkspaceTaskRequest { Title = "Task A" };

    // Act: create task as tenant1
    var response = await service.CreateAsync(tenant1, request);
    Assert.NotNull(response.Id);

    // Assert: tenant2 cannot read tenant1's task
    var context2 = CreateContextWithTenant(tenant2);
    var repository2 = new WorkspaceTaskRepository(context2.Object);
    var crossTenantRead = await repository2.GetByIdAsync(tenant2, response.Id);
    Assert.Null(crossTenantRead);  // ← Isolation verified

    // But tenant1 can
    var tenant1Read = await repository.GetByIdAsync(tenant1, response.Id);
    Assert.NotNull(tenant1Read);
}
```

**What to test:**
- Create in tenant A, verify tenant B cannot read
- Update in tenant A, verify tenant B sees no changes
- Delete in tenant A, verify tenant B still has no access
- List in tenant A, verify results don't include tenant B data
- Pagination: tenant A requests page 2, verify no tenant B spillover

---

## 3. CRUD Operations in Generated Prints: Complete Pattern

### 3.1 Request DTOs (Input Contracts)

**Example: CreateWorkspaceTaskRequest**

```csharp
// Domains/Workspace/Contracts/Requests/CreateWorkspaceTaskRequest.cs
using Pervaxis.Platform.Contracts;
using FluentValidation;

public record CreateWorkspaceTaskRequest
{
    public required string Title { get; init; }
    public required string Description { get; init; }
    public DateTime DueDate { get; init; }
    public int Priority { get; init; } = 0;
}

public class CreateWorkspaceTaskValidator : AbstractValidator<CreateWorkspaceTaskRequest>
{
    public CreateWorkspaceTaskValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required")
            .MaximumLength(200).WithMessage("Title must be at most 200 characters");

        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("Description must be at most 2000 characters");

        RuleFor(x => x.DueDate)
            .GreaterThanOrEqualTo(DateTime.UtcNow.Date)
            .WithMessage("Due date must be today or later");

        RuleFor(x => x.Priority)
            .InclusiveBetween(0, 10).WithMessage("Priority must be between 0 and 10");
    }
}
```

**Agent Rules:**
- Use `record` for immutability
- Use `required` for mandatory fields
- Always include a validator
- Validators are tested separately
- Never put business logic in DTOs

### 3.2 Response DTOs (Output Contracts)

```csharp
// Domains/Workspace/Contracts/Responses/WorkspaceTaskResponse.cs
public record WorkspaceTaskResponse
{
    public required Guid Id { get; init; }
    public required Guid TenantId { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required DateTime DueDate { get; init; }
    public required int Priority { get; init; }
    public required WorkspaceTaskStatus Status { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; init; }
}

public record WorkspaceTaskPageResponse : PagedResult<WorkspaceTaskResponse>
{
    // Inherits: Items (IReadOnlyList<T>), Page, PageSize, Total, HasMore
}

public enum WorkspaceTaskStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Cancelled = 3
}
```

**Agent Rules:**
- Include all fields user needs to see
- Include audit fields (CreatedAt, UpdatedAt)
- Include tenant ID (proves isolation)
- Use enums for status/state
- Provide PagedResult variant for lists

### 3.3 Entity: Persistent Model

```csharp
// Domains/Workspace/Data/Entities/WorkspaceTask.cs
public class WorkspaceTask
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid TenantId { get; set; }  // ← Multi-tenant key

    public required string Title { get; set; }
    public required string Description { get; set; }
    public required DateTime DueDate { get; set; }
    public required int Priority { get; set; }
    public required WorkspaceTaskStatus Status { get; set; }

    public string? AssignedToUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Optional: audit trail
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }

    // Optional: soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
```

**Agent Rules:**
- Every entity MUST have `Guid TenantId` (enforced by query filter)
- Use `Guid` for IDs (not int or string)
- Include audit timestamps (CreatedAt, UpdatedAt)
- Include audit user IDs if audit trail required
- Use nullable properties for optional fields
- Do NOT include collections (WorkspaceTasks.Items) unless specifically needed
- Do NOT include related entities directly (use service composition instead)

### 3.4 EF Core Entity Configuration

```csharp
// Domains/Workspace/Data/Configurations/WorkspaceTaskConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class WorkspaceTaskConfiguration : IEntityTypeConfiguration<WorkspaceTask>
{
    public void Configure(EntityTypeBuilder<WorkspaceTask> builder)
    {
        builder.ToTable("workspace_tasks", "public");

        builder.HasKey(x => x.Id);

        // Tenant key for partitioning/filtering
        builder.Property(x => x.TenantId).IsRequired();

        // Index for common queries
        builder.HasIndex(x => new { x.TenantId, x.Status })
            .HasDatabaseName("ix_workspace_tasks_tenant_status");

        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("ix_workspace_tasks_tenant_created");

        // Property configuration
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.DueDate).IsRequired();
        builder.Property(x => x.Priority).HasDefaultValue(0);

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .HasDefaultValue(WorkspaceTaskStatus.Pending);

        builder.Property(x => x.CreatedAt).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired();

        // Soft delete support
        builder.Property(x => x.IsDeleted).HasDefaultValue(false);

        builder
            .HasQueryFilter(x => !x.IsDeleted)  // ← Soft-delete filter
            .Metadata
            .SetQueryFilterComment("Active records only");
    }
}
```

**Agent Rules:**
- Configure table name as snake_case: `workspace_tasks`
- Create indexes for common queries (tenant + status, tenant + created date)
- Configure max lengths in DB (matches validator)
- Use `.HasConversion<int>()` for enums
- Apply soft-delete filter here
- Apply multi-tenant filter in DbContext.OnModelCreating()

### 3.5 Repository: Data Access

```csharp
// Domains/Workspace/Data/Repositories/IWorkspaceTaskRepository.cs
public interface IWorkspaceTaskRepository
{
    IQueryable<WorkspaceTask> GetByTenant(Guid tenantId);
    Task<WorkspaceTask?> GetByIdAsync(Guid tenantId, Guid taskId);
    Task<IEnumerable<WorkspaceTask>> GetManyByIdsAsync(Guid tenantId, List<Guid> ids);
    Task<PagedResult<WorkspaceTask>> GetPageAsync(Guid tenantId, int page, int pageSize);
    Task AddAsync(WorkspaceTask task);
    Task UpdateAsync(WorkspaceTask task);
    Task DeleteAsync(WorkspaceTask task);  // Soft delete
    Task HardDeleteAsync(WorkspaceTask task);  // Admin only
}

// Domains/Workspace/Data/Repositories/WorkspaceTaskRepository.cs
public class WorkspaceTaskRepository : IWorkspaceTaskRepository
{
    private readonly PlatformDbContext _context;

    public WorkspaceTaskRepository(PlatformDbContext context)
    {
        _context = context;
    }

    public IQueryable<WorkspaceTask> GetByTenant(Guid tenantId) =>
        _context.WorkspaceTasks
            .Where(x => x.TenantId == tenantId)
            .AsNoTracking();  // ← Read-only queries

    public async Task<WorkspaceTask?> GetByIdAsync(Guid tenantId, Guid taskId) =>
        await GetByTenant(tenantId)
            .FirstOrDefaultAsync(x => x.Id == taskId);

    public async Task<IEnumerable<WorkspaceTask>> GetManyByIdsAsync(Guid tenantId, List<Guid> ids) =>
        await GetByTenant(tenantId)
            .Where(x => ids.Contains(x.Id))
            .ToListAsync();

    public async Task<PagedResult<WorkspaceTask>> GetPageAsync(Guid tenantId, int page, int pageSize)
    {
        var query = GetByTenant(tenantId);
        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<WorkspaceTask>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            Total = total,
            HasMore = (page * pageSize) < total
        };
    }

    public async Task AddAsync(WorkspaceTask task)
    {
        _context.WorkspaceTasks.Add(task);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(WorkspaceTask task)
    {
        task.UpdatedAt = DateTime.UtcNow;
        _context.WorkspaceTasks.Update(task);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(WorkspaceTask task)
    {
        task.IsDeleted = true;
        task.DeletedAt = DateTime.UtcNow;
        await UpdateAsync(task);
    }

    public async Task HardDeleteAsync(WorkspaceTask task)
    {
        _context.WorkspaceTasks.Remove(task);
        await _context.SaveChangesAsync();
    }
}
```

**Agent Rules:**
- ALL queries explicitly pass `tenantId` parameter (reinforces isolation)
- Use `.AsNoTracking()` for read-only queries
- Pagination: order by CreatedAt descending, then skip/take
- Soft-delete: set IsDeleted + DeletedAt, re-save
- Hard-delete: remove from context (admin only)
- Always `await SaveChangesAsync()` after mutations

### 3.6 Service: Business Logic

```csharp
// Domains/Workspace/Services/IWorkspaceTaskService.cs
public interface IWorkspaceTaskService
{
    Task<WorkspaceTaskResponse> CreateAsync(Guid tenantId, CreateWorkspaceTaskRequest request);
    Task<WorkspaceTaskResponse> GetAsync(Guid tenantId, Guid taskId);
    Task<WorkspaceTaskResponse> UpdateAsync(Guid tenantId, Guid taskId, UpdateWorkspaceTaskRequest request);
    Task DeleteAsync(Guid tenantId, Guid taskId);
    Task<WorkspaceTaskPageResponse> ListAsync(Guid tenantId, int page, int pageSize);
}

// Domains/Workspace/Services/WorkspaceTaskService.cs
public class WorkspaceTaskService : IWorkspaceTaskService
{
    private readonly IWorkspaceTaskRepository _repository;
    private readonly IValidator<CreateWorkspaceTaskRequest> _createValidator;
    private readonly IValidator<UpdateWorkspaceTaskRequest> _updateValidator;
    private readonly ILogger<WorkspaceTaskService> _logger;

    public WorkspaceTaskService(
        IWorkspaceTaskRepository repository,
        IValidator<CreateWorkspaceTaskRequest> createValidator,
        IValidator<UpdateWorkspaceTaskRequest> updateValidator,
        ILogger<WorkspaceTaskService> logger)
    {
        _repository = repository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _logger = logger;
    }

    public async Task<WorkspaceTaskResponse> CreateAsync(Guid tenantId, CreateWorkspaceTaskRequest request)
    {
        // Validate request
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            throw new ValidationException(validation.Errors);

        // Create entity
        var entity = new WorkspaceTask
        {
            TenantId = tenantId,
            Title = request.Title,
            Description = request.Description,
            DueDate = request.DueDate,
            Priority = request.Priority,
            Status = WorkspaceTaskStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _repository.AddAsync(entity);

        _logger.LogInformation(
            "WorkspaceTask created: TenantId={TenantId}, TaskId={TaskId}",
            tenantId, entity.Id);

        return MapToResponse(entity);
    }

    public async Task<WorkspaceTaskResponse> GetAsync(Guid tenantId, Guid taskId)
    {
        var entity = await _repository.GetByIdAsync(tenantId, taskId);
        if (entity == null)
            throw new NotFoundException($"Task {taskId} not found");

        return MapToResponse(entity);
    }

    public async Task<WorkspaceTaskResponse> UpdateAsync(Guid tenantId, Guid taskId, UpdateWorkspaceTaskRequest request)
    {
        var validation = await _updateValidator.ValidateAsync(request);
        if (!validation.IsValid)
            throw new ValidationException(validation.Errors);

        var entity = await _repository.GetByIdAsync(tenantId, taskId);
        if (entity == null)
            throw new NotFoundException($"Task {taskId} not found");

        entity.Title = request.Title ?? entity.Title;
        entity.Description = request.Description ?? entity.Description;
        entity.DueDate = request.DueDate ?? entity.DueDate;
        entity.Priority = request.Priority ?? entity.Priority;
        entity.Status = request.Status ?? entity.Status;
        entity.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(entity);

        _logger.LogInformation(
            "WorkspaceTask updated: TenantId={TenantId}, TaskId={TaskId}",
            tenantId, taskId);

        return MapToResponse(entity);
    }

    public async Task DeleteAsync(Guid tenantId, Guid taskId)
    {
        var entity = await _repository.GetByIdAsync(tenantId, taskId);
        if (entity == null)
            throw new NotFoundException($"Task {taskId} not found");

        await _repository.DeleteAsync(entity);

        _logger.LogInformation(
            "WorkspaceTask deleted: TenantId={TenantId}, TaskId={TaskId}",
            tenantId, taskId);
    }

    public async Task<WorkspaceTaskPageResponse> ListAsync(Guid tenantId, int page, int pageSize)
    {
        var pageResult = await _repository.GetPageAsync(tenantId, page, pageSize);
        return new WorkspaceTaskPageResponse
        {
            Items = pageResult.Items.Select(MapToResponse).ToList(),
            Page = pageResult.Page,
            PageSize = pageResult.PageSize,
            Total = pageResult.Total,
            HasMore = pageResult.HasMore
        };
    }

    private static WorkspaceTaskResponse MapToResponse(WorkspaceTask entity) =>
        new()
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            Title = entity.Title,
            Description = entity.Description,
            DueDate = entity.DueDate,
            Priority = entity.Priority,
            Status = entity.Status,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
}
```

**Agent Rules:**
- Validate request DTOs FIRST
- Always pass `tenantId` explicitly (no relying on implicit tenancy)
- Throw `NotFoundException` for missing records (read as 404)
- Throw `ValidationException` for invalid requests (read as 400)
- Log operations with tenant ID and operation ID
- Never return entities directly; always map to response DTOs
- Use null-coalescing for optional update fields (`??`)

### 3.7 Controller: REST Endpoints

```csharp
// Domains/Workspace/Controllers/WorkspaceTasksController.cs
[ApiController]
[Route("api/v1/workspace/tasks")]
[Authorize]
public class WorkspaceTasksController : ControllerBase
{
    private readonly IWorkspaceTaskService _service;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<WorkspaceTasksController> _logger;

    public WorkspaceTasksController(
        IWorkspaceTaskService service,
        ITenantContext tenantContext,
        ILogger<WorkspaceTasksController> logger)
    {
        _service = service;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    /// <summary>
    /// Create a new workspace task
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(WorkspaceTaskResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateWorkspaceTaskRequest request)
    {
        try
        {
            var response = await _service.CreateAsync(_tenantContext.TenantId, request);
            return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
        }
        catch (ValidationException ex)
        {
            _logger.LogWarning("Validation error creating task: {Message}", ex.Message);
            return BadRequest(new ErrorResponse { Message = ex.Message });
        }
    }

    /// <summary>
    /// Get a workspace task by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(WorkspaceTaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get([FromRoute] Guid id)
    {
        try
        {
            var response = await _service.GetAsync(_tenantContext.TenantId, id);
            return Ok(response);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponse { Message = ex.Message });
        }
    }

    /// <summary>
    /// Update a workspace task
    /// </summary>
    [HttpPatch("{id}")]
    [ProducesResponseType(typeof(WorkspaceTaskResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update([FromRoute] Guid id, [FromBody] UpdateWorkspaceTaskRequest request)
    {
        try
        {
            var response = await _service.UpdateAsync(_tenantContext.TenantId, id, request);
            return Ok(response);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new ErrorResponse { Message = ex.Message });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponse { Message = ex.Message });
        }
    }

    /// <summary>
    /// Delete a workspace task
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        try
        {
            await _service.DeleteAsync(_tenantContext.TenantId, id);
            return NoContent();
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponse { Message = ex.Message });
        }
    }

    /// <summary>
    /// List workspace tasks
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(WorkspaceTaskPageResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var response = await _service.ListAsync(_tenantContext.TenantId, page, pageSize);
        return Ok(response);
    }
}

public record ErrorResponse
{
    public required string Message { get; init; }
}
```

**Agent Rules:**
- Route: `/api/v1/<domain>/<entity-plural>`
- Always include `[Authorize]` on the controller
- Extract tenant ID from ITenantContext DI
- Return `CreatedAtAction` for POST (201)
- Return `Ok()` for GET/PATCH (200)
- Return `NoContent()` for DELETE (204)
- Catch exceptions and map to HTTP status codes
- Include `ProducesResponseType` for OpenAPI docs
- Never expose stack traces to clients

---

## 4. Frappe Integration Pattern (NEW)

### 4.1 Architecture: Frappe as a Remote Data Source

**Problem:** Some entities (Customer, Order) live in Frappe. Print must access them via HTTP.

**Solution:** `IFrappeDocTypeRepository<T>` abstraction layer.

```
Print Service
     ↓
IFrappeDocTypeRepository<Customer>
     ↓
FrappeHttpClient
     ↓
Frappe API (GET /api/resource/Customer/{name})
```

### 4.2 Frappe HTTP Client (Template to Create)

```csharp
// Platform/Frappe/IFrappeHttpClient.cs
public interface IFrappeHttpClient
{
    Task<T?> GetAsync<T>(Guid tenantId, string doctype, string name, CancellationToken ct = default);
    Task<IEnumerable<T>> GetManyAsync<T>(Guid tenantId, string doctype, List<string> names, CancellationToken ct = default);
    Task<T> CreateAsync<T>(Guid tenantId, string doctype, T entity, CancellationToken ct = default);
    Task<T> UpdateAsync<T>(Guid tenantId, string doctype, T entity, CancellationToken ct = default);
    Task DeleteAsync(Guid tenantId, string doctype, string name, CancellationToken ct = default);
    Task<IEnumerable<T>> QueryAsync<T>(Guid tenantId, string doctype, FrappeQuery query, CancellationToken ct = default);
}

public record FrappeQuery
{
    public List<FrappeFilter> Filters { get; init; } = [];
    public int PageLength { get; init; } = 500;
}

public record FrappeFilter
{
    public required string Field { get; init; }
    public required string Operator { get; init; }  // "=", "!=", ">", "<", "like"
    public required object Value { get; init; }
}

// Platform/Frappe/FrappeHttpClient.cs
public class FrappeHttpClient : IFrappeHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly IFrappeCredentialService _credentials;
    private readonly ILogger<FrappeHttpClient> _logger;

    public FrappeHttpClient(
        HttpClient httpClient,
        IFrappeCredentialService credentials,
        ILogger<FrappeHttpClient> logger)
    {
        _httpClient = httpClient;
        _credentials = credentials;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(Guid tenantId, string doctype, string name, CancellationToken ct = default)
    {
        var (siteUrl, apiKey, apiSecret) = await _credentials.GetCredentialsAsync(tenantId);
        var url = $"{siteUrl}/api/resource/{doctype}/{Uri.EscapeDataString(name)}";

        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("token", $"{apiKey}:{apiSecret}");

        try
        {
            var response = await _httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Frappe GET failed: {Doctype}/{Name} - {StatusCode}", doctype, name, response.StatusCode);
                return null;
            }

            var content = await response.Content.ReadAsStringAsync(ct);
            var result = JsonSerializer.Deserialize<FrappeResponse<T>>(content);
            return result?.Data;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Frappe HTTP error: {Doctype}/{Name}", doctype, name);
            throw;
        }
    }

    // ... CreateAsync, UpdateAsync, DeleteAsync, QueryAsync
}

public record FrappeResponse<T>
{
    [JsonPropertyName("data")]
    public required T Data { get; init; }
}
```

### 4.3 Frappe Credential Service

```csharp
// Platform/Frappe/IFrappeCredentialService.cs
public interface IFrappeCredentialService
{
    Task<(string SiteUrl, string ApiKey, string ApiSecret)> GetCredentialsAsync(Guid tenantId);
}

// Platform/Frappe/FrappeCredentialService.cs
public class FrappeCredentialService : IFrappeCredentialService
{
    private readonly IAmazonSecretsManager _secretsManager;
    private readonly ILogger<FrappeCredentialService> _logger;

    public FrappeCredentialService(
        IAmazonSecretsManager secretsManager,
        ILogger<FrappeCredentialService> logger)
    {
        _secretsManager = secretsManager;
        _logger = logger;
    }

    public async Task<(string SiteUrl, string ApiKey, string ApiSecret)> GetCredentialsAsync(Guid tenantId)
    {
        // 1. Get Frappe secret ARN from SSM
        // 2. Fetch secret from Secrets Manager
        // 3. Parse JSON: { "apiKey": "...", "apiSecret": "..." }
        // 4. Get Frappe base URL from SSM
        // 5. Return (siteUrl, apiKey, apiSecret)

        // Example implementation:
        var siteUrl = Environment.GetEnvironmentVariable($"FRAPPE_SITE_URL_{tenantId}") 
            ?? throw new InvalidOperationException($"Frappe site URL not configured for tenant {tenantId}");

        var secretArn = Environment.GetEnvironmentVariable("FRAPPE_SECRET_ARN")
            ?? throw new InvalidOperationException("Frappe secret ARN not configured");

        var secretRequest = new GetSecretValueRequest { SecretId = secretArn };
        var secretResponse = await _secretsManager.GetSecretValueAsync(secretRequest);
        var secrets = JsonSerializer.Deserialize<FrappeSecrets>(secretResponse.SecretString);

        return (siteUrl, secrets!.ApiKey, secrets.ApiSecret);
    }
}

public record FrappeSecrets
{
    [JsonPropertyName("apiKey")]
    public required string ApiKey { get; init; }

    [JsonPropertyName("apiSecret")]
    public required string ApiSecret { get; init; }
}
```

### 4.4 Frappe Repository Pattern

```csharp
// Domains/Customer/Data/Repositories/ICustomerRepository.cs
public interface ICustomerRepository
{
    Task<Customer?> GetByNameAsync(Guid tenantId, string name);
    Task<IEnumerable<Customer>> GetManyByNamesAsync(Guid tenantId, List<string> names);
    Task<Customer> CreateAsync(Guid tenantId, Customer customer);
    Task<Customer> UpdateAsync(Guid tenantId, Customer customer);
    Task DeleteAsync(Guid tenantId, string name);
}

// Domains/Customer/Data/Repositories/CustomerRepository.cs
public class CustomerRepository : ICustomerRepository
{
    private readonly IFrappeHttpClient _frappeClient;
    private readonly ILogger<CustomerRepository> _logger;

    public CustomerRepository(IFrappeHttpClient frappeClient, ILogger<CustomerRepository> logger)
    {
        _frappeClient = frappeClient;
        _logger = logger;
    }

    public async Task<Customer?> GetByNameAsync(Guid tenantId, string name)
    {
        try
        {
            return await _frappeClient.GetAsync<Customer>(tenantId, "Customer", name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get customer: {Name}", name);
            throw;
        }
    }

    public async Task<IEnumerable<Customer>> GetManyByNamesAsync(Guid tenantId, List<string> names)
    {
        return await _frappeClient.GetManyAsync<Customer>(tenantId, "Customer", names);
    }

    public async Task<Customer> CreateAsync(Guid tenantId, Customer customer)
    {
        var created = await _frappeClient.CreateAsync(tenantId, "Customer", customer);
        _logger.LogInformation("Customer created in Frappe: {Name}", customer.Name);
        return created;
    }

    public async Task<Customer> UpdateAsync(Guid tenantId, Customer customer)
    {
        var updated = await _frappeClient.UpdateAsync(tenantId, "Customer", customer);
        _logger.LogInformation("Customer updated in Frappe: {Name}", customer.Name);
        return updated;
    }

    public async Task DeleteAsync(Guid tenantId, string name)
    {
        await _frappeClient.DeleteAsync(tenantId, "Customer", name);
        _logger.LogInformation("Customer deleted from Frappe: {Name}", name);
    }
}
```

### 4.5 Frappe-Backed Service

```csharp
// Domains/Customer/Services/ICustomerService.cs
public interface ICustomerService
{
    Task<CustomerResponse> GetAsync(Guid tenantId, string name);
    Task<CustomerResponse> CreateAsync(Guid tenantId, CreateCustomerRequest request);
    Task<CustomerResponse> UpdateAsync(Guid tenantId, string name, UpdateCustomerRequest request);
    Task DeleteAsync(Guid tenantId, string name);
}

// Domains/Customer/Services/CustomerService.cs
public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repository;
    private readonly IValidator<CreateCustomerRequest> _createValidator;
    private readonly ILogger<CustomerService> _logger;

    public async Task<CustomerResponse> GetAsync(Guid tenantId, string name)
    {
        var customer = await _repository.GetByNameAsync(tenantId, name);
        if (customer == null)
            throw new NotFoundException($"Customer {name} not found");

        return MapToResponse(customer);
    }

    public async Task<CustomerResponse> CreateAsync(Guid tenantId, CreateCustomerRequest request)
    {
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            throw new ValidationException(validation.Errors);

        var customer = new Customer
        {
            Name = request.Name,
            Email = request.Email,
            Phone = request.Phone,
            // ... other fields
        };

        var created = await _repository.CreateAsync(tenantId, customer);
        _logger.LogInformation("Customer created: TenantId={TenantId}, Name={Name}", tenantId, name);
        return MapToResponse(created);
    }

    // ... UpdateAsync, DeleteAsync

    private static CustomerResponse MapToResponse(Customer customer) =>
        new()
        {
            Name = customer.Name,
            Email = customer.Email,
            Phone = customer.Phone,
            // ... other fields
        };
}
```

---

## 5. Database: PostgreSQL vs Frappe Decision Tree

### 5.1 When to Use PostgreSQL (Local Entity)

✅ Use PostgreSQL when:
- Entity is **domain-specific** (WorkspaceTask, ChatMessage)
- **No external integration** needed
- **Tenant-specific schema** (each tenant owns records)
- **Performance-critical** queries (avoid HTTP latency)
- **Local referential integrity** (foreign keys within domain)

❌ Don't use PostgreSQL for:
- Master data (Customer, Order — shared across integrations)
- Systems of record (data lives in ERP/Frappe)

### 5.2 When to Use Frappe (Remote DocType)

✅ Use Frappe when:
- Entity is **shared master data** (Customer, Order, Supplier)
- **Frappe is the system of record**
- **Other integrations read this data** too
- **Business rules enforced in Frappe** (workflow states, approval chains)

❌ Don't use Frappe for:
- Domain-specific state machines (use PostgreSQL + local logic)
- High-latency queries (Frappe HTTP adds 200-500ms per call)
- Temporary/cache data (use PostgreSQL)

### 5.3 Hybrid Approach (Both)

**Scenario:** Print tracks local WorkspaceTasks but syncs with Frappe Customer data.

```csharp
// Local: WorkspaceTaskRepository (PostgreSQL)
var task = await _workspaceTaskRepository.GetByIdAsync(tenantId, taskId);

// Remote: CustomerRepository (Frappe)
var customer = await _customerRepository.GetByNameAsync(tenantId, task.CustomerName);

// Compose: Return unified response
var response = new WorkspaceTaskWithCustomerResponse
{
    Task = MapTaskToResponse(task),
    Customer = MapCustomerToResponse(customer)
};
```

---

## 6. Testing in Generated Prints

### 6.1 Unit Tests (Service Layer)

```csharp
[Collection("WorkspaceTask Service Tests")]
public class WorkspaceTaskServiceTests
{
    private readonly IWorkspaceTaskRepository _mockRepository;
    private readonly IValidator<CreateWorkspaceTaskRequest> _mockValidator;
    private readonly ILogger<WorkspaceTaskService> _mockLogger;
    private readonly WorkspaceTaskService _service;

    public WorkspaceTaskServiceTests()
    {
        _mockRepository = new Mock<IWorkspaceTaskRepository>().Object;
        _mockValidator = new CreateWorkspaceTaskValidator();
        _mockLogger = new Mock<ILogger<WorkspaceTaskService>>().Object;
        _service = new WorkspaceTaskService(_mockRepository, _mockValidator, _mockLogger);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_ReturnsResponse()
    {
        // Arrange
        var tenantId = Guid.NewGuid();
        var request = new CreateWorkspaceTaskRequest { Title = "Task A", Description = "...", DueDate = DateTime.UtcNow.AddDays(1) };

        // Act
        var response = await _service.CreateAsync(tenantId, request);

        // Assert
        Assert.NotNull(response);
        Assert.Equal("Task A", response.Title);
        Assert.Equal(tenantId, response.TenantId);
    }

    [Fact]
    public async Task CreateAsync_WithInvalidTitle_ThrowsValidationException()
    {
        // Arrange: title too long
        var tenantId = Guid.NewGuid();
        var request = new CreateWorkspaceTaskRequest { Title = new string('a', 300), DueDate = DateTime.UtcNow.AddDays(1) };

        // Act & Assert
        await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(tenantId, request));
    }
}
```

### 6.2 Integration Tests (Controller + EF Core)

```csharp
[Collection("Workspace Integration Tests")]
public class WorkspaceTaskControllerIntegrationTests : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly PlatformDbContext _context;
    private readonly HttpClient _client;
    private Guid _tenantId;
    private string _token;

    public async Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>();
        _context = _factory.Services.GetRequiredService<PlatformDbContext>();
        _client = _factory.CreateClient();

        // Setup tenant and JWT
        _tenantId = Guid.NewGuid();
        _token = GenerateTestJwt(_tenantId);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);

        await _context.Database.EnsureDeletedAsync();
        await _context.Database.EnsureCreatedAsync();
    }

    [Fact]
    public async Task Create_WithValidRequest_Returns201()
    {
        // Arrange
        var request = new CreateWorkspaceTaskRequest { Title = "Test Task", Description = "...", DueDate = DateTime.UtcNow.AddDays(1) };
        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PostAsync("/api/v1/workspace/tasks", content);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await JsonSerializer.DeserializeAsync<WorkspaceTaskResponse>(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(_tenantId, result.TenantId);
    }

    [Fact]
    public async Task Get_WithCrossTenantId_Returns404()
    {
        // Arrange: create task in tenant1
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();
        var task = new WorkspaceTask { Id = Guid.NewGuid(), TenantId = tenant1, Title = "Task", DueDate = DateTime.UtcNow };
        _context.WorkspaceTasks.Add(task);
        await _context.SaveChangesAsync();

        // Act: try to read as tenant2
        var token2 = GenerateTestJwt(tenant2);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token2);
        var response = await _client.GetAsync($"/api/v1/workspace/tasks/{task.Id}");

        // Assert: isolation verified
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public async Task DisposeAsync()
    {
        _context.Dispose();
        _client.Dispose();
        _factory.Dispose();
    }

    private string GenerateTestJwt(Guid tenantId)
    {
        // Generate a valid JWT with tenant_id claim for testing
        // (use JwtSecurityTokenHandler or IdentityModel)
        // ... implementation
    }
}
```

### 6.3 Multi-Tenant Isolation Test Suite (Mandatory)

```csharp
[Collection("Multi-Tenant Safety")]
public class MultiTenantIsolationTests : IAsyncLifetime
{
    [Fact]
    public async Task CrossTenantRead_ReturnsNotFound()
    {
        // Verify: tenant B cannot read tenant A's task
    }

    [Fact]
    public async Task CrossTenantUpdate_IsIgnored()
    {
        // Verify: tenant B cannot update tenant A's task
    }

    [Fact]
    public async Task CrossTenantDelete_IsIgnored()
    {
        // Verify: tenant B cannot delete tenant A's task
    }

    [Fact]
    public async Task ListDoesNotSpillAcrossTenants()
    {
        // Verify: pagination doesn't leak tenant A data to tenant B
    }

    [Fact]
    public async Task SoftDeleteIsRespectedAcrossTenants()
    {
        // Verify: tenant A cannot see tenant B's soft-deleted data
    }
}
```

---

## 7. Configuration & Deployment

### 7.1 Dependency Injection Setup

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// Add Forge platform services
builder.Services.AddForgeHosting(builder.Configuration);

// Add domain services
builder.Services.AddWorkspaceModule();
builder.Services.AddChatModule();

// Add Frappe integration
builder.Services.AddFrappeIntegration();

// Add validation
builder.Services.AddFluentValidation(config => config.RegisterValidatorsFromAssembly(typeof(Program).Assembly));

// Add controllers
builder.Services.AddControllers();

var app = builder.Build();

// Use Forge middleware
app.UseForgeHosting();

// Map endpoints
app.MapControllers();

await app.RunAsync();
```

### 7.2 Press Infra Parameters (Read at Startup)

```csharp
// Platform/Infrastructure/DatabaseCredentialsReader.cs
public class DatabaseCredentialsReader
{
    private readonly IConfiguration _config;
    private readonly IAmazonSecretsManager _secretsManager;

    public async Task<string> GetConnectionStringAsync()
    {
        // Read from SSM Parameter Store
        var domain = _config["FORGE_DOMAIN"] ?? throw new InvalidOperationException("FORGE_DOMAIN not set");
        var environment = _config["FORGE_ENVIRONMENT"] ?? throw new InvalidOperationException("FORGE_ENVIRONMENT not set");

        var ssmClient = new AmazonSimpleSystemsManagementClient();

        // Get database endpoint, port, name
        var endpointParam = await ssmClient.GetParameterAsync(new GetParameterRequest
        {
            Name = $"/pervaxis/{domain}/{environment}/db/endpoint"
        });
        var endpoint = endpointParam.Parameter.Value;

        var portParam = await ssmClient.GetParameterAsync(new GetParameterRequest
        {
            Name = $"/pervaxis/{domain}/{environment}/db/port"
        });
        var port = portParam.Parameter.Value;

        var nameParam = await ssmClient.GetParameterAsync(new GetParameterRequest
        {
            Name = $"/pervaxis/{domain}/{environment}/db/name"
        });
        var name = nameParam.Parameter.Value;

        // Get secret ARN, fetch password
        var secretArnParam = await ssmClient.GetParameterAsync(new GetParameterRequest
        {
            Name = $"/pervaxis/{domain}/{environment}/db/secret-arn"
        });
        var secretArn = secretArnParam.Parameter.Value;

        var secretResponse = await _secretsManager.GetSecretValueAsync(new GetSecretValueRequest { SecretId = secretArn });
        var secret = JsonSerializer.Deserialize<RdsSecret>(secretResponse.SecretString);

        // Build connection string
        return $"Host={endpoint};Port={port};Database={name};Username={secret!.Username};Password={secret.Password};SSL Mode=Require;";
    }
}

public record RdsSecret
{
    [JsonPropertyName("username")]
    public required string Username { get; init; }

    [JsonPropertyName("password")]
    public required string Password { get; init; }
}
```

---

## 8. Security Checklist for Print CRUD

### ✅ Mandatory

- [ ] `[Authorize]` on every controller
- [ ] `ITenantContext` injected on every endpoint
- [ ] Multi-tenant query filter in DbContext
- [ ] Cross-tenant access attempt returns 404 (not 403, to prevent tenant enumeration)
- [ ] Request DTOs validated before service call
- [ ] Exceptions don't leak stack traces to client
- [ ] Secrets never logged (redact in logs)
- [ ] SQL injection prevented (parameterized EF Core queries)
- [ ] Pagination respects tenant (filter BEFORE skip/take)

### 🏢 Enterprise

- [ ] Audit trails (who, when, what)
- [ ] Soft-delete with query filter
- [ ] Rate limiting per tenant
- [ ] Frappe errors translated (not leaked to client)
- [ ] Secrets rotation policy (documented)
- [ ] Disaster recovery tests (RDS restore, Frappe failover)

---

## 9. Naming Conventions

| Item | Pattern | Example |
|---|---|---|
| **Controllers** | `{Entity}Controller.cs` | `WorkspaceTasksController.cs` |
| **Services** | `I{Entity}Service.cs`, `{Entity}Service.cs` | `IWorkspaceTaskService.cs` |
| **Repositories** | `I{Entity}Repository.cs`, `{Entity}Repository.cs` | `IWorkspaceTaskRepository.cs` |
| **Request DTOs** | `Create{Entity}Request.cs`, `Update{Entity}Request.cs` | `CreateWorkspaceTaskRequest.cs` |
| **Response DTOs** | `{Entity}Response.cs`, `{Entity}PageResponse.cs` | `WorkspaceTaskResponse.cs` |
| **Validators** | `{RequestType}Validator.cs` | `CreateWorkspaceTaskValidator.cs` |
| **Entities** | `{Entity}.cs` | `WorkspaceTask.cs` |
| **Configuration** | `{Entity}Configuration.cs` | `WorkspaceTaskConfiguration.cs` |
| **Database tables** | `snake_case` | `workspace_tasks` |
| **Routes** | `/api/v1/{domain}/{entity-plural}` | `/api/v1/workspace/tasks` |

---

## 10. Implicit Conventions Agents Might Miss

| Convention | Why It Matters | Evidence in Template |
|---|---|---|
| Tenant claim key = `tenant_id` | JWT parsing | `Platform/Auth/CognitoTokenValidator.cs` |
| Query filters applied before projection | Multi-tenant safety | `Platform/Data/{DbContext}OnModelCreating` |
| Soft-delete query filter in entity config | Deleted records hidden | `Domains/*/Data/Configurations/*Configuration.cs` |
| Outbox for Frappe consistency | Async reliability | `Platform/Data/Outbox/*` |
| DTOs never expose entities | Security, encapsulation | All `Controllers/*` |
| Correlation ID in logs | Troubleshooting | `Platform/Infrastructure/Middleware/*` |
| Secrets from Secrets Manager ARN | Never hardcoded | `Platform/Infrastructure/DatabaseCredentialsReader.cs` |
| Exception types map to HTTP codes | Proper error handling | `Platform/Exceptions/*` |
| Pagination: tenant FIRST, skip/take SECOND | Performance, safety | `Repositories/WorkspaceTaskRepository.GetPageAsync` |

---

**End of CRUD Specification**  
Next: See `PRINT_AGENT_READINESS_ROADMAP.md` for implementation phases.
