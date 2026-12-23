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

import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';

import { FrappeApiService, MockFrappeApiService } from './frappe-api.service';
import { CreateFrappeSiteRequest } from '@core/models/frappe.model';
import { environment } from '@environments/environment';

describe('FrappeApiService', () => {
	let service: FrappeApiService;
	let httpMock: HttpTestingController;

	beforeEach(() => {
		TestBed.configureTestingModule({
			imports: [HttpClientTestingModule],
			providers: [FrappeApiService],
		});
		service = TestBed.inject(FrappeApiService);
		httpMock = TestBed.inject(HttpTestingController);
	});

	afterEach(() => {
		httpMock.verify();
	});

	describe('createFrappeSite', () => {
		it('should POST to /api/v1/verticals/{verticalId}/frappe-site', (done) => {
			const verticalId = 'test-vertical';
			const request: CreateFrappeSiteRequest = {
				siteName: 'test-site',
				planId: 'basic',
			};

			service.createFrappeSite(verticalId, request).subscribe((response) => {
				expect(response.siteName).toBe('test-site');
				expect(response.planId).toBe('basic');
				done();
			});

			const req = httpMock.expectOne(
				`${environment.apiBaseUrl}/api/v1/verticals/${verticalId}/frappe-site`,
			);
			expect(req.request.method).toBe('POST');
			expect(req.request.body).toEqual(request);
			req.flush({
				id: 'site-123',
				siteName: 'test-site',
				siteUrl: 'https://test-site.frappe.cloud',
				planId: 'basic',
				planName: 'Basic',
				monthlyPrice: 10,
				status: 'active',
				createdAt: new Date().toISOString(),
				createdBy: 'admin@clarivex.com',
			});
		});

		it('should handle 409 conflict error for duplicate site names', (done) => {
			const verticalId = 'test-vertical';
			const request: CreateFrappeSiteRequest = {
				siteName: 'existing-site',
				planId: 'basic',
			};

			service.createFrappeSite(verticalId, request).subscribe({
				error: (err) => {
					expect(err.status).toBe(409);
					expect(err.message).toContain('already exists');
					done();
				},
			});

			const req = httpMock.expectOne(
				`${environment.apiBaseUrl}/api/v1/verticals/${verticalId}/frappe-site`,
			);
			req.flush(
				{ message: 'Site name already exists' },
				{ status: 409, statusText: 'Conflict' },
			);
		});
	});

	describe('getFrappeSiteStatus', () => {
		it('should GET from /api/v1/verticals/{verticalId}/frappe-site/status', (done) => {
			const verticalId = 'test-vertical';

			service.getFrappeSiteStatus(verticalId).subscribe((status) => {
				expect(status.isConnected).toBe(true);
				expect(status.site?.siteName).toBe('test-site');
				done();
			});

			const req = httpMock.expectOne(
				`${environment.apiBaseUrl}/api/v1/verticals/${verticalId}/frappe-site/status`,
			);
			expect(req.request.method).toBe('GET');
			req.flush({
				isConnected: true,
				site: {
					id: 'site-123',
					siteName: 'test-site',
					siteUrl: 'https://test-site.frappe.cloud',
					planId: 'basic',
					planName: 'Basic',
					monthlyPrice: 10,
					status: 'active',
					createdAt: new Date().toISOString(),
					createdBy: 'admin@clarivex.com',
				},
			});
		});

		it('should return disconnected status when no site exists', (done) => {
			const verticalId = 'test-vertical';

			service.getFrappeSiteStatus(verticalId).subscribe((status) => {
				expect(status.isConnected).toBe(false);
				expect(status.site).toBeUndefined();
				done();
			});

			const req = httpMock.expectOne(
				`${environment.apiBaseUrl}/api/v1/verticals/${verticalId}/frappe-site/status`,
			);
			req.flush({
				isConnected: false,
			});
		});
	});

	describe('listAvailablePlans', () => {
		it('should GET list of available plans', (done) => {
			service.listAvailablePlans().subscribe((plans) => {
				expect(plans.length).toBe(3);
				expect(plans[0].name).toBe('Basic');
				expect(plans[0].monthlyPrice).toBe(10);
				done();
			});

			const req = httpMock.expectOne(`${environment.apiBaseUrl}/api/v1/frappe/plans`);
			expect(req.request.method).toBe('GET');
			req.flush([
				{
					id: 'basic',
					name: 'Basic',
					description: 'Perfect for getting started',
					monthlyPrice: 10,
					storageGb: 10,
					usersLimit: 5,
				},
				{
					id: 'professional',
					name: 'Professional',
					description: 'For growing teams',
					monthlyPrice: 50,
					storageGb: 100,
					usersLimit: 50,
				},
				{
					id: 'enterprise',
					name: 'Enterprise',
					description: 'For large scale operations',
					monthlyPrice: 200,
					storageGb: 1000,
					usersLimit: 500,
				},
			]);
		});
	});
});

describe('MockFrappeApiService', () => {
	let service: MockFrappeApiService;

	beforeEach(() => {
		TestBed.configureTestingModule({
			providers: [MockFrappeApiService],
		});
		service = TestBed.inject(MockFrappeApiService);
	});

	describe('createFrappeSite', () => {
		it('should create a mock site and return success', (done) => {
			const request: CreateFrappeSiteRequest = {
				siteName: 'test-site',
				planId: 'basic',
			};

			service.createFrappeSite('vertical-1', request).subscribe((site) => {
				expect(site.siteName).toBe('test-site');
				expect(site.siteUrl).toContain('frappe.cloud');
				expect(site.monthlyPrice).toBe(10);
				done();
			});
		});

		it('should return error for invalid plan ID', (done) => {
			const request: CreateFrappeSiteRequest = {
				siteName: 'test-site',
				planId: 'invalid-plan',
			};

			service.createFrappeSite('vertical-1', request).subscribe({
				error: (err) => {
					expect(err.status).toBe(400);
					expect(err.message).toContain('Invalid plan ID');
					done();
				},
			});
		});
	});

	describe('getFrappeSiteStatus', () => {
		it('should return connected status after site creation', (done) => {
			const request: CreateFrappeSiteRequest = {
				siteName: 'test-site',
				planId: 'basic',
			};

			service.createFrappeSite('vertical-1', request).subscribe(() => {
				service.getFrappeSiteStatus('vertical-1').subscribe((status) => {
					expect(status.isConnected).toBe(true);
					expect(status.site?.siteName).toBe('test-site');
					done();
				});
			});
		});

		it('should return disconnected status before site creation', (done) => {
			service.getFrappeSiteStatus('vertical-new').subscribe((status) => {
				expect(status.isConnected).toBe(false);
				expect(status.site).toBeUndefined();
				done();
			});
		});
	});

	describe('listAvailablePlans', () => {
		it('should return all available plans', (done) => {
			service.listAvailablePlans().subscribe((plans) => {
				expect(plans.length).toBe(3);
				expect(plans.map((p) => p.id)).toEqual(['basic', 'professional', 'enterprise']);
				done();
			});
		});
	});
});
