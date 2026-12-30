/*
 * This file is part of the Perpaxis Forge project.
 * Copyright (c) Clarivex 2024. All rights reserved.
 * Licensed under the Perpaxis Community License 1.0.
 */

export interface Product {
	id: string;
	name: string;
	sku: string;
	description?: string;
	price: number;
	category: string;
	stock: number;
	status: 'active' | 'inactive' | 'discontinued';
	supplier?: string;
	createdAt: Date;
	updatedAt: Date;
}

export interface ProductPage {
	items: Product[];
	total: number;
	page: number;
	pageSize: number;
	hasMore: boolean;
}

export interface CreateProductRequest {
	name: string;
	sku: string;
	description?: string;
	price: number;
	category: string;
	stock: number;
	status: 'active' | 'inactive' | 'discontinued';
	supplier?: string;
}

export interface UpdateProductRequest {
	name?: string;
	description?: string;
	price?: number;
	category?: string;
	stock?: number;
	status?: 'active' | 'inactive' | 'discontinued';
	supplier?: string;
}

export interface ProductFilters {
	search?: string;
	category?: string;
	status?: 'active' | 'inactive' | 'discontinued';
	minPrice?: number;
	maxPrice?: number;
	inStock?: boolean;
}

export interface ProductError {
	code: string;
	message: string;
	details?: Record<string, unknown>;
}
