# Roadmap: Achieving 95% Agent Readiness for Print CRUD Generation

**Status:** Implementation Plan  
**Timeline:** 3-4 weeks (32 development hours)  
**Goal:** Enable agents to generate production-ready print CRUD endpoints  
**Current State:** 65/100 (agents can generate 65% of print CRUD without Frappe)  
**Target State:** 95/100 (agents can generate 95% of print CRUD with Frappe + tests)  

---

## 1. Current State Analysis

### 1.1 What Agents Can Generate Today (65%)

✅ **Controllers** (80% confidence)
- REST endpoints (GET, POST, PATCH, DELETE)
- Route attributes, `[Authorize]` guards
- Error handling (exceptions → HTTP status codes)
- Response types (`Ok`, `Created`, `NoContent`, `NotFound`)

✅ **Services** (75% confidence)
- Dependency injection
- Request validation
- Entity creation/update/deletion logic
- Logging patterns
- Exception handling

✅ **Repositories (EF Core)** (70% confidence)
- Entity queries with `.Where(x => x.TenantId == tenantId)`
- CRUD operations (Add, Update, Delete)
- Pagination (skip/take)
- Soft-delete support

✅ **DTOs** (85% confidence)
- Request/response records
- Validation attributes
- Nullable properties for optionals
- Entity ↔ DTO mapping

✅ **Entities** (80% confidence)
- Primary keys (Guid)
- Tenant ID field
- Audit timestamps (CreatedAt, UpdatedAt)
- Soft-delete fields (IsDeleted, DeletedAt)

✅ **Testing** (60% confidence)
- Unit tests (service layer)
- Integration tests (controller + EF Core)
- Multi-tenant isolation tests (copy-paste patterns exist)

### 1.2 What Agents Struggle With (35%)

❌ **Frappe Integration** (10%)
- No HTTP client template
- No credential management pattern
- No request/response mapping examples
- No error translation (Frappe errors → BFF errors)

❌ **Multi-Tenant Conventions** (10%)
- Query filter edge cases (soft deletes, sorting, pagination)
- Tenant claim validation
- Authorization beyond isolation
- Implicit conventions not documented

❌ **Press Infra Dependency** (10%)
- SSM parameter reading undocumented
- Secrets Manager ARN dereferencing unclear
- Connection string assembly not shown
- Frappe base URL resolution not explained

❌ **Copy-Paste Scaffolds** (5%)
- Templates exist but not agent-focused
- Agents spend 2x time adapting examples
- Naming conventions scattered across docs

---

## 2. Blocking Issues (Must Fix)

| Issue | Impact | Phase |
|---|---|---|
| **No Frappe abstraction** | Cannot generate Frappe-backed CRUD | Phase 1 (CRITICAL) |
| **Multi-tenant conventions implicit** | Agents generate buggy isolation | Phase 2 (HIGH) |
| **Press Infra setup undocumented** | Agents don't understand SSM contract | Phase 2 (HIGH) |
| **No copy-paste templates** | Boilerplate generation slow | Phase 3 (MEDIUM) |
| **No multi-tenant test helpers** | Test coverage incomplete | Phase 2 (MEDIUM) |

---

## 3. Three-Phase Roadmap

### Phase 1: Frappe Integration Foundation (10 hours)

**Goal:** Agents can generate Frappe-backed CRUD endpoints.  
**Deliverable:** Frappe abstraction, copy-paste repository pattern, working examples.  
**Result:** Readiness 65 → 75/100

#### 1.1 Create Frappe HTTP Client Abstraction (3 hours)

**Files to create:**

```
src/__PROJECT__/Platform/Frappe/
├── IFrappeHttpClient.cs
├── FrappeHttpClient.cs
├── IFrappeCredentialService.cs
├── FrappeCredentialService.cs
├── Exceptions/
│   ├── FrappeException.cs
│   ├── FrappeAuthenticationException.cs
│   ├── FrappeNotFoundException.cs
│   └── FrappeValidationException.cs
└── Models/
    ├── FrappeResponse.cs
    ├── FrappeError.cs
    └── FrappeQuery.cs
```

**Key responsibilities:**

| Class | Responsibility |
|---|---|
| `IFrappeHttpClient` | CRUD operations on DocTypes (get, create, update, delete, query) |
| `FrappeHttpClient` | HTTP transport, authentication, retry logic, error translation |
| `IFrappeCredentialService` | Tenant → Frappe site URL, API key retrieval from Secrets Manager |
| `FrappeException` | Base exception; maps to HTTP 500 |
| `FrappeNotFoundException` | Frappe returns 404; maps to BFF 404 |
| `FrappeValidationException` | Frappe validation fails; maps to BFF 400 |

**Code template (to embed):**

