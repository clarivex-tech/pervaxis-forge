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
import { HttpErrorResponse } from '@angular/common/http';
import { CdkStepper } from '@angular/cdk/stepper';
import { TestBed } from '@angular/core/testing';
import { FormBuilder, Validators } from '@angular/forms';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { of, throwError } from 'rxjs';
import { AWS_ACCOUNT_API_SERVICE, IAwsAccountApiService } from '@core/api/aws-account-api.service';
import { AwsAccountRequest, StartAccountBootstrapRequest } from '@core/models/aws-account.model';
import { PressInfraRun } from '@core/models/press-infra.model';
import {
	ACCOUNT_SETUP_STORAGE_KEY,
	CloudProviderStepComponent,
	accountSetupErrorMessage,
	bootstrapEnvironment,
	costCenterFor,
	failureReasonMessage,
	forgeReadRoleArn,
} from './cloud-provider-step.component';

describe('account setup helpers', () => {
	it('derives the Forge read role, environment and cost center', () => {
		expect(forgeReadRoleArn('123456789012')).toBe('arn:aws:iam::123456789012:role/pervaxis-forge-read');
		expect(bootstrapEnvironment('dev')).toBe('dev');
		expect(bootstrapEnvironment('prod')).toBe('prod');
		expect(bootstrapEnvironment('sandbox1')).toBe('dev');
		expect(costCenterFor('obt')).toBe('CLV-OBT');
		expect(costCenterFor('')).toBe('CLV-FORGE');
	});

	it('explains the errors users can fix', () => {
		expect(accountSetupErrorMessage(new HttpErrorResponse({ status: 409, error: {} }))).toContain('already used');
		expect(accountSetupErrorMessage(new HttpErrorResponse({ status: 400, error: { errors: { accountName: ['Bad name.'] } } })))
			.toBe('Bad name.');
		expect(accountSetupErrorMessage(new HttpErrorResponse({ status: 503, error: { detail: 'Not configured.' } })))
			.toBe('Not configured.');
		expect(failureReasonMessage('EMAIL_ALREADY_EXISTS')).toContain('email was used');
		expect(failureReasonMessage('ACCOUNT_LIMIT_EXCEEDED')).toContain('quota');
	});
});

