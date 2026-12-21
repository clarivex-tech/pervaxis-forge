/**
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

import { PressInfraStatus } from '@core/models/press-infra.model';
import { TestBed } from '@angular/core/testing';
import { FormBuilder } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { GENERATION_API_SERVICE } from '@core/api/generation-api.service';
import { GitHubApiService } from '@core/api/github-api.service';
import { MODULES_API_SERVICE } from '@core/api/modules-api.service';
import { VERTICAL_API_SERVICE } from '@core/api/vertical-api.service';
import { GenerationRequest } from '@core/models/generation.model';
import { of } from 'rxjs';
import {
	deploymentRequest,
	GenerationWizardV2Component,
	missingPressInfraIdentityParameter,
	selectedDeploymentEnvironment,
} from './generation-wizard-v2.component';

describe('selected deployment environment', () => {
	const status: PressInfraStatus = {
		domain: 'example', environment: 'dev', accountId: null, region: null,
		status: 'Onboarded', message: null, parameters: [], usageTableName: null, deployCommand: null,
	};

	it('uses the checked environment only for the selected vertical and GitHub push', () => {
		expect(selectedDeploymentEnvironment(true, 'example', 'dev', status)).toBe(true);
		expect(selectedDeploymentEnvironment(false, 'example', 'dev', status)).toBe(false);
		expect(selectedDeploymentEnvironment(true, 'other', 'dev', status)).toBe(false);
		expect(selectedDeploymentEnvironment(true, 'example', 'stage', status)).toBe(false);
		expect(selectedDeploymentEnvironment(true, 'example', 'dev', null)).toBe(false);
		expect(selectedDeploymentEnvironment(true, 'example', 'dev', { ...status, status: 'NotOnboarded' })).toBe(true);
	});

	it('confirms deploy-from-main only when opted in and together with the deployment environment', () => {
		expect(deploymentRequest(true, 'example', 'dev', status, false)).toEqual({ deploymentEnvironment: 'dev' });
		expect(deploymentRequest(true, 'example', 'dev', status, true)).toEqual({ deploymentEnvironment: 'dev', deployFromMain: true });
		expect(deploymentRequest(false, 'example', 'dev', status, true)).toEqual({});
		expect(deploymentRequest(true, 'other', 'dev', status, true)).toEqual({});
	});

	describe('Press Infra identity parameters', () => {
		it('reports the missing path and accepts the complete set', () => {
			const prefix = '/pervaxis/example/dev/';
			const status: PressInfraStatus = {
				domain: 'example', environment: 'dev', accountId: null, region: null,
				status: 'Onboarded', message: null, usageTableName: 'usage', deployCommand: null,
				parameters: ['cognito/user-pool-id', 'cognito/ui-client-id', 'cognito/domain', 'cognito/admin-group']
					.map(segment => ({ name: prefix + segment, value: 'example' })),
			};
			expect(missingPressInfraIdentityParameter(status)).toBe(prefix + 'tenancy/platform-tenant-id');
			status.parameters.push({ name: prefix + 'tenancy/platform-tenant-id', value: 'example' });
			expect(missingPressInfraIdentityParameter(status)).toBeNull();
		});

		it('keeps manual fields by default and restores them after opting out', () => {
			let submitted: GenerationRequest | undefined;
			TestBed.configureTestingModule({
				providers: [
					FormBuilder,
					{ provide: ActivatedRoute, useValue: { snapshot: { paramMap: { get: () => null } } } },
					{ provide: GENERATION_API_SERVICE, useValue: {
						validateManifest: (request: GenerationRequest) => {
							submitted = request;
							return of({ isValid: true, errors: [] });
						},
					} },
					{ provide: VERTICAL_API_SERVICE, useValue: { listVerticals: () => of([]) } },
					{ provide: MODULES_API_SERVICE, useValue: { listModules: () => of([]), listCanvasModules: () => of([]) } },
					{ provide: GitHubApiService, useValue: { getSettings: () => of({}), checkAvailability: () => of(null) } },
				],
			});
			const component = TestBed.runInInjectionContext(() => new GenerationWizardV2Component());
			component.form.controls.type.setValue('RestApi');
			component.form.controls.cognitoUserPoolId.setValue('us-east-1_Example');
			expect(component.form.controls.cognitoUserPoolId.enabled).toBe(true);

			component.setUsePressInfraIdentity(true);
			expect(component.form.controls.cognitoUserPoolId.disabled).toBe(true);
			expect(component.form.controls.initialTenantId.disabled).toBe(true);
			component.form.patchValue({
				verticalSlug: 'example', name: 'billing-service', displayName: 'Billing',
				description: 'Billing service example', pushToGitHub: false,
			});
			const prefix = '/pervaxis/example/dev/';
			const status: PressInfraStatus = {
				domain: 'example', environment: 'dev', accountId: null, region: null,
				status: 'Onboarded', message: null, usageTableName: 'usage', deployCommand: null,
				parameters: ['cognito/user-pool-id', 'cognito/ui-client-id', 'cognito/domain', 'cognito/admin-group']
					.map(segment => ({ name: prefix + segment, value: 'example' })),
			};
			component.onPressInfraStatus(status);
			component.validateManifest();
			expect(component.validationError()).toContain(prefix + 'tenancy/platform-tenant-id');
			expect(submitted).toBeUndefined();
			status.parameters.push({ name: prefix + 'tenancy/platform-tenant-id', value: 'example' });
			component.validateManifest();
			expect(submitted?.usePressInfraIdentity).toBe(true);
			expect(submitted?.pressInfraEnvironment).toBe('dev');
			expect(submitted?.initialTenantId).toBeUndefined();
			expect(submitted?.cognito).toBeUndefined();

			component.setUsePressInfraIdentity(false);
			expect(component.form.controls.cognitoUserPoolId.enabled).toBe(true);
			expect(component.form.controls.cognitoUserPoolId.value).toBe('us-east-1_Example');
			expect(component.form.controls.initialTenantId.enabled).toBe(true);

			component.form.controls.type.setValue('Monolithic');
			component.setUsePressInfraIdentity(true);
			expect(component.form.controls.angularUserPoolId.disabled).toBe(true);
			expect(component.form.controls.angularDomain.disabled).toBe(true);
			component.setUsePressInfraIdentity(false);
			expect(component.form.controls.angularUserPoolId.enabled).toBe(true);
			expect(component.form.controls.angularDomain.enabled).toBe(true);
		});
	});
});