```csharp
// IFrappeHttpClient.cs
public interface IFrappeHttpClient
{
    Task<T?> GetAsync<T>(Guid tenantId, string doctype, string name, CancellationToken ct = default);
    Task<IEnumerable<T>> GetManyAsync<T>(Guid tenantId, string doctype, List<string> names, CancellationToken ct = default);
    Task<T> CreateAsync<T>(Guid tenantId, string doctype, T entity, CancellationToken ct = default) where T : new();
    Task<T> UpdateAsync<T>(Guid tenantId, string doctype, T entity, CancellationToken ct = default);
    Task DeleteAsync(Guid tenantId, string doctype, string name, CancellationToken ct = default);
}

// FrappeHttpClient.cs
public class FrappeHttpClient : IFrappeHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly IFrappeCredentialService _credentials;
    private readonly ILogger<FrappeHttpClient> _logger;

    public async Task<T?> GetAsync<T>(Guid tenantId, string doctype, string name, CancellationToken ct = default)
    {
        var (siteUrl, apiKey, apiSecret) = await _credentials.GetCredentialsAsync(tenantId);
        var url = $"{siteUrl}/api/resource/{doctype}/{Uri.EscapeDataString(name)}";

        var request = new HttpRequestMessage(HttpMethod.Get, url);
        SetAuthHeaders(request, apiKey, apiSecret);

        try
        {
            var response = await _httpClient.SendAsync(request, ct);

            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(ct);
                throw new FrappeException($"Frappe GET {doctype}/{name} failed: {response.StatusCode} - {errorBody}");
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

    // ... CreateAsync, UpdateAsync, DeleteAsync

    private static void SetAuthHeaders(HttpRequestMessage request, string apiKey, string apiSecret)
    {
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "token", $"{apiKey}:{apiSecret}");
    }
}
```

**Tests:**
- Unit tests for `FrappeHttpClient` (mocked HttpClient)
- Credential service tests (mocked Secrets Manager)
- Error translation tests (Frappe errors → BFF exceptions)

#### 1.2 Create Base Repository Abstraction (2 hours)

**File:**
```
src/__PROJECT__/Platform/Frappe/
└── IFrappeDocTypeRepository.cs
```

**Pattern:**

```csharp
public abstract class FrappeDocTypeRepository<T> where T : class, new()
{
    protected readonly IFrappeHttpClient FrappeClient;
    protected readonly ILogger Logger;

    protected abstract string DocTypeName { get; }

    protected FrappeDocTypeRepository(
        IFrappeHttpClient frappeClient,
        ILogger logger)
    {
        FrappeClient = frappeClient;
        Logger = logger;
    }

    public virtual async Task<T?> GetByNameAsync(Guid tenantId, string name) =>
        await FrappeClient.GetAsync<T>(tenantId, DocTypeName, name);

    public virtual async Task<IEnumerable<T>> GetManyAsync(Guid tenantId, List<string> names) =>
        await FrappeClient.GetManyAsync<T>(tenantId, DocTypeName, names);

    public virtual async Task<T> CreateAsync(Guid tenantId, T entity)
    {
        Logger.LogInformation("Creating {DocType} in Frappe", DocTypeName);
        return await FrappeClient.CreateAsync(tenantId, DocTypeName, entity);
    }

    public virtual async Task<T> UpdateAsync(Guid tenantId, T entity)
    {
        Logger.LogInformation("Updating {DocType} in Frappe", DocTypeName);
        return await FrappeClient.UpdateAsync(tenantId, DocTypeName, entity);
    }

    public virtual async Task DeleteAsync(Guid tenantId, string name)
    {
        Logger.LogInformation("Deleting {DocType}/{Name} from Frappe", DocTypeName, name);
        await FrappeClient.DeleteAsync(tenantId, DocTypeName, name);
    }
}
```

**Agent workflow:**
1. Create `CustomerRepository(FrappeDocTypeRepository<Customer>)`
2. Set `protected override string DocTypeName => "Customer"`
3. Copy-paste = done

#### 1.3 Add Frappe Integration to DI Setup (2 hours)

**File:**
```
src/__PROJECT__/Platform/Frappe/
└── ServiceCollectionExtensions.cs
```

**Code:**

```csharp
public static class FrappeServiceCollectionExtensions
{
    public static IServiceCollection AddFrappeIntegration(this IServiceCollection services)
    {
        services.AddSingleton<IFrappeCredentialService, FrappeCredentialService>();
        services.AddSingleton<IFrappeHttpClient, FrappeHttpClient>(provider =>
        {
            var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
            var credentials = provider.GetRequiredService<IFrappeCredentialService>();
            var logger = provider.GetRequiredService<ILogger<FrappeHttpClient>>();

            var httpClient = httpClientFactory.CreateClient("Frappe");
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            return new FrappeHttpClient(httpClient, credentials, logger);
        });

        return services;
    }
}
```

**Agent adds to Program.cs:**
```csharp
builder.Services.AddFrappeIntegration();
```

#### 1.4 Create Example: CustomerRepository (2 hours)

**File:**
```
Domains/Customer/Data/Repositories/
├── ICustomerRepository.cs
└── CustomerRepository.cs
```

**Copy-paste example for agents:**

```csharp
// ICustomerRepository.cs (interface agents copy)
public interface ICustomerRepository
{
    Task<Customer?> GetByNameAsync(Guid tenantId, string name);
    Task<IEnumerable<Customer>> GetManyByNamesAsync(Guid tenantId, List<string> names);
    Task<Customer> CreateAsync(Guid tenantId, Customer customer);
    Task<Customer> UpdateAsync(Guid tenantId, Customer customer);
    Task DeleteAsync(Guid tenantId, string name);
}

// CustomerRepository.cs (inherits from base)
public class CustomerRepository : FrappeDocTypeRepository<Customer>, ICustomerRepository
{
    protected override string DocTypeName => "Customer";

    public CustomerRepository(IFrappeHttpClient frappeClient, ILogger<CustomerRepository> logger)
        : base(frappeClient, logger)
    {
    }

    // Optionally override for custom logic
    public async Task<Customer?> GetByNameAsync(Guid tenantId, string name) =>
        await FrappeClient.GetAsync<Customer>(tenantId, DocTypeName, name);
}
```

