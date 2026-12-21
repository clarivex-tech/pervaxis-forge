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
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatStepperModule } from '@angular/material/stepper';
import { Subscription, of, throwError, timer } from 'rxjs';
import { catchError, filter, switchMap, take } from 'rxjs/operators';
import { AWS_ACCOUNT_API_SERVICE, IAwsAccountApiService } from '../../../../core/api/aws-account-api.service';
import { ACCOUNT_NAME_PATTERN, FORGE_READ_ROLE_NAME } from '../../../../core/models/aws-account.model';
import { PressInfraEnvironment, PressInfraRun } from '../../../../core/models/press-infra.model';

/** Where the account setup stands. Kept in sessionStorage so a page refresh resumes it. */
export interface AccountSetup {
	phase: 'idle' | 'creating' | 'bootstrapping' | 'ready' | 'failed';
	accountName: string;
	email: string | null;
	requestId: string | null;
	accountId: string | null;
	runId: number | null;
	runUrl: string | null;
	error: string | null;
}

export const ACCOUNT_SETUP_STORAGE_KEY = 'forge.verticalEnrollment.accountSetup';

const IDLE: AccountSetup = {
	phase: 'idle', accountName: 'dev', email: null, requestId: null, accountId: null, runId: null, runUrl: null, error: null,
};

const REQUEST_POLL_MS = 5000;
const RUN_POLL_MS = 10000;
const RUN_FIRST_POLL_MS = 3000;
const RUN_NOT_FOUND_LIMIT = 6;

/** The Forge read role in the new account; the bootstrap creates it. */
export function forgeReadRoleArn(accountId: string): string {
	return `arn:aws:iam::${accountId}:role/${FORGE_READ_ROLE_NAME}`;
}

/** Account names dev, stage and prod set up that environment; any other name is set up as dev. */
export function bootstrapEnvironment(accountName: string): PressInfraEnvironment {
	return accountName === 'stage' || accountName === 'prod' ? accountName : 'dev';
}

/** The cost center tag, from the vertical's component prefix. */
export function costCenterFor(componentPrefix: string): string {
	const prefix = componentPrefix.trim().toUpperCase().replace(/[^A-Z0-9]/g, '');
	return `CLV-${prefix || 'FORGE'}`;
}

/** A readable message for an AWS creation failure reason. */
export function failureReasonMessage(reason: string | null): string {
	switch (reason) {
		case 'EMAIL_ALREADY_EXISTS':
			return 'The account email was used before. Try a different account name.';
		case 'ACCOUNT_LIMIT_EXCEEDED':
			return 'The Organization has reached its account quota. Ask the owner to raise it, then try again.';
		case 'CONCURRENT_ACCOUNT_MODIFICATION':
			return 'AWS was busy with another account change. Try again in a minute.';
		default:
			return `AWS could not create the account${reason ? ` (${reason})` : ''}.`;
	}
}

/** A readable message for an API error. */
export function accountSetupErrorMessage(error: unknown): string {
	if (error instanceof HttpErrorResponse) {
		const body = error.error as { detail?: string; errors?: Record<string, string[]> } | null;
		if (error.status === 409) {
			return 'That account name is already used in the Organization. Choose another.';
		}
		const validation = body?.errors ? Object.values(body.errors).flat() : [];
		if (validation.length > 0) {
			return validation.join(' ');
		}
		if (body?.detail) {
			return body.detail;
		}
	}
	return 'The request failed. Try again.';
}

function restore(): AccountSetup {
	try {
		const saved = sessionStorage.getItem(ACCOUNT_SETUP_STORAGE_KEY);
		return saved ? { ...IDLE, ...(JSON.parse(saved) as AccountSetup) } : IDLE;
	} catch {
		return IDLE;
	}
}

