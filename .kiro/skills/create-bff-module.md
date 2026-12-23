/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */

# Skill: create-bff-module – Generate REST API CRUD Modules

**How to ask:**
```
Create a BFF module for entity "User" with fields: id, email, firstName, lastName, isActive
```

**Example:**
```
Create a BFF module:
- Entity: Product
- Fields: id (guid), sku (string, unique), name (string), price (decimal), stock (int), isActive (bool)
- Relationships: category (one-to-many to Category)
```

---

## Overview

The `create-bff-module` skill generates production-ready REST API CRUD modules for BFF (Backend for Frontend) services. It creates Controllers, Services, DTOs, Repository patterns, database migrations, and comprehensive unit tests.

**Generated Output:**
- Controller with CRUD endpoints
- Service interface & implementation
- Request/Response DTOs (using `record` + `required`)
- EF Core entity & DbSet
- Database migration
- Unit tests (xUnit)

**Conventions:**
- Follows all C# best practices (nullable enabled, warnings as errors)
- Uses async/await throughout
- Implements dependency injection
- Includes XML documentation
- Entity Framework Core patterns

---

## Workflow

### 1. Understand Module Requirements

User provides:
- Entity name (e.g., `Product`)
- Fields with types and validation
- Optional relationships
- Optional custom business logic

### 2. Validate Using module-properties Skill

Skill validates:
- Entity name (PascalCase, singular)
- Field names (camelCase)
- Field types (supported types only)
- Relationships (valid references)

### 3. Generate CRUD Code

**Controller** (`ProductsController.cs`):
```csharp
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _service;
    
    // GET /api/products
    // GET /api/products/{id}
    // POST /api/products
    // PUT /api/products/{id}
    // DELETE /api/products/{id}
}
```

**Service** (`IProductService.cs` + `ProductService.cs`):
- Interface definition
- Implementation with business logic
- Dependency injection
- Error handling and logging

**DTOs** (`CreateProductRequest.cs`, `UpdateProductRequest.cs`, `ProductResponse.cs`):
- Using `record` type
- Using `required` modifier
- Validation attributes
- XML documentation

**Entity** (`Product.cs`):
- EF Core entity
- Property annotations
- Relationships
- Timestamps (CreatedAt, UpdatedAt)

**Repository** (if needed):
- EF Core DbContext usage
- LINQ queries
- Async patterns
- Error handling

**Migration** (`AddProductTable.cs`):
- Create table with all fields
- Add indexes
- Add constraints
- Add relationships

**Tests** (`ProductServiceTests.cs`, `ProductsControllerTests.cs`):
- xUnit + Moq
- Happy path tests
- Error handling tests
- Validation tests
- 80%+ coverage

### 4. Verify Generation

Run:
```powershell
dotnet build
dotnet test
```

Verify:
- ✓ Build succeeds
- ✓ No warnings
- ✓ All tests pass
- ✓ No compilation errors

### 5. Create Feature Branch

```powershell
git checkout -b feature/module-{entity-name}
git add .
git commit -m "feat({entity}): add {entity} CRUD module with endpoints, service, tests"
git push -u origin feature/module-{entity-name}
```

### 6. Create PR

```powershell
gh pr create --base develop --title "Module: Add {Entity} CRUD endpoints" \
  --body "Closes #{issue}

Generated {Entity} module:
- Controller with GET, POST, PUT, DELETE endpoints
- Service with business logic
- Request/Response DTOs with validation
- EF Core entity and migration
- xUnit tests with 85%+ coverage

All tests pass, build succeeds."
```

### 7. Update Ticket

Link PR to ticket, move to "In review"

---

## Examples

### Example 1: Simple Entity – Product

**Input:**
```
Create a BFF module for entity "Product" with fields:
- id (guid, required, unique)
- sku (string, 50, required, unique, indexed)
- name (string, 255, required)
- description (string, 1000)
- price (decimal, required)
- stock (int, required)
- isActive (bool, required)
- createdAt (datetime, required, indexed)
```