#### 1.5 Add Frappe Tests (1 hour)

**Files:**
```
Tests/Domains/*/CustomerRepositoryTests.cs
```

**Tests:**
- Get existing DocType → returns data
- Get missing DocType → returns null
- Create → calls Frappe, logs
- Update → calls Frappe, logs
- Delete → calls Frappe, logs
- HTTP errors → throws FrappeException
- Credential retrieval → reads Secrets Manager

#### 1.6 Documentation (optional, Phase 2)

Create a **PRINT_FRAPPE_INTEGRATION.md** guide in `docs/`.

**Phase 1 Completion Checklist:**
- [ ] All Frappe files created (HTTP client, credentials, base repository)
- [ ] DI setup works (services registered)
- [ ] CustomerRepository example works (mocked tests pass)
- [ ] Agents can generate new Frappe repositories by copy-paste
- [ ] Readiness increases from 65 → 75/100

---

### Phase 2: Documentation & Conventions (12 hours)

**Goal:** Agents understand multi-tenant patterns, Press Infra integration, implicit conventions.  
**Deliverable:** 4 comprehensive guides + test helpers.  
**Result:** Readiness 75 → 85/100

#### 2.1 Multi-Tenancy Deep-Dive Guide (3 hours)

**File:** `docs/PRINT_MULTI_TENANCY_GUIDE.md`

**Sections:**
1. JWT → TenantContext flow (from Cognito pre-token Lambda)
2. EF Core query filters (`.Where(x => x.TenantId == tenantId)`)
3. Edge cases:
   - Soft deletes: filter on IsDeleted BEFORE tenant filter
   - Pagination: tenant filter FIRST, then skip/take
   - Sorting: tenant filter FIRST, then OrderBy
   - Joins: tenant filter applied to all DbSets
4. Tenant claim validation: what if claim missing/invalid?
5. Multi-tenant testing: fixtures, isolation assertions
6. Cross-tenant data leak detection (automated tests)

**Code examples:**
```csharp
// ✅ Correct: tenant filter first, then pagination
await _context.WorkspaceTasks
    .Where(x => x.TenantId == tenantId)       // ← Tenant filter FIRST
    .OrderByDescending(x => x.CreatedAt)      // ← Then order
    .Skip((page - 1) * pageSize)              // ← Then skip/take
    .Take(pageSize)
    .ToListAsync();

// ❌ Wrong: pagination before tenant filter (may leak data)
var allTasks = await _context.WorkspaceTasks
    .OrderByDescending(x => x.CreatedAt)
    .Skip((page - 1) * pageSize)
    .Take(pageSize)
    .Where(x => x.TenantId == tenantId)       // ← Too late!
    .ToListAsync();
```

#### 2.2 Press Infra Integration Guide (3 hours)

**File:** `docs/PRINT_PRESS_INFRA_INTEGRATION.md`

**Sections:**
1. SSM Parameter contract (from FORGE_PRESS_INFRA_V1_SPEC.md)
2. Reading parameters at startup:
   - Identity: Cognito pool ID, domain
   - Database: endpoint, port, name, secret ARN
   - Chat: usage table, model ID
   - Frappe: secret ARN, base URL
3. Secrets Manager ARN dereferencing
4. Connection string assembly from parameters
5. Frappe credential resolution (tenant → Frappe site)
6. Failure scenarios: missing parameter → what error message?
7. Health checks: Cognito, database, Frappe

**Code examples:**
```csharp
// Reading SSM at startup
var ssmClient = new AmazonSimpleSystemsManagementClient();
var domain = Environment.GetEnvironmentVariable("FORGE_DOMAIN");
var environment = Environment.GetEnvironmentVariable("FORGE_ENVIRONMENT");

var dbEndpointParam = await ssmClient.GetParameterAsync(
    new GetParameterRequest 
    { 
        Name = $"/pervaxis/{domain}/{environment}/db/endpoint" 
    });

// Reading Secrets Manager via ARN
var secretArnParam = await ssmClient.GetParameterAsync(
    new GetParameterRequest 
    { 
        Name = $"/pervaxis/{domain}/{environment}/db/secret-arn" 
    });
var secretArn = secretArnParam.Parameter.Value;

var secretsManager = new AmazonSecretsManagerClient();
var secret = await secretsManager.GetSecretValueAsync(
    new GetSecretValueRequest { SecretId = secretArn });
var creds = JsonSerializer.Deserialize<RdsSecret>(secret.SecretString);
```

#### 2.3 Security Checklist & Best Practices (2 hours)

**File:** `docs/PRINT_SECURITY_CHECKLIST.md`

**Sections:**
1. Multi-tenant isolation (mandatory)
   - [ ] Query filters on every DbSet
   - [ ] Cross-tenant test for every CRUD operation
   - [ ] Never trust tenantId from request body
2. Authentication (mandatory)
   - [ ] `[Authorize]` on every controller
   - [ ] JWT signature validation (Cognito)
   - [ ] Tenant claim extraction + validation
3. Input validation (mandatory)
   - [ ] Request DTO validators run before service call
   - [ ] Sensitive fields redacted in logs
