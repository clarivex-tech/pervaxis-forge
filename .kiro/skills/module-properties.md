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

# Skill: module-properties – Reference and Validate Module Structure

**How to ask:**
```
Show module properties
Show valid types for fields
Show relationship types
Validate entity "User" with fields: id, email, name
```

---

## Overview

The `module-properties` skill is a reference and validation tool for module creation. Use it to discover supported properties, validate entity structures, and ensure consistency before code generation.

**Works identically in:**
- BFF (REST API) module creation
- UI (Angular) CRUDA module creation

---

## Properties

### Entity Properties

| Property | Type | Example | Required | Notes |
|---|---|---|---|---|
| **entityName** | string | `User`, `Product`, `Order` | Yes | PascalCase, singular |
| **namespace** | string | `Domain.Users`, `Domain.Products` | No | Used for C# namespaces |
| **collectionName** | string | `users`, `products` | No | Lowercase, plural, used for database/API |
| **pluralName** | string | `Users`, `Products` | No | Used for UI labels |

### Field Properties

| Property | Type | Example | Required | Notes |
|---|---|---|---|---|
| **name** | string | `id`, `email`, `firstName` | Yes | camelCase for fields |
| **type** | enum | `string`, `int`, `decimal`, `datetime`, `bool`, `enum` | Yes | Supported types |
| **length** | number | `255`, `50`, `100` | No | For string fields (default 255) |
| **required** | boolean | `true`, `false` | No | Is this field mandatory? (default: true) |
| **indexed** | boolean | `true`, `false` | No | Create database index? (default: false for most) |
| **unique** | boolean | `true`, `false` | No | Enforce uniqueness? (default: false) |
| **validation** | string | `email`, `phone`, `url`, `positive` | No | Built-in validation type |

### Relationship Properties

| Property | Type | Example | Notes |
|---|---|---|---|
| **relationshipType** | enum | `one-to-one`, `one-to-many`, `many-to-many` | Type of relationship |
| **targetEntity** | string | `Company`, `Department` | The entity being referenced |
| **cascadeDelete** | boolean | `true`, `false` | Delete related records? (default: false) |
| **lazyLoad** | boolean | `true`, `false` | Lazy load in ORM? (default: true) |

---

## Supported Types

### Primitive Types
- `string` – Text (default length 255)
- `int` – 32-bit integer
- `long` – 64-bit integer
- `decimal` – Decimal (money, prices)
- `double` – Floating point
- `bool` – Boolean (true/false)
- `datetime` – Date and time
- `date` – Date only
- `time` – Time only
- `guid` – UUID/GUID
- `enum` – Enumeration

### Collection Types
- `List<string>` – Array of strings
- `List<int>` – Array of integers
- `ICollection<Entity>` – One-to-many relationship

---

## Validation Rules

### Entity Name
- ✗ Lowercase: `user` → Error: Use PascalCase
- ✗ Plural: `Users` → Warning: Use singular `User`
- ✗ Contains special chars: `User_Account` → Error
- ✓ PascalCase, singular: `User`, `Product`, `Order`

### Field Name
- ✗ PascalCase: `FirstName` → Error: Use camelCase
- ✗ Reserved keyword: `class`, `public` → Error
- ✗ Special chars: `first-name`, `first_name` → Error
- ✓ camelCase: `firstName`, `lastName`, `email`

### Field Type
- ✗ Unknown type: `varchar` → Error: Use `string`
- ✗ Case mismatch: `String`, `INT` → Error: Use lowercase
- ✓ Valid type: `string`, `int`, `decimal`, `bool`, `datetime`

### Relationships
- ✗ Invalid type: `one-to-many-many` → Error
- ✗ Circular dependency: User → Post → User → Error
- ✓ Valid relationship: `one-to-many`, `many-to-many`

---

## Examples

### Simple Entity: User

```
Show example entity "User"
```

