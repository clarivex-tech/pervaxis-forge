/*
 * This file is part of the Perpaxis Forge project.
 * Copyright (c) Clarivex 2024. All rights reserved.
 * Licensed under the Perpaxis Community License 1.0.
 */

import { Injectable } from '@angular/core';
import { signal, computed } from '@angular/core';
import { Product, ProductPage, ProductFilters, ProductError } from '../contracts/products.model';

export interface ProductsState {
	products: Product[];
	selectedProduct: Product | null;
	loading: boolean;
	error: ProductError | null;
	total: number;
	page: number;
	pageSize: number;
	filters: ProductFilters;
}

@Injectable({ providedIn: 'root' })
export class ProductsStateService {
	private initialState: ProductsState = {
		products: [],
		selectedProduct: null,
		loading: false,
		error: null,
		total: 0,
		page: 1,
		pageSize: 20,
		filters: {}
	};

	// Signals
	private state = signal<ProductsState>(this.initialState);

	// Computed selectors
	public products = computed(() => this.state().products);
	public selectedProduct = computed(() => this.state().selectedProduct);
	public loading = computed(() => this.state().loading);
	public error = computed(() => this.state().error);
	public total = computed(() => this.state().total);
	public page = computed(() => this.state().page);
	public pageSize = computed(() => this.state().pageSize);
	public filters = computed(() => this.state().filters);

	public hasError = computed(() => this.error() !== null);
	public isEmpty = computed(() => this.products().length === 0 && !this.loading());
	public totalPages = computed(() => Math.ceil(this.total() / this.pageSize()));
	public hasMore = computed(() => this.page() < this.totalPages());

	constructor() {}

	// Actions
	public setLoading(loading: boolean): void {
		this.state.update(s => ({ ...s, loading }));
	}

	public setError(error: ProductError | null): void {
		this.state.update(s => ({ ...s, error }));
	}

	public setProducts(products: Product[], total: number, page: number, pageSize: number): void {
		this.state.update(s => ({
			...s,
			products,
			total,
			page,
			pageSize,
			error: null
		}));
	}

	public addProduct(product: Product): void {
		this.state.update(s => ({
			...s,
			products: [product, ...s.products],
			total: s.total + 1
		}));
	}

	public updateProduct(product: Product): void {
		this.state.update(s => ({
			...s,
			products: s.products.map(p => (p.id === product.id ? product : p)),
			selectedProduct: s.selectedProduct?.id === product.id ? product : s.selectedProduct
		}));
	}

	public deleteProduct(id: string): void {
		this.state.update(s => ({
			...s,
			products: s.products.filter(p => p.id !== id),
			total: s.total - 1,
			selectedProduct: s.selectedProduct?.id === id ? null : s.selectedProduct
		}));
	}

	public setSelectedProduct(product: Product | null): void {
		this.state.update(s => ({ ...s, selectedProduct: product }));
	}

	public setPage(page: number): void {
		this.state.update(s => ({ ...s, page }));
	}

	public setPageSize(pageSize: number): void {
		this.state.update(s => ({ ...s, page: 1, pageSize }));
	}

	public setFilters(filters: ProductFilters): void {
		this.state.update(s => ({ ...s, filters, page: 1 }));
	}

	public clearFilters(): void {
		this.state.update(s => ({ ...s, filters: {}, page: 1 }));
	}

	public reset(): void {
		this.state.set(this.initialState);
	}

	public handleError(error: ProductError): void {
		this.setError(error);
		this.setLoading(false);
	}
}