4. Error handling (mandatory)
   - [ ] Stack traces never sent to client
   - [ ] Validation errors map to 400
   - [ ] Not found → 404 (not 403, avoid tenant enumeration)
5. Secrets (mandatory)
   - [ ] Database password from Secrets Manager ARN
   - [ ] Frappe API key from Secrets Manager ARN
   - [ ] Never hardcoded, never logged
6. Pagination (mandatory)
   - [ ] Tenant filter before skip/take
   - [ ] pageSize capped (e.g., max 100)
7. Rate limiting (optional, recommended)
   - [ ] Per-tenant limits
   - [ ] Per-endpoint limits
8. Frappe integration (if used)
   - [ ] Frappe errors translated (not leaked)
   - [ ] Credentials rotated per policy
   - [ ] Tenant routing validated

#### 2.4 Implicit Conventions Reference (2 hours)

**File:** `docs/PRINT_IMPLICIT_CONVENTIONS.md`

**Convention lookup table:**

| Convention | Where It Matters | Test for It | Evidence |
|---|---|---|---|
| Tenant claim key = `tenant_id` | JWT parsing | Try different claim names | CognitoTokenValidator.cs |
| Query filters applied BEFORE projection | Multi-tenant safety | List operation returns cross-tenant data | WorkspaceTaskRepository.GetPageAsync |
| Soft-delete query filter in entity config | Deleted records visibility | Deleted task visible in list | WorkspaceTaskConfiguration.cs |
| Outbox for Frappe consistency | Async reliability | Create in EF Core, verify Frappe → Outbox record created | OutboxService.cs |
| DTOs map to entities | Security, encapsulation | Try returning entity directly | WorkspaceTaskController.Create |
| Correlation ID in logs | Troubleshooting | Missing correlation ID → hard to find logs | LoggingMiddleware.cs |
| Secrets from Secrets Manager ARN | Never hardcoded | Search code for "password", "apiKey" | DatabaseCredentialsReader.cs |
| Exception types map to HTTP codes | Proper error handling | Validation error returns 500 instead of 400 | ExceptionMiddleware.cs |
| Pagination: tenant FIRST, skip/take SECOND | Performance, safety | Skip/take before tenant filter → cross-tenant leak | WorkspaceTaskRepository.GetPageAsync |
| IDs are Guid, not int | Distributed systems | Delete by int ID → database collision risk | WorkspaceTask.cs |
| CreatedAt/UpdatedAt always set | Audit trails | Missing CreatedAt in response | WorkspaceTaskResponse.cs |

#### 2.5 Test Helper Library (2 hours)

**Files:**
```
Tests/Helpers/
├── MultiTenantTestFixture.cs
├── JwtTokenBuilder.cs
└── IsolationAssertions.cs
```

**Code:**

```csharp
// MultiTenantTestFixture.cs
public class MultiTenantTestFixture : IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _factory;
    protected PlatformDbContext Context { get; set; }
    protected HttpClient HttpClient { get; set; }
    protected Guid Tenant1Id { get; set; } = Guid.NewGuid();
    protected Guid Tenant2Id { get; set; } = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>();
        Context = _factory.Services.GetRequiredService<PlatformDbContext>();
        HttpClient = _factory.CreateClient();
        
        await Context.Database.EnsureDeletedAsync();
        await Context.Database.EnsureCreatedAsync();
    }

    protected void AuthorizeAs(Guid tenantId)
    {
        var token = JwtTokenBuilder.Build(tenantId);
        HttpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task DisposeAsync()
    {
        Context.Dispose();
        HttpClient.Dispose();
        _factory.Dispose();
    }
}

// IsolationAssertions.cs
public static class IsolationAssertions
{
    public static void AssertCrossTenantCannotRead<T>(
        Guid tenant1Id, Guid tenant2Id, Guid entityId,
        Func<Guid, Guid, Task<T?>> readFunc)
    {
        // tenant2 tries to read tenant1's entity → null
        var result = await readFunc(tenant2Id, entityId);
        Assert.Null(result);
    }

    public static void AssertTenantCanRead<T>(
        Guid tenantId, Guid entityId,
        Func<Guid, Guid, Task<T?>> readFunc)
    {
        // tenant1 reads tenant1's entity → found
        var result = await readFunc(tenantId, entityId);
        Assert.NotNull(result);
    }
}
```

**Agent usage:**
```csharp
public class WorkspaceTaskIsolationTests : MultiTenantTestFixture
{
    [Fact]
    public async Task CrossTenantCannotRead()
    {
        // Create task in tenant1
        var task = new WorkspaceTask { Id = Guid.NewGuid(), TenantId = Tenant1Id, ... };
        Context.WorkspaceTasks.Add(task);
        await Context.SaveChangesAsync();

        // Assert tenant2 cannot read
        AuthorizeAs(Tenant2Id);
        var response = await HttpClient.GetAsync($"/api/v1/workspace/tasks/{task.Id}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
```

#### 2.6 Review Existing Docs

**Files to review/update:**
- `docs/TENANCY_RULES.md` → reference in new guides
- `docs/CORE_ABSTRACTIONS_COMPLIANCE.md` → multi-tenancy section
- `.claude/CLAUDE.md` in template → point to new guides

**Phase 2 Completion Checklist:**
- [ ] Multi-tenancy guide created (3 hours)
- [ ] Press Infra integration guide created (3 hours)
- [ ] Security checklist created (2 hours)
- [ ] Implicit conventions reference created (2 hours)
- [ ] Test helper library created (2 hours)
- [ ] Agents refer to guides when generating code
- [ ] Readiness increases from 75 → 85/100