describe('CloudProviderStepComponent', () => {
	const created: AwsAccountRequest = {
		requestId: 'car-abcdef123456', state: 'IN_PROGRESS', accountName: 'demo1-dev',
		email: 'mailbox+demo1-dev@example.com', accountId: null, failureReason: null,
	};
	const finishedRun: PressInfraRun = {
		runId: 77, requestId: 'r', mode: 'bootstrap', environment: 'dev', state: 'completed',
		conclusion: 'success', runUrl: 'https://github.com/run/77', result: null,
	};
	let api: jest.Mocked<IAwsAccountApiService>;
	let bootstrapRequest: StartAccountBootstrapRequest | undefined;

	function create() {
		const fb = new FormBuilder();
		const cloudForm = fb.nonNullable.group({
			provider: ['AWS'],
			awsAccountId: ['', [Validators.required, Validators.pattern(/^\d{12}$/)]],
			iamRoleArn: ['', Validators.required],
			defaultRegion: ['us-east-1', Validators.required],
		});
		const identityForm = fb.nonNullable.group({
			slug: ['demo1', Validators.required],
			ownerEmail: ['owner@example.com'],
			componentPrefix: ['DMO'],
		});
		const fixture = TestBed.createComponent(CloudProviderStepComponent);
		fixture.componentRef.setInput('formGroup', cloudForm);
		fixture.componentRef.setInput('identityForm', identityForm);
		fixture.detectChanges();
		return { component: fixture.componentInstance, cloudForm };
	}

	afterEach(() => jest.useRealTimers());

	beforeEach(() => {
		jest.useFakeTimers();
		sessionStorage.removeItem(ACCOUNT_SETUP_STORAGE_KEY);
		bootstrapRequest = undefined;
		api = {
			createAccount: jest.fn(),
			getRequest: jest.fn(),
			startBootstrap: jest.fn(),
			getBootstrapRun: jest.fn(),
		} as jest.Mocked<IAwsAccountApiService>;
		api.createAccount.mockReturnValue(of(created));
		api.getRequest.mockReturnValue(of({ ...created, email: null, state: 'SUCCEEDED', accountId: '123456789012' }));
		api.startBootstrap.mockImplementation((_id: string, request: StartAccountBootstrapRequest) => {
			bootstrapRequest = request;
			return of({ runId: 77, requestId: 'r', mode: 'bootstrap', environment: 'dev', runUrl: 'https://github.com/run/77' });
		});
		api.getBootstrapRun.mockReturnValue(of(finishedRun));
		TestBed.configureTestingModule({
			imports: [CloudProviderStepComponent],
			providers: [
				provideNoopAnimations(),
				{ provide: AWS_ACCOUNT_API_SERVICE, useValue: api },
				// The Back and Next buttons need the parent stepper.
				{ provide: CdkStepper, useValue: { next: jest.fn(), previous: jest.fn() } },
			],
		});
	});

	it('creates the account, sets it up and fills the read-only account fields', () => {
		const { component, cloudForm } = create();

		component.createAccount();
		jest.advanceTimersByTime(5000);

		expect(api.createAccount).toHaveBeenCalledWith({ verticalSlug: 'demo1', accountName: 'dev' });
		expect(bootstrapRequest).toEqual({
			verticalSlug: 'demo1', environment: 'dev', owner: 'owner@example.com', costCenter: 'CLV-DMO', region: 'us-east-1',
		});
		expect(component.setup().phase).toBe('ready');
		expect(component.setup().email).toBe('mailbox+demo1-dev@example.com');
		expect(cloudForm.getRawValue().awsAccountId).toBe('123456789012');
		expect(cloudForm.getRawValue().iamRoleArn).toBe('arn:aws:iam::123456789012:role/pervaxis-forge-read');
		expect(cloudForm.valid).toBe(true);
	});

	it('fixes the provider and region, even for a draft saved with another region', () => {
		const fb = new FormBuilder();
		const cloudForm = fb.nonNullable.group({ provider: ['Azure'], awsAccountId: [''], iamRoleArn: [''], defaultRegion: ['ap-south-1'] });
		const fixture = TestBed.createComponent(CloudProviderStepComponent);
		fixture.componentRef.setInput('formGroup', cloudForm);
		fixture.componentRef.setInput('identityForm', fb.nonNullable.group({ slug: ['demo1'] }));
		fixture.detectChanges();

		expect(cloudForm.getRawValue().provider).toBe('AWS');
		expect(cloudForm.getRawValue().defaultRegion).toBe('us-east-1');
		const inputs = Array.from(fixture.nativeElement.querySelectorAll('input')) as HTMLInputElement[];
		expect(inputs.filter((input) => !input.readOnly)).toHaveLength(1);
	});

	it('shows the quota error when AWS refuses the account', () => {
		api.getRequest.mockReturnValue(of({ ...created, state: 'FAILED' as const, failureReason: 'ACCOUNT_LIMIT_EXCEEDED' }));
		const { component, cloudForm } = create();

		component.createAccount();
		jest.advanceTimersByTime(5000);

		expect(component.setup().phase).toBe('failed');
		expect(component.setup().error).toContain('quota');
		expect(api.startBootstrap).not.toHaveBeenCalled();
		expect(cloudForm.valid).toBe(false);
	});

	it('retries only the setup when the account already exists', () => {
		api.getBootstrapRun.mockReturnValueOnce(of({ ...finishedRun, conclusion: 'failure' }));
		const { component } = create();

		component.createAccount();
		jest.advanceTimersByTime(5000);
		expect(component.setup().phase).toBe('failed');

		component.retry();
		jest.advanceTimersByTime(5000);

		expect(api.createAccount).toHaveBeenCalledTimes(1);
		expect(api.startBootstrap).toHaveBeenCalledTimes(2);
		expect(component.setup().phase).toBe('ready');
	});

	it('keeps polling when GitHub does not know the new run yet', () => {
		api.getBootstrapRun
			.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 404 })))
			.mockReturnValue(of(finishedRun));
		const { component } = create();

		component.createAccount();
		jest.advanceTimersByTime(15000);

		expect(api.getBootstrapRun).toHaveBeenCalledTimes(2);
		expect(component.setup().phase).toBe('ready');
	});

	it('fails when the run stays unknown', () => {
		api.getBootstrapRun.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
		const { component } = create();

		component.createAccount();
		jest.advanceTimersByTime(120000);

		expect(component.setup().phase).toBe('failed');
	});

	it('reports a taken name', () => {
		api.createAccount.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 409, error: {} })));
		const { component } = create();

		component.createAccount();
		jest.advanceTimersByTime(5000);

		expect(component.setup().phase).toBe('failed');
		expect(component.setup().error).toContain('already used');
	});
});
