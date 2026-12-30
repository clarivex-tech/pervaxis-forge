# Products Domain

Complete product catalog management for Fiat Punto.

## Features

- **List**: Display all products with pagination and filtering
- **Create**: Add new products with validation
- **Edit**: Update product details
- **Delete**: Remove products from catalog
- **Status Management**: Active, inactive, or discontinued status

## Entity Structure

```
Product {
  id: UUID (readonly)
  name: string (required, max 150)
  sku: string (required, unique, max 50)
  description: string (optional, max 1000)
  price: decimal (required, min 0.01, max 999999.99)
  category: string (required, max 100)
  stock: integer (required, min 0)
  status: 'active' | 'inactive' | 'discontinued' (required)
  supplier: string (optional, max 100)
  createdAt: DateTime (readonly)
  updatedAt: DateTime (readonly)
}
```

## API Endpoints

- `GET /api/v1/products` - List products
- `GET /api/v1/products/:id` - Get product details
- `POST /api/v1/products` - Create product
- `PUT /api/v1/products/:id` - Update product
- `DELETE /api/v1/products/:id` - Delete product

## Module Structure

```
products/
├── domain.json              - Domain metadata
├── domain.config.json       - Configuration
├── routes.ts               - Routing configuration
├── README.md               - This file
├── api/
│   ├── products.api.ts     - HTTP client service
│   └── products.api.spec.ts - API tests
├── components/
│   ├── products-form/
│   │   ├── products-form.component.ts
│   │   ├── products-form.component.html
│   │   ├── products-form.component.scss
│   │   └── products-form.component.spec.ts
│   └── products-status-badge/
│       ├── products-status-badge.component.ts
│       └── products-status-badge.component.spec.ts
├── constants/
│   └── products.constants.ts
├── contracts/
│   └── products.model.ts
├── pages/
│   └── products-list/
│       ├── products-list.component.ts
│       ├── products-list.component.html
│       ├── products-list.component.scss
│       └── products-list.component.spec.ts
├── state/
│   ├── products.state.ts
│   └── products.state.spec.ts
└── shared/
    └── components/          - Placeholder for future components
```

## Development

Run `npm run domains:prepare && npm build` to build the domain module.

Run `npm test` to execute unit tests.