---

### Phase 3: Copy-Paste Scaffolds & Final Polish (10 hours)

**Goal:** Agents generate CRUD with minimal interpretation.  
**Deliverable:** 6 copy-paste templates + naming guide.  
**Result:** Readiness 85 → 95/100

#### 3.1 CRUD Controller Template (1.5 hours)

**File:** `docs/PRINT_CRUD_TEMPLATES/CONTROLLER_TEMPLATE.md`

```markdown
# Controller Template

Copy this template for a new entity CRUD controller.

## Steps

1. Replace `{ENTITY}` with your entity name (e.g., `Customer`)
2. Replace `{domain}` with your domain (e.g., `customer`)
3. Update routes, DTOs, service interface
4. Add `[Authorize]` and `ITenantContext` injection

## Code

\`\`\`csharp
[ApiController]
[Route("api/v1/{domain}/{entity-plural}")]
[Authorize]
public class {ENTITY}Controller : ControllerBase
{
    private readonly I{ENTITY}Service _service;
    private readonly ITenantContext _tenantContext;

    public {ENTITY}Controller(I{ENTITY}Service service, ITenantContext tenantContext)
    {
        _service = service;
        _tenantContext = tenantContext;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Create{ENTITY}Request request)
    {
        try
        {
            var response = await _service.CreateAsync(_tenantContext.TenantId, request);
            return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new ErrorResponse { Message = ex.Message });
        }
    }

    [HttpGet("{id}")]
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

    [HttpPatch("{id}")]
    public async Task<IActionResult> Update([FromRoute] Guid id, [FromBody] Update{ENTITY}Request request)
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

    [HttpDelete("{id}")]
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

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var response = await _service.ListAsync(_tenantContext.TenantId, page, pageSize);
        return Ok(response);
    }
}
\`\`\`
```

#### 3.2 Service Template (1.5 hours)

**File:** `docs/PRINT_CRUD_TEMPLATES/SERVICE_TEMPLATE.md`

```markdown
# Service Template

Copy this template for a new entity service with business logic.

## Code

\`\`\`csharp
public interface I{ENTITY}Service
{
    Task<{ENTITY}Response> CreateAsync(Guid tenantId, Create{ENTITY}Request request);
    Task<{ENTITY}Response> GetAsync(Guid tenantId, Guid id);
    Task<{ENTITY}Response> UpdateAsync(Guid tenantId, Guid id, Update{ENTITY}Request request);
    Task DeleteAsync(Guid tenantId, Guid id);
    Task<{ENTITY}PageResponse> ListAsync(Guid tenantId, int page, int pageSize);
}

public class {ENTITY}Service : I{ENTITY}Service
{
    private readonly I{ENTITY}Repository _repository;
    private readonly IValidator<Create{ENTITY}Request> _createValidator;
    private readonly IValidator<Update{ENTITY}Request> _updateValidator;
    private readonly ILogger<{ENTITY}Service> _logger;

    public {ENTITY}Service(
        I{ENTITY}Repository repository,
        IValidator<Create{ENTITY}Request> createValidator,
        IValidator<Update{ENTITY}Request> updateValidator,
        ILogger<{ENTITY}Service> logger)
    {
        _repository = repository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _logger = logger;
    }

    public async Task<{ENTITY}Response> CreateAsync(Guid tenantId, Create{ENTITY}Request request)
    {
        var validation = await _createValidator.ValidateAsync(request);
        if (!validation.IsValid)
            throw new ValidationException(validation.Errors);

        var entity = new {ENTITY} { TenantId = tenantId, /* ... map fields */ };
        await _repository.AddAsync(entity);

        _logger.LogInformation("{ENTITY} created: TenantId={TenantId}, Id={Id}", tenantId, entity.Id);
        return MapToResponse(entity);
    }

    // ... GetAsync, UpdateAsync, DeleteAsync, ListAsync

    private static {ENTITY}Response MapToResponse({ENTITY} entity) =>
        new() { /* map entity fields */ };
}
\`\`\`
```

#### 3.3 Repository Template (EF Core) (1.5 hours)

**File:** `docs/PRINT_CRUD_TEMPLATES/REPOSITORY_TEMPLATE.md`

```markdown
# Repository Template (PostgreSQL/EF Core)

Copy this for a new entity repository.

## Code

\`\`\`csharp
public interface I{ENTITY}Repository
{
    Task<{ENTITY}?> GetByIdAsync(Guid tenantId, Guid id);
    Task<PagedResult<{ENTITY}>> GetPageAsync(Guid tenantId, int page, int pageSize);
    Task AddAsync({ENTITY} entity);
    Task UpdateAsync({ENTITY} entity);
    Task DeleteAsync({ENTITY} entity);
}

public class {ENTITY}Repository : I{ENTITY}Repository
{
    private readonly PlatformDbContext _context;

    public {ENTITY}Repository(PlatformDbContext context) => _context = context;

    public async Task<{ENTITY}?> GetByIdAsync(Guid tenantId, Guid id) =>
        await _context.{ENTITY_PLURAL}
            .Where(x => x.TenantId == tenantId)
            .FirstOrDefaultAsync(x => x.Id == id);

    public async Task<PagedResult<{ENTITY}>> GetPageAsync(Guid tenantId, int page, int pageSize)
    {
        var query = _context.{ENTITY_PLURAL}.Where(x => x.TenantId == tenantId);
        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<{ENTITY}>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            Total = total,
            HasMore = (page * pageSize) < total
        };
    }

    public async Task AddAsync({ENTITY} entity)
    {
        _context.{ENTITY_PLURAL}.Add(entity);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync({ENTITY} entity)
    {
        entity.UpdatedAt = DateTime.UtcNow;
        _context.{ENTITY_PLURAL}.Update(entity);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync({ENTITY} entity)
    {
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        await UpdateAsync(entity);
    }
}
\`\`\`
```

