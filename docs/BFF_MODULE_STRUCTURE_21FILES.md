# BFF Module Complete Structure (21 Files)

**Updated:** 2026-01-29  
**Previous Documentation:** Incomplete (documented only 12 files)  
**Actual Structure:** 21 files minimum (correctly organized with separation of concerns)

---

## Complete File Structure

```
Domains/{MODULE_NAME}/
│
├── {Module}Module.cs                                      [1]
│
├── Core/
│   │
│   ├── Controllers/
│   │   └── {Module}sController.cs                        [2]
│   │
│   ├── Services/
│   │   ├── I{Module}Service.cs                           [3]
│   │   └── {Module}Service.cs                            [4]
│   │
│   ├── Data/
│   │   ├── {Module}Configuration.cs                      [5]
│   │   ├── I{Module}Repository.cs                        [6]
│   │   └── {Module}Repository.cs                         [7]
│   │
│   ├── Models/
│   │   ├── {Module}.cs                                   [8]
│   │   └── {Module}Status.cs                             [9]
│   │
│   ├── Contracts/
│   │   ├── {Module}Dto.cs                                [10]
│   │   ├── Create{Module}Dto.cs                          [11]
│   │   ├── Update{Module}Dto.cs                          [12]
│   │   └── {Module}PageResponse.cs                       [13]
│   │
│   ├── Validators/
│   │   ├── Create{Module}Validator.cs                    [14]
│   │   ├── Update{Module}Validator.cs                    [15]
│   │   └── List{Module}Validator.cs                      [16]
│   │
│   ├── Constants/
│   │   └── {Module}Constants.cs                          [17]
│   │
│   ├── Mappings/
│   │   └── {Module}Mappings.cs                           [18]
│   │
│   └── Chat/
│       └── {Module}ChatTools.cs                          [19]
│
├── api-contract.json                                      [20]
│
└── README.md                                              [21]

TOTAL: 21 files
```

---

## File Descriptions

### Root Level (1 file)

**1. {Module}Module.cs**
- Implements `IDomainModule`
- Registers all services, repositories, validators in DI container
- Called once during app startup in Program.cs

```csharp
public class InvoicesModule : IDomainModule
{
    public string Name => "Invoices";
    
    public void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<IInvoicesService, InvoicesService>();
        services.AddScoped<IInvoicesRepository, InvoicesRepository>();
        services.AddScoped<CreateInvoiceValidator>();
        services.AddScoped<UpdateInvoiceValidator>();
        services.AddScoped<ListInvoicesValidator>();
    }
}
```

---

### Controllers (1 file)

**2. InvoicesController.cs**
- REST endpoints: GET list, GET by ID, POST, PUT, DELETE
- 5 endpoints total (CRUD)
- Error handling: 400, 404, 409, 412, 500
- Dependency injection of service and logger

---

### Services (2 files)

**3. IInvoicesService.cs**
- Interface defining service contract
- Methods: GetInvoices, GetInvoice, CreateInvoice, UpdateInvoice, DeleteInvoice

**4. InvoicesService.cs**
- Business logic implementation
- Calls repository for data access
- Maps DTOs to entities
- Handles validation, error cases
- Logging throughout

---

### Data Access (3 files)

**5. InvoiceConfiguration.cs**
- EF Core entity mapping (IEntityTypeConfiguration<Invoice>)
- Table name, schema, keys, indexes
- Composite unique constraint on (TenantId, InvoiceNumber)
- Soft delete support

**6. IInvoicesRepository.cs**
- Interface for data access contract
- Methods: GetInvoices, GetInvoiceById, CreateInvoice, UpdateInvoice, DeleteInvoice

**7. InvoicesRepository.cs**
- EF Core implementation
- LINQ queries with tenant isolation
- Pagination support
- Soft delete handling

---

### Models (2 files)

**8. Invoice.cs**
- Domain entity with TenantEntity<Guid> base
- Properties: InvoiceNumber, ClientName, Amount, DueDate, Status, Description
- Timestamps: CreatedAt, UpdatedAt
- Version for optimistic concurrency
- Validation attributes

**9. InvoiceStatus.cs**
- Enum: Draft, Sent, Paid, Overdue, Cancelled
- Used in Invoice entity and DTOs

---

### DTOs (4 files)

**10. InvoiceDto.cs**
- Read model (full response)
- All fields including readonly: id, invoiceNumber, amount, etc.
- CreatedAt, UpdatedAt timestamps
- Version for concurrency

**11. CreateInvoiceDto.cs**
- Create request model
- Required fields: invoiceNumber, clientName, amount, dueDate, status
- Optional: description

**12. UpdateInvoiceDto.cs**
- Update request model
- Same as Create + Version field for optimistic concurrency
- All fields required (even if unchanged)

**13. InvoicePageResponse.cs**
- Paginated list response
- Contains: items (InvoiceDto[]), page, pageSize, totalCount, totalPages

---

### Validators (3 files)

**14. CreateInvoiceValidator.cs**
- FluentValidation for CreateInvoiceDto
- Rules for each field (required, maxLength, format, etc.)

**15. UpdateInvoiceValidator.cs**
- FluentValidation for UpdateInvoiceDto
- Includes version field validation

**16. ListInvoicesValidator.cs**
- FluentValidation for pagination query parameters
- Validates page >= 1, pageSize between 1-100

---

### Constants (1 file)