@Component({
	selector: 'forge-cloud-provider-step',
	standalone: true,
	imports: [
		ReactiveFormsModule,
		MatFormFieldModule,
		MatInputModule,
		MatSelectModule,
		MatButtonModule,
		MatStepperModule,
		MatProgressBarModule,
	],
	changeDetection: ChangeDetectionStrategy.OnPush,
	template: `
		<form [formGroup]="formGroup()" class="form-grid">
			<mat-form-field appearance="outline">
				<mat-label>Provider</mat-label>
				<mat-select formControlName="provider">
					<mat-option value="AWS">AWS</mat-option>
					<mat-option value="Azure" disabled>Azure (coming soon)</mat-option>
					<mat-option value="GCP" disabled>GCP (coming soon)</mat-option>
				</mat-select>
			</mat-form-field>
			<mat-form-field appearance="outline">
				<mat-label>Default Region</mat-label>
				<input matInput type="text" formControlName="defaultRegion" [readonly]="locked()" />
				@if (hasError('defaultRegion', 'required')) {
					<mat-error>Default region is required.</mat-error>
				}
			</mat-form-field>

			<mat-form-field appearance="outline">
				<mat-label>AWS account name</mat-label>
				<input matInput type="text" [formControl]="accountName" [readonly]="locked()" />
				<mat-hint>One word, for example dev. The account is named {{ fullName() }}.</mat-hint>
				@if (accountName.hasError('pattern') || accountName.hasError('required')) {
					<mat-error>Use 3 to 20 lowercase letters and digits, starting with a letter.</mat-error>
				}
			</mat-form-field>
			<div class="create">
				@if (setup().phase === 'idle') {
					<button mat-raised-button color="primary" type="button" (click)="createAccount()" [disabled]="accountName.invalid">
						Create AWS account
					</button>
				} @else if (setup().phase === 'failed') {
					<button mat-raised-button color="primary" type="button" (click)="retry()">Try again</button>
					@if (!setup().accountId) {
						<button mat-button type="button" (click)="startOver()">Change name</button>
					}
				}
			</div>

			@if (setup().phase !== 'idle') {
				<div class="status full-width">
					@if (busy()) {
						<mat-progress-bar mode="indeterminate" />
					}
					<p class="phase">{{ phaseLabel() }}</p>
					@if (setup().error) {
						<p class="error">{{ setup().error }}</p>
					}
					@if (setup().runUrl) {
						<a [href]="setup().runUrl" target="_blank" rel="noopener">View the setup run</a>
					}
				</div>
			}

			@if (setup().email) {
				<mat-form-field appearance="outline" class="full-width">
					<mat-label>Account email</mat-label>
					<input matInput type="text" [value]="setup().email" readonly />
				</mat-form-field>
			}
			<mat-form-field appearance="outline">
				<mat-label>AWS Account Id</mat-label>
				<input matInput type="text" formControlName="awsAccountId" readonly />
				<mat-hint>Filled in when the account is created.</mat-hint>
			</mat-form-field>
			<mat-form-field appearance="outline">
				<mat-label>IAM Role ARN</mat-label>
				<input matInput type="text" formControlName="iamRoleArn" readonly />
				<mat-hint>Forge's read role in the new account.</mat-hint>
			</mat-form-field>

			<div class="actions full-width">
				<button mat-button matStepperPrevious type="button">Back</button>
				<button mat-raised-button color="primary" matStepperNext type="button" [disabled]="formGroup().invalid || setup().phase !== 'ready'">
					Next
				</button>
			</div>
		</form>
	`,
	styles: [
		`
			.form-grid {
				display: grid;
				grid-template-columns: repeat(2, minmax(0, 1fr));
				gap: 1.15rem;
			}
			.form-grid mat-form-field {
				margin-bottom: 0.5rem;
			}
			.full-width {
				grid-column: 1 / -1;
			}
			.create {
				display: flex;
				align-items: center;
				gap: 0.5rem;
			}
			.status .phase {
				margin: 0.5rem 0 0;
				font-weight: 500;
			}
			.status .error {
				margin: 0.25rem 0 0;
				color: var(--mat-sys-error, #b00020);
			}
			.actions {
				display: flex;
				justify-content: flex-end;
				gap: 0.5rem;
			}
		`,
	],
})
export class CloudProviderStepComponent implements OnInit {
	readonly formGroup = input.required<FormGroup>();
	/** The Vertical Identity step: the account is named and tagged after its slug. */
	readonly identityForm = input.required<FormGroup>();

	private readonly api = inject(AWS_ACCOUNT_API_SERVICE) as IAwsAccountApiService;
	private readonly destroyRef = inject(DestroyRef);
	private polling: Subscription | null = null;

	readonly setup = signal<AccountSetup>(restore());
	readonly accountName = new FormControl(this.setup().accountName, {
		nonNullable: true,
		validators: [Validators.required, Validators.pattern(ACCOUNT_NAME_PATTERN)],
	});
	private readonly name = signal(this.accountName.value);

	readonly locked = computed(() => this.setup().phase !== 'idle' && !(this.setup().phase === 'failed' && !this.setup().accountId));
	readonly busy = computed(() => this.setup().phase === 'creating' || this.setup().phase === 'bootstrapping');
	fullName(): string {
		return `${this.slug() || '<slug>'}-${this.name() || '<name>'}`;
	}
	readonly phaseLabel = computed(() => {
		switch (this.setup().phase) {
			case 'creating':
				return 'Creating the AWS account. This usually takes 1 to 3 minutes.';
			case 'bootstrapping':
				return 'Setting up the account for Press Infra. This usually takes 3 to 5 minutes.';
			case 'ready':
				return 'Ready. The account is created and set up.';
			case 'failed':
				return 'Account setup did not finish.';
			default:
				return '';
		}
	});

	constructor() {
		this.accountName.valueChanges.pipe(takeUntilDestroyed()).subscribe((value) => this.name.set(value));
	}

	ngOnInit(): void {
		const current = this.setup();
		if (current.phase === 'creating' && current.requestId) {
			this.pollRequest(current.requestId);
		} else if (current.phase === 'bootstrapping' && current.runId) {
			this.pollRun(current.runId);
		} else if (current.phase === 'ready' && current.accountId) {
			this.fillAccount(current.accountId);
		}
	}