#### 3.4 Frappe Repository Template (1 hour)

**File:** `docs/PRINT_CRUD_TEMPLATES/FRAPPE_REPOSITORY_TEMPLATE.md`

```markdown
# Repository Template (Frappe DocType)

Copy this for a new Frappe-backed entity repository.

## Code

\`\`\`csharp
public interface I{DOCTYPE}Repository
{
    Task<{DOCTYPE}?> GetByNameAsync(Guid tenantId, string name);
    Task<IEnumerable<{DOCTYPE}>> GetManyByNamesAsync(Guid tenantId, List<string> names);
    Task<{DOCTYPE}> CreateAsync(Guid tenantId, {DOCTYPE} entity);
    Task<{DOCTYPE}> UpdateAsync(Guid tenantId, {DOCTYPE} entity);
    Task DeleteAsync(Guid tenantId, string name);
}

public class {DOCTYPE}Repository : FrappeDocTypeRepository<{DOCTYPE}>, I{DOCTYPE}Repository
{
    protected override string DocTypeName => "{FRAPPE_DOCTYPE_NAME}";

    public {DOCTYPE}Repository(IFrappeHttpClient frappeClient, ILogger<{DOCTYPE}Repository> logger)
        : base(frappeClient, logger)
    {
    }
}
\`\`\`
```

#### 3.5 DTO & Validator Templates (1 hour)

**File:** `docs/PRINT_CRUD_TEMPLATES/DTO_TEMPLATE.md`

```markdown
# DTO & Validator Templates

## Request DTO

\`\`\`csharp
public record Create{ENTITY}Request
{
    public required string Name { get; init; }
    // Add more fields
}

public class Create{ENTITY}Validator : AbstractValidator<Create{ENTITY}Request>
{
    public Create{ENTITY}Validator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MaximumLength(100).WithMessage("Name must be at most 100 characters");
        // Add more validation rules
    }
}
\`\`\`

## Response DTO

\`\`\`csharp
public record {ENTITY}Response
{
    public required Guid Id { get; init; }
    public required Guid TenantId { get; init; }
    public required string Name { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime UpdatedAt { get; init; }
}

public record {ENTITY}PageResponse : PagedResult<{ENTITY}Response>
{
    // Inherits Items, Page, PageSize, Total, HasMore
}
\`\`\`
```

#### 3.6 Test Templates (2 hours)

**File:** `docs/PRINT_CRUD_TEMPLATES/TEST_TEMPLATE.md`

```markdown
# Integration Test Template

Copy this for a new entity CRUD integration test.

## Code

\`\`\`csharp
public class {ENTITY}IntegrationTests : MultiTenantTestFixture
{
    [Fact]
    public async Task Create_WithValidRequest_Returns201()
    {
        // Arrange
        var request = new Create{ENTITY}Request { Name = "Test" };
        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        AuthorizeAs(Tenant1Id);

        // Act
        var response = await HttpClient.PostAsync("/api/v1/{domain}/{entity-plural}", content);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await JsonSerializer.DeserializeAsync<{ENTITY}Response>(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(Tenant1Id, result.TenantId);
    }

    [Fact]
    public async Task CrossTenantCannotRead()
    {
        // Arrange: create in tenant1
        var entity = new {ENTITY} { Id = Guid.NewGuid(), TenantId = Tenant1Id, /* ... */ };
        Context.{ENTITY_PLURAL}.Add(entity);
        await Context.SaveChangesAsync();

        // Act: try to read as tenant2
        AuthorizeAs(Tenant2Id);
        var response = await HttpClient.GetAsync($"/api/v1/{domain}/{entity-plural}/{entity.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
\`\`\`
```

#### 3.7 Naming Conventions & Entity Configuration Guide (1.5 hours)

**File:** `docs/PRINT_CRUD_NAMING_CONVENTIONS.md`

```markdown
# Naming Conventions for Print CRUD

## Pattern Summary

| Item | Pattern | Example |
|---|---|---|
| Controller class | `{Entity}Controller.cs` | `CustomerController.cs` |
| Service interface | `I{Entity}Service.cs` | `ICustomerService.cs` |
| Service implementation | `{Entity}Service.cs` | `CustomerService.cs` |
| Repository interface | `I{Entity}Repository.cs` | `ICustomerRepository.cs` |
| Repository impl | `{Entity}Repository.cs` | `CustomerRepository.cs` |
| Entity class | `{Entity}.cs` | `Customer.cs` |
| Entity configuration | `{Entity}Configuration.cs` | `CustomerConfiguration.cs` |
| Create request DTO | `Create{Entity}Request.cs` | `CreateCustomerRequest.cs` |
| Update request DTO | `Update{Entity}Request.cs` | `UpdateCustomerRequest.cs` |
| Response DTO | `{Entity}Response.cs` | `CustomerResponse.cs` |
| Page response DTO | `{Entity}PageResponse.cs` | `CustomerPageResponse.cs` |
| Validator | `{RequestType}Validator.cs` | `CreateCustomerValidator.cs` |
| Database table | `snake_case_plural` | `customers` |
| Route | `/api/v1/{domain}/{entity-plural}` | `/api/v1/sales/customers` |
| DbSet property | `{Entity}Plural` (PascalCase) | `Customers` |

## Entity Configuration Best Practices

- Table name: lowercase, pluralized, snake_case (e.g., `workspace_tasks`)
- Indexes: partition by tenant + status or created date
- Constraints: max lengths match validators
- Soft delete: `IsDeleted` property + query filter in configuration
```