**17. InvoiceConstants.cs**
- Max lengths for strings
- Pagination defaults and limits
- Status display names
- Validation error messages

---

### Mappings (1 file)

**18. InvoiceMappings.cs**
- Extension methods for DTO ↔ Entity mapping
- ToDto() and FromCreateDto() methods
- Keeps service code clean

---

### Chat Tools (1 file)

**19. InvoicesChatTools.cs**
- LLM integration tools (if AI features enabled)
- Methods for chat to query/modify invoices
- Optional, can be empty placeholder

---

### Configuration (1 file)

**20. api-contract.json**
- Complete REST API specification (CRITICAL)
- 5 endpoints with methods, paths, query params
- All DTOs with field definitions
- Pagination shape
- All error codes
- Used by UI generator in Phase 3

```json
{
  "module": "invoices",
  "endpoints": [
    {
      "id": "list_invoices",
      "path": "/api/v1/invoices",
      "method": "GET",
      "query": ["page", "pageSize"],
      "response": { "type": "InvoicePageResponse" },
      "errors": [400, 500]
    },
    // ... 4 more endpoints
  ],
  "dtos": { ... },
  "pagination": { ... },
  "errors": { ... }
}
```

---

### Documentation (1 file)

**21. README.md**
- Module overview
- Quick start
- Key features
- Dependencies

---

## Why 21 Files?

**Old Structure (12 files - WRONG):**
- ❌ Validators combined in one file
- ❌ No separate interfaces (IService, IRepository)
- ❌ No configuration file (EF mapping)
- ❌ No constants file (validation rules)
- ❌ No mappings file (DTO conversion)
- ❌ No chat tools
- ❌ DTOs in one file
- ❌ No README

**New Structure (21 files - CORRECT):**
- ✅ Separate validator per DTO (3 files)
- ✅ Separate interfaces for service and repository (2 files)
- ✅ EF Core configuration (1 file)
- ✅ Constants extracted (1 file)
- ✅ Mappings isolated (1 file)
- ✅ Chat tools support (1 file)
- ✅ Each DTO in separate file (4 files)
- ✅ README documentation (1 file)

---

## Checklist: BFF Generator MUST Create All 21 Files

**Before returning BFF generation, verify:**

```powershell
$basePath = "{BFF_DOMAIN_PATH}/{MODULE_NAME}"

# Root
Test-Path "$basePath/{Module}Module.cs"

# Controllers (1)
Test-Path "$basePath/Core/Controllers/{Module}sController.cs"

# Services (2)
Test-Path "$basePath/Core/Services/I{Module}Service.cs"
Test-Path "$basePath/Core/Services/{Module}Service.cs"

# Data (3)
Test-Path "$basePath/Core/Data/{Module}Configuration.cs"
Test-Path "$basePath/Core/Data/I{Module}Repository.cs"
Test-Path "$basePath/Core/Data/{Module}Repository.cs"

# Models (2)
Test-Path "$basePath/Core/Models/{Module}.cs"
Test-Path "$basePath/Core/Models/{Module}Status.cs"

# DTOs (4)
Test-Path "$basePath/Core/Contracts/{Module}Dto.cs"
Test-Path "$basePath/Core/Contracts/Create{Module}Dto.cs"
Test-Path "$basePath/Core/Contracts/Update{Module}Dto.cs"
Test-Path "$basePath/Core/Contracts/{Module}PageResponse.cs"

# Validators (3)
Test-Path "$basePath/Core/Validators/Create{Module}Validator.cs"
Test-Path "$basePath/Core/Validators/Update{Module}Validator.cs"
Test-Path "$basePath/Core/Validators/List{Module}Validator.cs"

# Constants (1)
Test-Path "$basePath/Core/Constants/{Module}Constants.cs"

# Mappings (1)
Test-Path "$basePath/Core/Mappings/{Module}Mappings.cs"

# Chat (1)
Test-Path "$basePath/Core/Chat/{Module}ChatTools.cs"

# Config (2)
Test-Path "$basePath/api-contract.json"
Test-Path "$basePath/README.md"

# Count total
$files = Get-ChildItem $basePath -Recurse -File
Write-Host "Total files: $($files.Count)"
# Should output: Total files: 21
```

---

## Documentation Updates Needed

**Update in:**
1. `.kiro/steering/print-full-stack-generator.md` - Change 12 to 21 files
2. `docs/BFF_API_CONTRACT_SPECIFICATION.md` - Add complete file structure
3. `docs/AGENT_INSTRUCTIONS_UPDATED.md` - Update BFF generator instructions
4. `docs/FULLSTACK_GENERATOR_DESIGN_FIX.md` - Reference correct file count

**Key Change:**
- OLD: "BFF generates ~15 files"
- NEW: "BFF generates 21 files minimum"

---

## Why This Matters

1. **Separation of Concerns:** Each responsibility in its own file
2. **Maintainability:** Easy to find and update specific logic
3. **Testability:** Each interface can be mocked independently
4. **Scalability:** Easy to add new validators, mappings, or tools
5. **Industry Standard:** Follows Clean Architecture patterns

---

## Next Steps

1. ✅ Read this document
2. ✅ Update steering file with 21-file structure
3. ✅ Update BFF generator instructions
4. ✅ Regenerate Invoices module with correct 21-file structure
5. ✅ Verify all 21 files created
6. ✅ Proceed to Phase 3 (UI generation)