	hasError(name: string, errorCode: string): boolean {
		const control: AbstractControl | null = this.formGroup().get(name);
		return !!control && control.hasError(errorCode) && (control.touched || control.dirty);
	}

	createAccount(): void {
		const slug = this.slug();
		const slugControl = this.identityForm().get('slug');
		if (!slug || slugControl?.invalid) {
			this.update({ phase: 'failed', error: 'Complete the Vertical Identity step first: the account is named after the slug.' });
			return;
		}
		this.update({ ...IDLE, phase: 'creating', accountName: this.accountName.value });
		this.api
			.createAccount({ verticalSlug: slug, accountName: this.accountName.value })
			.pipe(takeUntilDestroyed(this.destroyRef))
			.subscribe({
				next: (created) => {
					this.update({ requestId: created.requestId, email: created.email });
					this.pollRequest(created.requestId);
				},
				error: (error: unknown) => this.update({ phase: 'failed', error: accountSetupErrorMessage(error) }),
			});
	}

	retry(): void {
		const accountId = this.setup().accountId;
		if (accountId) {
			this.startBootstrap(accountId);
		} else {
			this.createAccount();
		}
	}

	startOver(): void {
		this.polling?.unsubscribe();
		this.update({ ...IDLE, accountName: this.accountName.value });
	}

	private pollRequest(requestId: string): void {
		this.polling?.unsubscribe();
		this.polling = timer(0, REQUEST_POLL_MS)
			.pipe(
				switchMap(() => this.api.getRequest(requestId)),
				filter((request) => request.state !== 'IN_PROGRESS'),
				take(1),
				takeUntilDestroyed(this.destroyRef),
			)
			.subscribe({
				next: (request) => {
					if (request.state === 'SUCCEEDED' && request.accountId) {
						this.update({ accountId: request.accountId });
						this.startBootstrap(request.accountId);
					} else {
						this.update({ phase: 'failed', error: failureReasonMessage(request.failureReason) });
					}
				},
				error: (error: unknown) => this.update({ phase: 'failed', error: accountSetupErrorMessage(error) }),
			});
	}

	private startBootstrap(accountId: string): void {
		const identity = this.identityForm().getRawValue() as { slug: string; ownerEmail: string; componentPrefix: string };
		this.update({ phase: 'bootstrapping', error: null, runId: null, runUrl: null });
		this.api
			.startBootstrap(accountId, {
				verticalSlug: identity.slug.trim(),
				environment: bootstrapEnvironment(this.setup().accountName),
				owner: identity.ownerEmail.trim(),
				costCenter: costCenterFor(identity.componentPrefix),
				region: (this.formGroup().get('defaultRegion')?.value as string | undefined)?.trim() || 'us-east-1',
			})
			.pipe(takeUntilDestroyed(this.destroyRef))
			.subscribe({
				next: (started) => {
					this.update({ runId: started.runId, runUrl: started.runUrl });
					this.pollRun(started.runId);
				},
				error: (error: unknown) => this.update({ phase: 'failed', error: accountSetupErrorMessage(error) }),
			});
	}

	private pollRun(runId: number): void {
		this.polling?.unsubscribe();
		// GitHub can answer 404 for a few seconds after it creates a run, so a 404 only fails after several polls.
		let notFound = 0;
		this.polling = timer(RUN_FIRST_POLL_MS, RUN_POLL_MS)
			.pipe(
				switchMap(() =>
					this.api.getBootstrapRun(runId).pipe(
						catchError((error: unknown) =>
							error instanceof HttpErrorResponse && error.status === 404 && ++notFound < RUN_NOT_FOUND_LIMIT
								? of(null)
								: throwError(() => error),
						),
					),
				),
				filter((run): run is PressInfraRun => run?.state === 'completed'),
				take(1),
				takeUntilDestroyed(this.destroyRef),
			)
			.subscribe({
				next: (run) => {
					const accountId = this.setup().accountId;
					if (run.conclusion === 'success' && accountId) {
						this.update({ phase: 'ready', runUrl: run.runUrl });
						this.fillAccount(accountId);
					} else {
						this.update({
							phase: 'failed',
							runUrl: run.runUrl,
							error: `The account was created, but its setup ended with "${run.conclusion ?? 'unknown'}". Open the run for details, then try again.`,
						});
					}
				},
				error: (error: unknown) => this.update({ phase: 'failed', error: accountSetupErrorMessage(error) }),
			});
	}

	private fillAccount(accountId: string): void {
		this.formGroup().patchValue({ awsAccountId: accountId, iamRoleArn: forgeReadRoleArn(accountId) });
		this.formGroup().markAsDirty();
	}

	private slug(): string {
		return ((this.identityForm().get('slug')?.value as string | undefined) ?? '').trim();
	}

	private update(change: Partial<AccountSetup>): void {
		this.setup.update((current) => ({ ...current, ...change }));
		sessionStorage.setItem(ACCOUNT_SETUP_STORAGE_KEY, JSON.stringify(this.setup()));
	}
}