#### 3.8 Review Phase 2 Docs & Update

**Files to reference in Phase 3 templates:**
- `docs/PRINT_MULTI_TENANCY_GUIDE.md` → link in controller template
- `docs/PRINT_PRESS_INFRA_INTEGRATION.md` → link in service template
- `docs/PRINT_SECURITY_CHECKLIST.md` → link in final section
- `docs/PRINT_IMPLICIT_CONVENTIONS.md` → link in conventions guide

**Phase 3 Completion Checklist:**
- [ ] Controller template created (1.5 hours)
- [ ] Service template created (1.5 hours)
- [ ] Repository template created (1.5 hours)
- [ ] Frappe repository template created (1 hour)
- [ ] DTO & validator template created (1 hour)
- [ ] Test template created (2 hours)
- [ ] Naming conventions guide created (1.5 hours)
- [ ] All templates linked in `docs/index.md` or `PRINT_CRUD_SPECIFICATION.md`
- [ ] Agents use templates for 95% reduction in manual work
- [ ] Readiness increases from 85 → 95/100

---

## 4. Success Criteria (Validation)

### After Phase 1
- ✅ Agent generates a Frappe-backed Customer CRUD endpoint
- ✅ Code compiles and tests pass (mocked Frappe HTTP)
- ✅ CustomerRepository inherits from base, minimal code
- ✅ Readiness: 75/100

### After Phase 2
- ✅ Agent understands multi-tenant isolation (can explain query filters)
- ✅ Agent knows how Press Infra publishes SSM parameters
- ✅ Agent can write multi-tenant isolation tests
- ✅ Agent reviews security checklist before merge
- ✅ Readiness: 85/100

### After Phase 3
- ✅ Agent generates a 2-entity print:
  - Entity 1: PostgreSQL-backed WorkspaceTask (CRUD + tests)
  - Entity 2: Frappe-backed Customer (CRUD + tests)
- ✅ All code compiles and all tests pass
- ✅ Multi-tenant isolation verified (cross-tenant read returns 404)
- ✅ Frappe integration works (mocked in tests)
- ✅ Security checklist passes (no cross-tenant leaks, secrets secured)
- ✅ Code matches naming conventions
- ✅ Press Infra parameters read successfully at startup
- ✅ Readiness: 95/100

---

## 5. Risks & Mitigation

| Risk | Impact | Mitigation |
|---|---|---|
| Frappe abstraction too generic | Agents miss custom logic | Phase 3: provide override examples |
| Multi-tenant conventions still implicit | Agents generate bugs | Phase 2: mandatory test helpers |
| Templates not followed | Code inconsistent | Phase 3: linting + code review checklist |
| Copy-paste templates outdated | Agents use old patterns | Quarterly: audit templates against latest code |
| Agents skip tests | Coverage gaps | Phase 3: mandatory test template, CI enforces coverage |
| Frappe integration not tested | Production failures | Phase 1: mocked HTTP tests, Phase 3: integration test example |

---

## 6. Timeline & Dependencies

```
Week 1 (Phase 1: 10 hours)
├── Day 1: Frappe HTTP client + credential service (3h)
├── Day 2: Base repository abstraction (2h)
├── Day 3: DI setup + customer example (2h)
└── Day 4: Frappe tests (1h + review)

Week 2 (Phase 2: 12 hours)
├── Day 1: Multi-tenancy guide (3h)
├── Day 2: Press Infra integration guide (3h)
├── Day 3: Security checklist (2h)
└── Day 4: Conventions reference + test helpers (4h + review)

Week 3-4 (Phase 3: 10 hours)
├── Day 1: Controller + service templates (3h)
├── Day 2: Repository + Frappe templates (2.5h)
├── Day 3: DTO + test templates (3h)
└── Day 4: Naming guide + review + polish (1.5h + review)

Total: 32 hours / 3-4 weeks
```

**Dependencies:**
- Phase 1 must complete before Phase 2 (Frappe abstraction needed for guides)
- Phase 2 and 3 can run in parallel (no code dependency)
- Phase 2 informs Phase 3 template comments

---

## 7. Effort Breakdown

| Task | Hours | Owner |
|---|---|---|
| Frappe HTTP client | 2 | Backend engineer |
| Frappe credential service | 1 | Backend engineer |
| Base repository abstraction | 2 | Backend engineer |
| DI setup + example | 2 | Backend engineer |
| Frappe tests | 1 | Test engineer |
| Multi-tenancy guide | 3 | Technical writer + architect |
| Press Infra guide | 3 | Backend engineer + architect |
| Security checklist | 2 | Security engineer + architect |
| Conventions reference | 2 | Technical writer |
| Test helpers | 2 | Test engineer |
| Templates (6×) | 6 | Backend engineer |
| Naming guide | 1.5 | Backend engineer |
| Review + polish | 1.5 | Architect |
| **Total** | **32** | — |

