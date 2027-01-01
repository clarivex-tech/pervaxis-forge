/**
 ******************************************************************************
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
 ******************************************************************************
 */

import { ComponentFixture, TestBed } from '@angular/core/testing';

import { IntegrationsComponent } from './integrations.component';
import { FRAPPE_API_SERVICE, MockFrappeApiService } from '@core/api/frappe-api.service';
import { FrappeSiteResponse } from '@core/models/frappe.model';

describe('IntegrationsComponent', () => {
	let component: IntegrationsComponent;
	let fixture: ComponentFixture<IntegrationsComponent>;

	beforeEach(async () => {
		await TestBed.configureTestingModule({
			imports: [IntegrationsComponent],
			providers: [{ provide: FRAPPE_API_SERVICE, useClass: MockFrappeApiService }],
		}).compileComponents();

		fixture = TestBed.createComponent(IntegrationsComponent);
		component = fixture.componentInstance;
	});

	describe('Initialization', () => {
		it('should create', () => {
			expect(component).toBeTruthy();
		});

		it('should accept verticalId and verticalName inputs', () => {
			fixture.componentRef.setInput('verticalId', 'test-vertical');
			fixture.componentRef.setInput('verticalName', 'Test Vertical');

			expect(component.verticalId()).toBe('test-vertical');
			expect(component.verticalName()).toBe('Test Vertical');
		});
	});

	describe('Frappe Site Creation', () => {
		it('should emit siteCreated output when site is created', (done) => {
			fixture.componentRef.setInput('verticalId', 'test-vertical');
			fixture.componentRef.setInput('verticalName', 'Test Vertical');

			const mockSite: FrappeSiteResponse = {
				id: 'site-123',
				siteName: 'test-site',
				siteUrl: 'https://test-site.frappe.cloud',
				planId: 'basic',
				planName: 'Basic',
				monthlyPrice: 10,
				status: 'active',
				createdAt: new Date().toISOString(),
				createdBy: 'admin@clarivex.com',
			};

			let emittedSite: FrappeSiteResponse | undefined;
			component.siteCreated.subscribe((site) => {
				emittedSite = site;
			});

			component.onFrappeSiteCreated(mockSite);

			expect(emittedSite).toEqual(mockSite);
			done();
		});
	});
});