**Output Generated:**
```
src/
  Domain/Products/
    Product.cs                    ← EF Core entity
    ProductValidator.cs           ← Fluent validation
  Services/
    IProductService.cs            ← Service interface
    ProductService.cs             ← Service implementation
  Controllers/
    ProductsController.cs         ← REST endpoints (GET, POST, PUT, DELETE)
  Requests/
    CreateProductRequest.cs       ← POST request DTO
    UpdateProductRequest.cs       ← PUT request DTO
  Responses/
    ProductResponse.cs            ← Response DTO
  Data/Migrations/
    20261224000000_AddProductTable.cs
    
tests/
  Services/
    ProductServiceTests.cs        ← Service tests (xUnit + Moq)
  Controllers/
    ProductsControllerTests.cs    ← Controller tests
```

**Generated Endpoints:**
- `GET /api/products` – List all products (with pagination)
- `GET /api/products/{id}` – Get single product
- `POST /api/products` – Create product
- `PUT /api/products/{id}` – Update product
- `DELETE /api/products/{id}` – Delete product

### Example 2: Entity with Relationships – Order

**Input:**
```
Create a BFF module for entity "Order" with fields:
- id (guid, required, unique)
- orderNumber (string, 50, required, unique, indexed)
- customerId (guid, required, indexed)
- totalAmount (decimal, required)
- status (enum: Pending, Processing, Completed, Cancelled)
- createdAt (datetime, required, indexed)

Relationships:
- customer: one-to-many to Customer (cascade delete: false)
- items: one-to-many to OrderItem (cascade delete: true)
```

**Output Generated:**
```
src/
  Domain/Orders/
    Order.cs                      ← Entity with relationships
    OrderItem.cs                  ← Child entity
    OrderStatus.cs                ← Enum
  Services/
    IOrderService.cs
    OrderService.cs               ← Includes relationship loading
  Controllers/
    OrdersController.cs
  Requests/
    CreateOrderRequest.cs
    UpdateOrderRequest.cs
  Responses/
    OrderResponse.cs              ← Includes related items
    OrderItemResponse.cs
  Data/Migrations/
    20261224000001_AddOrderTable.cs
    20261224000002_AddOrderItemTable.cs
    20261224000003_AddOrderRelationships.cs
```

**Generated Features:**
- Lazy loading of related entities
- Cascade delete for OrderItems
- Validation of relationships
- Tests for relationship behavior

---

## Verification Checklist

Before moving story to "In review":

- [ ] Controller created with all CRUD endpoints
- [ ] Service interface & implementation done
- [ ] DTOs created using `record` + `required`
- [ ] Entity configured with EF Core
- [ ] Migration created and applies cleanly
- [ ] All fields follow camelCase naming
- [ ] XML documentation added
- [ ] Error handling implemented (try-catch, logging)
- [ ] Unit tests cover happy path + error cases
- [ ] Build succeeds: `dotnet build`
- [ ] All tests pass: `dotnet test`
- [ ] No warnings in build output
- [ ] Code follows `pervaxis-forge-api/CLAUDE.md` conventions
- [ ] Feature branch created: `feature/module-{entity}`
- [ ] Commits follow format: `feat({entity}): summary`
- [ ] PR created with `Closes #{issue}`
- [ ] All CI checks pass

---

## Conventions & Standards

**C# Standards:**
- Nullable enabled, TreatWarningsAsErrors=true
- Use `async`/`await` throughout
- Use `record` for DTOs
- Use `required` modifier on mandatory properties
- Include XML documentation (`///`)
- Dependency injection via constructor
- Error handling with try-catch and logging

**Naming:**
- Controllers: `{Entity}sController` (e.g., `ProductsController`)
- Services: `I{Entity}Service`, `{Entity}Service`
- DTOs: `Create{Entity}Request`, `Update{Entity}Request`, `{Entity}Response`
- Entities: `{Entity}` (singular, PascalCase)
- Database tables: lowercase, plural (e.g., `products`)

**API Design:**
- RESTful: GET, POST, PUT, DELETE
- Pagination: skip, take, orderBy
- Filtering: status, type, etc.
- Sorting: orderBy field
- Error responses: Problem Details format (RFC 7807)

**Testing:**
- xUnit + Moq
- Arrange-Act-Assert pattern
- Test names: `Given_When_Should`
- 80%+ code coverage
- Test both success and failure paths

---

## References

- **C# Standards:** `pervaxis-forge-api/CLAUDE.md`
- **REST API Patterns:** docs/REST_API_PATTERNS.md
- **Testing Patterns:** `.claude/guides/xunit-testing.md`
- **Property Reference:** `.kiro/skills/module-properties.md`