**Response:**
```json
{
  "entityName": "User",
  "namespace": "Domain.Users",
  "collectionName": "users",
  "pluralName": "Users",
  "fields": [
    {
      "name": "id",
      "type": "guid",
      "required": true,
      "indexed": true,
      "unique": true
    },
    {
      "name": "email",
      "type": "string",
      "length": 255,
      "required": true,
      "indexed": true,
      "unique": true,
      "validation": "email"
    },
    {
      "name": "firstName",
      "type": "string",
      "length": 100,
      "required": true
    },
    {
      "name": "lastName",
      "type": "string",
      "length": 100,
      "required": true
    },
    {
      "name": "createdAt",
      "type": "datetime",
      "required": true,
      "indexed": true
    },
    {
      "name": "isActive",
      "type": "bool",
      "required": true,
      "default": true
    }
  ]
}
```

### Complex Entity: Order

```
Show example entity "Order"
```

**Response:**
```json
{
  "entityName": "Order",
  "namespace": "Domain.Orders",
  "collectionName": "orders",
  "pluralName": "Orders",
  "fields": [
    {
      "name": "id",
      "type": "guid",
      "required": true,
      "indexed": true,
      "unique": true
    },
    {
      "name": "orderNumber",
      "type": "string",
      "length": 50,
      "required": true,
      "indexed": true,
      "unique": true
    },
    {
      "name": "customerId",
      "type": "guid",
      "required": true,
      "indexed": true
    },
    {
      "name": "totalAmount",
      "type": "decimal",
      "required": true
    },
    {
      "name": "status",
      "type": "enum",
      "required": true,
      "enumValues": ["Pending", "Processing", "Completed", "Cancelled"]
    },
    {
      "name": "createdAt",
      "type": "datetime",
      "required": true,
      "indexed": true
    }
  ],
  "relationships": [
    {
      "name": "customer",
      "relationshipType": "one-to-many",
      "targetEntity": "Customer",
      "cascadeDelete": false,
      "lazyLoad": true
    },
    {
      "name": "items",
      "relationshipType": "one-to-many",
      "targetEntity": "OrderItem",
      "cascadeDelete": true,
      "lazyLoad": false
    }
  ]
}
```

---

## Validation Examples

### Valid Entity

**Input:**
```
Validate entity "Product" with fields:
- id (guid, required, indexed, unique)
- sku (string, 50, required, indexed, unique)
- name (string, 255, required)
- description (string, 1000)
- price (decimal, required)
- stock (int, required)
- isActive (bool, required)
```

**Response:**
```
✓ Valid entity structure

Entity: Product
Fields: 7
- id: ✓ guid (required, indexed, unique)
- sku: ✓ string(50) (required, indexed, unique)
- name: ✓ string(255) (required)
- description: ✓ string(1000) (optional)
- price: ✓ decimal (required)
- stock: ✓ int (required)
- isActive: ✓ bool (required)

Ready for code generation.
```

### Invalid Entity

**Input:**
```
Validate entity "product" with fields:
- ProductId (int, required)
- Product_Name (string, 100, required)
```

**Response:**
```
✗ Invalid entity structure

Errors:
1. Entity name: "product" must be PascalCase (Use "Product")
2. Field "ProductId": must be camelCase (Use "productId")
3. Field "Product_Name": invalid naming, use camelCase (Use "productName")

Please correct and retry.
```

---

## Conventions

**Entity Naming:**
- PascalCase: `User`, `Product`, `OrderItem`
- Singular form: `User` not `Users`
- Descriptive: `Customer` not `Cust`

**Field Naming:**
- camelCase: `firstName`, `emailAddress`, `isActive`
- Descriptive: `email` not `e`, `userEmail`
- Boolean prefix: `is`, `has`, `can` (e.g., `isActive`, `hasPermission`)

**Type Naming:**
- Lowercase: `string`, `int`, `bool`, `datetime`
- Specific: `guid` for IDs, `decimal` for money

**Relationship Naming:**
- Singular for one-to-one: `customer` (not `customers`)
- Plural for one-to-many: `items` (not `item`)
- Clear: `user` not `u`, `userProfile` not `profile`

---

## References

- **BFF Conventions:** `pervaxis-forge-api/CLAUDE.md`
- **UI Conventions:** `perpaxis-forge-launchpad/CLAUDE.md`
- **Reference Implementation:** `docs/WORKSPACE_CRUDA_REFERENCE.md`

