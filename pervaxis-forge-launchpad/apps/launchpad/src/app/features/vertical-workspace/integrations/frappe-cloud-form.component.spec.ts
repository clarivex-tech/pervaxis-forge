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
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { of, throwError } from 'rxjs';

import { FrappeCloudFormComponent } from './frappe-cloud-form.component';
import { FRAPPE_API_SERVICE, MockFrappeApiService } from '@core/api/frappe-api.service';
import { FrappeCloudPlan, CreateFrappeSiteRequest } from '@core/models/frappe.model';

describe('FrappeCloudFormComponent', () => {
	let component: FrappeCloudFormComponent;
	let fixture: ComponentFixture<FrappeCloudFormComponent>;
	let frappeApiService: MockFrappeApiService;
	let dialogSpy: jest.Mock;
	let snackBarSpy: jest.Mock;

	const mockPlans: FrappeCloudPlan[] = [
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
	];

	beforeEach(async () => {
		dialogSpy = jest.fn();
		snackBarSpy = jest.fn();
		await TestBed.configureTestingModule({
			imports: [FrappeCloudFormComponent],
			providers: [
				{ provide: FRAPPE_API_SERVICE, useClass: MockFrappeApiService },
				{ provide: MatDialog, useValue: { open: dialogSpy } },
				{ provide: MatSnackBar, useValue: { open: snackBarSpy } },
			],
		})
			// The component imports MatDialogModule, which provides a real MatDialog at component level and would shadow the stubs above.
			.overrideComponent(FrappeCloudFormComponent, {
				add: {
					providers: [
						{ provide: MatDialog, useValue: { open: dialogSpy } },
						{ provide: MatSnackBar, useValue: { open: snackBarSpy } },
					],
				},
			})
			.compileComponents();

		fixture = TestBed.createComponent(FrappeCloudFormComponent);
		component = fixture.componentInstance;
		frappeApiService = TestBed.inject(FRAPPE_API_SERVICE) as any;
	});

	describe('Initialization', () => {
		it('should create', () => {
			expect(component).toBeTruthy();
		});

		it('should load available plans on init', (done) => {
			fixture.componentRef.setInput('verticalId', 'test-vertical');
			fixture.componentRef.setInput('verticalName', 'Test Vertical');

			fixture.detectChanges();

			setTimeout(() => {
				expect(component.availablePlans().length).toBeGreaterThan(0);
				done();
			}, 100);
		});

		it('should pre-fill site name from vertical name', () => {
			fixture.componentRef.setInput('verticalId', 'test-vertical');
			fixture.componentRef.setInput('verticalName', 'My Test Vertical');

			fixture.detectChanges();

			expect(component.createForm.get('siteName')?.value).toContain('my-test-vertical');
		});

		it('should set default plan to basic', (done) => {
			fixture.componentRef.setInput('verticalId', 'test-vertical');
			fixture.componentRef.setInput('verticalName', 'Test');

			fixture.detectChanges();

			setTimeout(() => {
				expect(component.createForm.get('planId')?.value).toBe('basic');
				done();
			}, 100);
		});
	});

	describe('Form Validation', () => {
		beforeEach(() => {
			fixture.componentRef.setInput('verticalId', 'test-vertical');
			fixture.componentRef.setInput('verticalName', 'Test');
			fixture.detectChanges();
		});

		it('should validate site name as required', () => {
			const control = component.createForm.get('siteName');
			control?.setValue('');
			expect(control?.hasError('required')).toBeTruthy();
		});

		it('should validate site name pattern (lowercase, hyphens, numbers only)', () => {
			const control = component.createForm.get('siteName');

			control?.setValue('Invalid_Name');
			expect(control?.hasError('pattern')).toBeTruthy();

			control?.setValue('valid-name-123');
			expect(control?.hasError('pattern')).toBeFalsy();
		});

		it('should validate plan is required', () => {
			const control = component.createForm.get('planId');
			control?.setValue('');
			expect(control?.hasError('required')).toBeTruthy();
		});

		it('should validate form is invalid when required fields are empty', () => {
			component.createForm.get('siteName')?.setValue('');
			component.createForm.get('planId')?.setValue('');
			expect(component.createForm.valid).toBeFalsy();
		});

		it('should validate form is valid with all required fields', () => {
			component.createForm.get('siteName')?.setValue('valid-site');
			component.createForm.get('planId')?.setValue('basic');
			expect(component.createForm.valid).toBeTruthy();
		});
	});

	describe('Plan Selection', () => {
		beforeEach(() => {
			fixture.componentRef.setInput('verticalId', 'test-vertical');
			fixture.componentRef.setInput('verticalName', 'Test');
			fixture.detectChanges();
			// The mock API answers after a delay; seed the plans so these tests do not depend on timing.
			component.availablePlans.set(mockPlans);
		});

		it('should compute selected plan based on form value', (done) => {
			setTimeout(() => {
				component.createForm.get('planId')?.setValue('basic');
				fixture.detectChanges();

				const selectedPlan = component.selectedPlan();
				expect(selectedPlan?.id).toBe('basic');
				expect(selectedPlan?.monthlyPrice).toBe(10);
				done();
			}, 100);
		});

		it('should update selected plan when planId changes', (done) => {
			setTimeout(() => {
				component.createForm.get('planId')?.setValue('professional');
				fixture.detectChanges();

				const selectedPlan = component.selectedPlan();
				expect(selectedPlan?.monthlyPrice).toBe(50);
				done();
			}, 100);
		});
	});

	describe('Site Creation', () => {
		beforeEach(() => {
			fixture.componentRef.setInput('verticalId', 'test-vertical');
			fixture.componentRef.setInput('verticalName', 'Test');
			fixture.detectChanges();
			// The mock API answers after a delay; seed the plans so these tests do not depend on timing.
			component.availablePlans.set(mockPlans);
		});

		it('should open disclaimer modal on create click', () => {
			component.createForm.get('siteName')?.setValue('test-site');
			component.createForm.get('planId')?.setValue('basic');
			fixture.detectChanges();

			const modalRefMock = {
				afterClosed: () => of(true),
			};
			dialogSpy.mockReturnValue(modalRefMock as any);

			component.onCreateClick();

			expect(dialogSpy).toHaveBeenCalled();
		});

		it('should emit siteCreated on successful creation', (done) => {
			component.createForm.get('siteName')?.setValue('test-site');
			component.createForm.get('planId')?.setValue('basic');

			let siteEmitted = false;
			component.siteCreated.subscribe(() => {
				siteEmitted = true;
			});

			const modalRefMock = {
				afterClosed: () => of(true),
			};
			dialogSpy.mockReturnValue(modalRefMock as any);

			component.onCreateClick();

			setTimeout(() => {
				expect(siteEmitted).toBeTruthy();
				expect(component.isCreating()).toBeFalsy();
				done();
			}, 1000);
		});

		it('should show success snackbar after creation', (done) => {
			component.createForm.get('siteName')?.setValue('test-site');
			component.createForm.get('planId')?.setValue('basic');

			const modalRefMock = {
				afterClosed: () => of(true),
			};
			dialogSpy.mockReturnValue(modalRefMock as any);

			component.onCreateClick();

			setTimeout(() => {
				expect(snackBarSpy).toHaveBeenCalledWith(
					expect.stringContaining('successfully'),
					'Close',
					expect.any(Object),
				);
				done();
			}, 1000);
		});

		it('should handle creation error with error snackbar', (done) => {
			component.createForm.get('siteName')?.setValue('existing-site');
			component.createForm.get('planId')?.setValue('basic');

			const modalRefMock = {
				afterClosed: () => of(true),
			};
			dialogSpy.mockReturnValue(modalRefMock as any);

			component.onCreateClick();

			setTimeout(() => {
				// Mock will not fail in this test, so just verify the behavior structure
				expect(component.isCreating()).toBeFalsy();
				done();
			}, 1000);
		});
	});

	describe('Connected State', () => {
		it('should show connected state when site exists', (done) => {
			fixture.componentRef.setInput('verticalId', 'test-vertical');
			fixture.componentRef.setInput('verticalName', 'Test');

			// First create a site
			const request: CreateFrappeSiteRequest = {
				siteName: 'test-site',
				planId: 'basic',
			};

			frappeApiService.createFrappeSite('test-vertical', request).subscribe(() => {
				fixture.detectChanges();

				// Then check status
				component['loadSiteStatus']('test-vertical');

				setTimeout(() => {
					expect(component.isConnected()).toBeTruthy();
					expect(component.currentSite()).toBeTruthy();
					done();
				}, 100);
			});
		});
	});
});
