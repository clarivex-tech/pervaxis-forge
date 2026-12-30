/*
 * This file is part of the Perpaxis Forge project.
 * Copyright (c) Clarivex 2024. All rights reserved.
 * Licensed under the Perpaxis Community License 1.0.
 */

import { Routes } from '@angular/router';
import { ProductsListComponent } from './pages/products-list/products-list.component';

export const DOMAIN_ROUTES: Routes = [
	{
		path: '',
		component: ProductsListComponent,
		data: { title: 'Products' }
	}
];