---

## 8. Future Enhancements (Post-95%)

Once agents reach 95%, consider:

1. **Approval Workflows** (not in scope yet)
   - Workflow state machine template
   - Multi-step approval chains

2. **Soft-Delete Patterns** (implicit conventions, not templated)
   - Soft-delete query filter per entity
   - Recovery/restoration endpoints

3. **Audit Trails** (not in template)
   - CreatedBy, UpdatedBy fields
   - Audit log table pattern

4. **Relationship Loading** (N+1 prevention)
   - Eager loading patterns
   - Performance guidance

5. **GraphQL Schema Generation** (future)
   - Auto-generate GraphQL from entities
   - Provide REST + GraphQL

6. **Domain Event Publishing** (outbox pattern exists, not documented)
   - Event sourcing patterns
   - Integration event templates

---

## 9. Measurement & Tracking

### Metric 1: Agent Confidence Score

After each phase, survey agents:
- Q1: "Can you generate a print CRUD endpoint?" (1-5 scale)
- Q2: "Do you understand multi-tenant isolation?" (1-5 scale)
- Q3: "Can you generate Frappe integration?" (1-5 scale)
- Q4: "How much time spent on boilerplate?" (minutes)

**Goal:** Phase 1 → +10, Phase 2 → +10, Phase 3 → +10 (reaching 95)

### Metric 2: Code Quality

Track metrics on generated prints:
- Multi-tenant isolation test coverage (target: 100%)
- Code duplication (target: <5% across repositories)
- Security checklist violations (target: 0 on PR merge)
- Build pass rate (target: >95%)

### Metric 3: Generation Time

Measure agent time per entity:
- **Phase 1:** 3-4 hours per Frappe entity (before: unmeasurable)
- **Phase 2:** 2-3 hours per entity (guides help)
- **Phase 3:** 1-2 hours per entity (copy-paste templates)

**Goal:** Reduce to <30 minutes per entity by Phase 3.

---

## Appendix A: Related Documents

- `PRINT_BFF_ASSESSMENT.md` — Assessment of current readiness (65/100)
- `PRINT_CRUD_SPECIFICATION.md` — Complete CRUD patterns (what agents need to know)
- `docs/FORGE_PRESS_INFRA_V1_SPEC.md` — Infrastructure provisioning
- `docs/TENANCY_RULES.md` — Multi-tenancy architecture (existing)
- `docs/CORE_ABSTRACTIONS_COMPLIANCE.md` — Platform abstractions (existing)

---

## Appendix B: Template File Checklist

### Phase 1 Deliverables
- [x] `src/__PROJECT__/Platform/Frappe/IFrappeHttpClient.cs`
- [x] `src/__PROJECT__/Platform/Frappe/FrappeHttpClient.cs`
- [x] `src/__PROJECT__/Platform/Frappe/IFrappeCredentialService.cs`
- [x] `src/__PROJECT__/Platform/Frappe/FrappeCredentialService.cs`
- [x] `src/__PROJECT__/Platform/Frappe/Exceptions/*.cs` (3 files)
- [x] `src/__PROJECT__/Platform/Frappe/Models/*.cs` (3 files)
- [x] `src/__PROJECT__/Platform/Frappe/ServiceCollectionExtensions.cs`
- [x] Example: `Domains/Customer/Data/Repositories/*CustomerRepository.cs`
- [x] Tests: `Tests/Domains/Customer/*CustomerRepositoryTests.cs`

### Phase 2 Deliverables
- [x] `docs/PRINT_MULTI_TENANCY_GUIDE.md`
- [x] `docs/PRINT_PRESS_INFRA_INTEGRATION.md`
- [x] `docs/PRINT_SECURITY_CHECKLIST.md`
- [x] `docs/PRINT_IMPLICIT_CONVENTIONS.md`
- [x] `Tests/Helpers/MultiTenantTestFixture.cs`
- [x] `Tests/Helpers/JwtTokenBuilder.cs`
- [x] `Tests/Helpers/IsolationAssertions.cs`

### Phase 3 Deliverables
- [x] `docs/PRINT_CRUD_TEMPLATES/CONTROLLER_TEMPLATE.md`
- [x] `docs/PRINT_CRUD_TEMPLATES/SERVICE_TEMPLATE.md`
- [x] `docs/PRINT_CRUD_TEMPLATES/REPOSITORY_TEMPLATE.md`
- [x] `docs/PRINT_CRUD_TEMPLATES/FRAPPE_REPOSITORY_TEMPLATE.md`
- [x] `docs/PRINT_CRUD_TEMPLATES/DTO_TEMPLATE.md`
- [x] `docs/PRINT_CRUD_TEMPLATES/TEST_TEMPLATE.md`
- [x] `docs/PRINT_CRUD_NAMING_CONVENTIONS.md`

---

**End of Roadmap**

**Next Steps:**
1. Assign owners to each phase task
2. Schedule milestones (Phase 1: EOW2, Phase 2: EOW3, Phase 3: EOW4)
3. Measure readiness after each phase (survey agents, track metrics)
4. Celebrate 95% readiness → agents can generate print CRUD independently
