/*
 * This file is part of the Perpaxis Forge project.
 * Copyright (c) Clarivex 2024. All rights reserved.
 * Licensed under the Perpaxis Community License 1.0.
 */

import { TestBed } from '@angular/core/testing';
import { ProductsStateService } from './products.state';
import { Product } from '../contracts/products.model';

describe('ProductsStateService', () => {
	let service: ProductsStateService;

	beforeEach(() => {
		TestBed.configureTestingModule({});
		service = TestBed.inject(ProductsStateService);
	});

	it('should be created', () => {
		expect(service).toBeTruthy();
	});

	it('should initialize with empty state', () => {
		expect(service.products().length).toBe(0);
		expect(service.loading()).toBe(false);
		expect(service.error()).toBeNull();
	});

	it('should set loading state', () => {
		service.setLoading(true);
		expect(service.loading()).toBe(true);

		service.setLoading(false);
		expect(service.loading()).toBe(false);
	});

	it('should set products', () => {
		const mockProducts: Product[] = [
			{
				id: '1',
				name: 'Test Product',
				sku: 'TEST-001',
				price: 99.99,
				category: 'Test',
				stock: 10,
				status: 'active',
				createdAt: new Date(),
				updatedAt: new Date()
			}
		];

		service.setProducts(mockProducts, 1, 1, 20);

		expect(service.products().length).toBe(1);
		expect(service.total()).toBe(1);
		expect(service.page()).toBe(1);
		expect(service.error()).toBeNull();
	});

	it('should add product', () => {
		const product: Product = {
			id: '1',
			name: 'New Product',
			sku: 'NEW-001',
			price: 49.99,
			category: 'Electronics',
			stock: 5,
			status: 'active',
			createdAt: new Date(),
			updatedAt: new Date()
		};

		service.addProduct(product);

		expect(service.products().length).toBe(1);
		expect(service.products()[0]).toEqual(product);
		expect(service.total()).toBe(1);
	});

	it('should delete product', () => {
		const product: Product = {
			id: '1',
			name: 'Product to Delete',
			sku: 'DELETE-001',
			price: 29.99,
			category: 'Test',
			stock: 2,
			status: 'active',
			createdAt: new Date(),
			updatedAt: new Date()
		};

		service.addProduct(product);
		expect(service.products().length).toBe(1);

		service.deleteProduct('1');
		expect(service.products().length).toBe(0);
		expect(service.total()).toBe(0);
	});

	it('should reset state', () => {
		service.setLoading(true);
		service.setPage(5);

		service.reset();

		expect(service.loading()).toBe(false);
		expect(service.page()).toBe(1);
		expect(service.products().length).toBe(0);
	});
});
