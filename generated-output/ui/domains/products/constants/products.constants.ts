/*
 * This file is part of the Perpaxis Forge project.
 * Copyright (c) Clarivex 2024. All rights reserved.
 * Licensed under the Perpaxis Community License 1.0.
 */

export const PRODUCTS_CONSTANTS = {
	API_PATH: '/api/v1/products',
	PAGE_SIZE: 20,
	MAX_PAGE_SIZE: 100,
	DEBOUNCE_TIME: 300,

	VALIDATION: {
		NAME_MAX_LENGTH: 150,
		SKU_MAX_LENGTH: 50,
		SKU_PATTERN: /^[A-Z0-9-]+$/,
		DESCRIPTION_MAX_LENGTH: 1000,
		CATEGORY_MAX_LENGTH: 100,
		SUPPLIER_MAX_LENGTH: 100,
		PRICE_MIN: 0.01,
		PRICE_MAX: 999999.99,
		STOCK_MIN: 0
	},

	STATUS: {
		ACTIVE: 'active',
		INACTIVE: 'inactive',
		DISCONTINUED: 'discontinued'
	},

	STATUS_LABELS: {
		active: 'Active',
		inactive: 'Inactive',
		discontinued: 'Discontinued'
	},

	STATUS_COLORS: {
		active: 'success',
		inactive: 'warning',
		discontinued: 'danger'
	},

	CATEGORIES: [
		'Electronics',
		'Clothing',
		'Home & Garden',
		'Sports & Outdoors',
		'Toys & Games',
		'Books & Media',
		'Beauty & Personal Care',
		'Health & Wellness',
		'Automotive',
		'Other'
	],

	ERROR_MESSAGES: {
		REQUIRED_NAME: 'Product name is required',
		REQUIRED_SKU: 'SKU is required',
		REQUIRED_PRICE: 'Price is required',
		REQUIRED_CATEGORY: 'Category is required',
		REQUIRED_STATUS: 'Status is required',
		REQUIRED_STOCK: 'Stock quantity is required',

		INVALID_NAME_LENGTH: `Name must be between 1 and ${150} characters`,
		INVALID_SKU_LENGTH: `SKU must be between 1 and ${50} characters`,
		INVALID_SKU_FORMAT: 'SKU must contain only uppercase letters, numbers, and hyphens',
		INVALID_DESCRIPTION_LENGTH: `Description must not exceed ${1000} characters`,
		INVALID_CATEGORY_LENGTH: `Category must not exceed ${100} characters`,
		INVALID_SUPPLIER_LENGTH: `Supplier must not exceed ${100} characters`,
		INVALID_PRICE: `Price must be between ${0.01} and ${999999.99}`,
		INVALID_STOCK: `Stock must be at least ${0}`,

		NOT_FOUND: 'Product not found',
		CONFLICT_SKU: 'Product with this SKU already exists',
		UNAUTHORIZED: 'You are not authorized to perform this action',
		FORBIDDEN: 'Access denied',
		VALIDATION_ERROR: 'Validation failed',
		SERVER_ERROR: 'An unexpected error occurred'
	}
};
