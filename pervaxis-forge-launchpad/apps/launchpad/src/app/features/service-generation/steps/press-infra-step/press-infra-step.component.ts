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
import {
	ChangeDetectionStrategy,
	Component,
	DestroyRef,
	computed,
	inject,
	input,
	model,
	output,
	signal,
} from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { Subject, Subscription, catchError, filter, map, merge, of, switchMap, takeWhile, tap, timer } from 'rxjs';

import { PRESS_INFRA_API_SERVICE } from '@core/api/press-infra-api.service';
import {
	PRESS_INFRA_ENVIRONMENTS,
	PressInfraEnvironment,
	PressInfraPlan,
	PressInfraRun,
	PressInfraRunMode,
	PressInfraRunResult,
	PressInfraState,
	PressInfraStatus,
} from '@core/models/press-infra.model';

const STATE_LABELS: Record<PressInfraState, string> = {
	Onboarded: 'Onboarded',
	NotOnboarded: 'Not onboarded',
	NotConfigured: 'Not configured',
	Unreachable: 'Unreachable',
};

const RESULT_LABELS: Record<PressInfraRunResult['status'], string> = {
	planned: 'Preview ready',
	'no-changes': 'No changes',
	deployed: 'Deployed',
	blocked: 'Blocked',
	failed: 'Failed',
};

// Same rules as the Forge API and pervaxis-forge-infra/lib/config/inputs.ts.
const COST_CENTER = /^[A-Za-z0-9][A-Za-z0-9_-]{0,31}$/;
const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
const COST_CENTER_KEY = 'forge.pressInfra.costCenter.';
const POLL_FIRST_MS = 3000;
const POLL_EVERY_MS = 5000;
const MAX_POLL_FAILURES = 5;

/**
 * Press Infra step: shows whether the default AWS resources exist for the selected vertical and environment, and
 * onboards them from the wizard through GitHub Actions (spec 3.8): Preview changes, then Deploy with a typed
 * confirmation, then the status turns Onboarded.
 */
@Component({
	selector: 'forge-press-infra-step',
	standalone: true,
	imports: [MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule, MatSelectModule],
	changeDetection: ChangeDetectionStrategy.OnPush,
	template: `
		<div class="press-infra-toolbar">
			<mat-form-field class="environment-field">
				<mat-label>Environment</mat-label>
				<mat-select [value]="environment()" (selectionChange)="environment.set($event.value)">
					@for (option of environments; track option) {
						<mat-option [value]="option">{{ option }}</mat-option>
					}
				</mat-select>
			</mat-form-field>
			<button mat-stroked-button type="button" (click)="refresh()" [disabled]="loading() || !verticalSlug().trim()">
				<mat-icon>refresh</mat-icon>
				Check again
			</button>
		</div>

		@if (!verticalSlug().trim()) {
			<p class="step-hint">Select a vertical to check its Press Infra resources.</p>
		} @else if (loading()) {
			<p class="loading-hint">Checking the vertical's AWS account...</p>
		} @else if (requestError()) {
			<div class="press-infra-box state-unreachable">
				<p>{{ requestError() }}</p>
			</div>
		} @else if (status(); as current) {
			<div class="press-infra-box" [class]="'press-infra-box state-' + current.status.toLowerCase()">
				<div class="press-infra-heading">
					<span class="state-badge">{{ stateLabel(current.status) }}</span>
					<span class="press-infra-target">
						{{ current.domain }} ({{ current.environment }})
						@if (current.accountId) {
							· account {{ current.accountId }}
						}
						@if (current.region) {
							· {{ current.region }}
						}
					</span>
				</div>

				@if (current.message) {
					<p class="press-infra-message">{{ current.message }}</p>
				}

				@if (current.parameters.length > 0) {
					<table class="press-infra-parameters">
						<thead>
							<tr>
								<th>SSM parameter</th>
								<th>Value</th>
							</tr>
						</thead>
						<tbody>
							@for (parameter of current.parameters; track parameter.name) {
								<tr>
									<td>
										<code>{{ parameter.name }}</code>
									</td>
									<td>
										<code>{{ parameter.value }}</code>
									</td>
								</tr>
							}
						</tbody>
					</table>
				}

				@if (current.status === 'Onboarded') {
					<p class="step-hint">
						REST API prints use these values automatically, for example the chat usage table
						<code>{{ current.usageTableName }}</code
						>.
					</p>
				}
			</div>

			@if (current.status === 'Onboarded' || current.status === 'NotOnboarded') {
				<div class="press-infra-onboard">
					<h4>
						{{ current.status === 'Onboarded' ? 'Update infrastructure' : 'Onboard' }}
					</h4>
					<p class="step-hint">
						Runs in GitHub Actions and deploys into account
						{{ current.accountId }}. Preview first: nothing changes until you deploy.
					</p>

					<div class="onboard-fields">
						<mat-form-field class="onboard-field">
							<mat-label>Cost center</mat-label>
							<input
								matInput
								[value]="costCenter()"
								(input)="onCostCenter($any($event.target).value)"
								[disabled]="runActive()"
								placeholder="CLV-PLATFORM"
							/>
							@if (costCenter() && !costCenterValid()) {
								<mat-error>1–32 letters, digits, hyphens or underscores.</mat-error>
							}
						</mat-form-field>
						<mat-form-field class="onboard-field">
							<mat-label>Owner email (optional)</mat-label>
							<input
								matInput
								type="email"
								[value]="owner()"
								(input)="onOwner($any($event.target).value)"
								[disabled]="runActive()"
								placeholder="The vertical's owner email"
							/>
						</mat-form-field>
					</div>

					<div class="onboard-actions">
						<button
							mat-flat-button
							color="primary"
							type="button"
							(click)="startPlan()"
							[disabled]="runActive() || !costCenterValid() || !ownerValid()"
						>
							<mat-icon>preview</mat-icon>
							Preview changes
						</button>
					</div>

					@if (runError()) {
						<p class="run-error">{{ runError() }}</p>
					}

					@if (run(); as currentRun) {
						<div class="run-box" [class.run-failed]="runFailed()">
							<div class="run-heading">
								<span class="state-badge">{{ runLabel() }}</span>
								<a [href]="currentRun.runUrl" target="_blank" rel="noopener">View run on GitHub</a>
							</div>

							@if (currentRun.result; as result) {
								@if (result.summary) {
									<p class="run-summary">{{ result.summary }}</p>
								}
								@if (result.failedStage) {
									<p class="run-error">Failed at: {{ result.failedStage }}. Open the run on GitHub for details.</p>
								}
								@if (currentRun.mode === 'plan' && result.plan; as plan) {
									@if (plan.resources.length > 0) {
										<table class="press-infra-parameters">
											<thead>
												<tr>
													<th>Change</th>
													<th>Resource type</th>
													<th>Name</th>
												</tr>
											</thead>
											<tbody>
												@for (resource of plan.resources; track resource.logicalId) {
													<tr
														[class.data-risk-row]="
															resource.dataResource && (resource.change === 'remove' || resource.replacement)
														"
													>
														<td>
															{{ resource.replacement ? 'replace' : resource.change }}
														</td>
														<td>
															<code>{{ resource.type }}</code>
														</td>
														<td>
															<code>{{ resource.logicalId }}</code>
														</td>
													</tr>
												}
											</tbody>
										</table>
									}
								}
							} @else if (currentRun.state === 'completed') {
								<p class="run-error">The run finished without a result. Open the run on GitHub for details.</p>
							} @else {
								<p class="loading-hint">
									{{ currentRun.mode === 'plan' ? 'Previewing changes' : 'Deploying' }}… this usually takes 1–3 minutes.
								</p>
							}
						</div>
					}

					@if (planReady(); as plan) {
						<div class="deploy-box" [class.deploy-risk]="plan.dataRisk">
							@if (plan.dataRisk) {
								<p class="run-error">These changes replace or delete a data resource. Its data will be lost.</p>
							}
							<mat-form-field class="onboard-field confirm-field">
								<mat-label>Type {{ expectedConfirmation() }} to deploy</mat-label>
								<input
									matInput
									[value]="confirmation()"
									(input)="confirmation.set($any($event.target).value)"
									[disabled]="runActive()"
									autocomplete="off"
								/>
							</mat-form-field>
							<button
								mat-flat-button
								[color]="plan.dataRisk ? 'warn' : 'primary'"
								type="button"
								(click)="startDeploy()"
								[disabled]="runActive() || confirmation() !== expectedConfirmation()"
							>
								<mat-icon>rocket_launch</mat-icon>
								Deploy
							</button>
						</div>
					}
				</div>

				@if (current.deployCommand) {
					<details class="press-infra-command">
						<summary>Or deploy from your machine</summary>
						<p class="step-hint">
							Run this from <code>pervaxis-forge-infra</code>. Replace the values in angle brackets.
						</p>
						<pre>{{ current.deployCommand }}</pre>
						<button mat-stroked-button type="button" (click)="copyCommand(current.deployCommand)">
							<mat-icon>content_copy</mat-icon>
							{{ copied() ? 'Copied' : 'Copy command' }}
						</button>
					</details>
				}
			}
		}
	`,
	styles: [
		`
			.press-infra-toolbar {
				display: flex;
				align-items: center;
				gap: 1rem;
				flex-wrap: wrap;
			}

			.environment-field {
				width: 200px;
			}

			.press-infra-box {
				border: 1px solid #e2e8f0;
				border-left-width: 4px;
				border-radius: 0.5rem;
				padding: 1rem;
				background: #fff;
			}

			.state-onboarded {
				border-left-color: #16a34a;
			}
			.state-notonboarded {
				border-left-color: #d97706;
			}
			.state-notconfigured {
				border-left-color: #64748b;
			}
			.state-unreachable {
				border-left-color: #dc2626;
			}

			.press-infra-heading {
				display: flex;
				align-items: center;
				gap: 0.75rem;
				flex-wrap: wrap;
			}

			.state-badge {
				font-weight: 600;
				font-size: 0.85rem;
				padding: 0.15rem 0.6rem;
				border-radius: 999px;
				background: #f1f5f9;
				color: #0f172a;
			}

			.state-onboarded .state-badge {
				background: #dcfce7;
				color: #166534;
			}
			.state-notonboarded .state-badge {
				background: #fef3c7;
				color: #92400e;
			}
			.state-unreachable .state-badge {
				background: #fee2e2;
				color: #991b1b;
			}

			.press-infra-target,
			.press-infra-message {
				color: #475569;
				font-size: 0.9rem;
			}

			.press-infra-parameters {
				width: 100%;
				border-collapse: collapse;
				margin: 0.75rem 0;
				font-size: 0.85rem;
			}

			.press-infra-parameters th,
			.press-infra-parameters td {
				text-align: left;
				padding: 0.4rem 0.5rem;
				border-bottom: 1px solid #e2e8f0;
				word-break: break-all;
			}

			.press-infra-command pre {
				background: #0f172a;
				color: #e2e8f0;
				padding: 0.75rem;
				border-radius: 0.5rem;
				white-space: pre-wrap;
				word-break: break-all;
				font-size: 0.8rem;
			}

			.step-hint,
			.loading-hint {
				color: #64748b;
				font-size: 0.875rem;
			}

			.press-infra-onboard {
				margin-top: 1rem;
				border: 1px solid #e2e8f0;
				border-radius: 0.5rem;
				padding: 1rem;
				background: #f8fafc;
			}

			.press-infra-onboard h4 {
				margin: 0 0 0.25rem;
			}

			.onboard-fields,
			.onboard-actions,
			.deploy-box {
				display: flex;
				align-items: center;
				gap: 1rem;
				flex-wrap: wrap;
			}

			.onboard-field {
				width: 280px;
			}

			.run-box,
			.deploy-box {
				margin-top: 0.75rem;
				border: 1px solid #e2e8f0;
				border-left: 4px solid #2563eb;
				border-radius: 0.5rem;
				padding: 0.75rem 1rem;
				background: #fff;
			}

			.run-box.run-failed,
			.deploy-box.deploy-risk {
				border-left-color: #dc2626;
			}

			.run-heading {
				display: flex;
				align-items: center;
				gap: 0.75rem;
				flex-wrap: wrap;
			}

			.run-summary {
				margin: 0.5rem 0 0;
				font-weight: 500;
			}

			.run-error {
				color: #b91c1c;
				font-size: 0.875rem;
			}

			.data-risk-row td {
				color: #b91c1c;
				font-weight: 600;
			}

			.press-infra-command {
				margin-top: 1rem;
			}

			.press-infra-command summary {
				cursor: pointer;
				color: #475569;
				font-size: 0.875rem;
			}
		`,
	],
})
export class PressInfraStepComponent {
	private readonly api = inject(PRESS_INFRA_API_SERVICE);

	/** The selected vertical. Its slug is the Press Infra domain. */
	readonly verticalSlug = input.required<string>();
	readonly environment = model<PressInfraEnvironment>('dev');
	/** Emits null while a check runs, then the result (or null if the check failed). */
	readonly statusChange = output<PressInfraStatus | null>();

	readonly environments = PRESS_INFRA_ENVIRONMENTS;
	readonly status = signal<PressInfraStatus | null>(null);
	readonly loading = signal(false);
	readonly requestError = signal<string | null>(null);
	readonly copied = signal(false);

	// Onboarding runs (spec 3.8): preview (plan) first, then deploy with a typed confirmation.
	readonly costCenter = signal('');
	readonly owner = signal('');
	readonly confirmation = signal('');
	readonly run = signal<PressInfraRun | null>(null);
	readonly runError = signal<string | null>(null);
	private readonly starting = signal(false);
	/** The cost center and owner the current preview was made with. Changing either needs a new preview. */
	private readonly planInputs = signal<string | null>(null);

	readonly costCenterValid = computed(() => COST_CENTER.test(this.costCenter().trim()));
	readonly ownerValid = computed(() => !this.owner().trim() || EMAIL.test(this.owner().trim()));
	readonly runActive = computed(() => {
		const run = this.run();
		return this.starting() || (run !== null && run.state !== 'completed');
	});
	readonly runFailed = computed(() => {
		const run = this.run();
		if (!run || run.state !== 'completed') return false;
		return run.conclusion !== 'success' || run.result?.status === 'failed' || run.result?.status === 'blocked';
	});
	readonly runLabel = computed(() => {
		const run = this.run();
		if (!run) return '';
		if (run.state === 'queued') return 'Waiting to start';
		if (run.state === 'in_progress') return run.mode === 'plan' ? 'Previewing' : 'Deploying';
		if (run.conclusion === 'cancelled') return 'Cancelled';
		return RESULT_LABELS[run.result?.status ?? 'failed'] ?? 'Finished';
	});
	/** The preview to deploy: a successful plan run with changes, made with the current inputs. */
	readonly planReady = computed<PressInfraPlan | null>(() => {
		const run = this.run();
		const plan = run?.result?.plan;
		if (!run || run.mode !== 'plan' || run.state !== 'completed' || run.conclusion !== 'success') return null;
		if (run.result?.status !== 'planned' || !plan?.hasChanges) return null;
		return this.planInputs() === this.inputsKey() ? plan : null;
	});
	readonly expectedConfirmation = computed(() =>
		this.planReady()?.dataRisk ? `REPLACE ${this.target().slug}-${this.target().environment}` : 'DEPLOY',
	);

	private readonly refresh$ = new Subject<void>();
	private readonly target = computed(() => ({
		slug: this.verticalSlug().trim(),
		environment: this.environment(),
	}));
	private polling: Subscription | null = null;

	constructor() {
		inject(DestroyRef).onDestroy(() => this.stopPolling());

		// A different vertical or environment starts over: no run, no preview.
		toObservable(this.target)
			.pipe(takeUntilDestroyed())
			.subscribe(({ slug }) => {
				this.stopPolling();
				this.run.set(null);
				this.runError.set(null);
				this.confirmation.set('');
				this.planInputs.set(null);
				this.costCenter.set(slug ? (localStorage.getItem(COST_CENTER_KEY + slug) ?? '') : '');
			});

		merge(toObservable(this.target), this.refresh$.pipe(map(() => this.target())))
			.pipe(
				tap(() => {
					this.status.set(null);
					this.requestError.set(null);
					this.statusChange.emit(null);
				}),
				switchMap(({ slug, environment }) => {
					if (!slug) return of(null);
					this.loading.set(true);
					return this.api.getStatus(slug, environment).pipe(
						catchError((error: unknown) => {
							this.requestError.set(this.describeError(error));
							return of(null);
						}),
					);
				}),
				takeUntilDestroyed(),
			)
			.subscribe((status) => {
				this.loading.set(false);
				this.status.set(status);
				this.statusChange.emit(status);
			});
	}

	refresh(): void {
		this.refresh$.next();
	}

	onCostCenter(value: string): void {
		this.costCenter.set(value);
	}

	onOwner(value: string): void {
		this.owner.set(value);
	}

	startPlan(): void {
		this.confirmation.set('');
		this.planInputs.set(this.inputsKey());
		this.start({ mode: 'plan' });
	}

	startDeploy(): void {
		if (!this.planReady() || this.confirmation() !== this.expectedConfirmation()) return;
		this.start({ mode: 'deploy', confirmation: this.confirmation() });
	}

	private start(options: { mode: PressInfraRunMode; confirmation?: string }): void {
		const { slug, environment } = this.target();
		const costCenter = this.costCenter().trim();
		if (!slug || !this.costCenterValid() || !this.ownerValid()) return;
		localStorage.setItem(COST_CENTER_KEY + slug, costCenter);

		this.stopPolling();
		this.starting.set(true);
		this.runError.set(null);
		this.api
			.startRun(slug, {
				mode: options.mode,
				environment,
				costCenter,
				owner: this.owner().trim() || null,
				confirmation: options.confirmation ?? null,
			})
			.subscribe({
				next: (started) => {
					this.starting.set(false);
					this.run.set({
						...started,
						state: 'queued',
						conclusion: null,
						result: null,
					});
					this.follow(slug, started.runId);
				},
				error: (error: unknown) => {
					this.starting.set(false);
					this.runError.set(this.describeRunError(error));
				},
			});
	}

	/** Reads the run every few seconds until it completes. */
	private follow(slug: string, runId: number): void {
		let failures = 0;
		this.polling = timer(POLL_FIRST_MS, POLL_EVERY_MS)
			.pipe(
				switchMap(() =>
					this.api.getRun(slug, runId).pipe(
						catchError((error: unknown) => {
							failures++;
							if (failures >= MAX_POLL_FAILURES) {
								this.runError.set(`${this.describeRunError(error)} Open the run on GitHub to follow it.`);
								this.stopPolling();
							}
							return of(null);
						}),
					),
				),
				filter((run): run is PressInfraRun => run !== null),
				takeWhile((run) => run.state !== 'completed', true),
			)
			.subscribe((run) => {
				failures = 0;
				this.run.set(run);
				if (run.state === 'completed' && run.mode === 'deploy' && run.conclusion === 'success') {
					this.confirmation.set('');
					this.refresh();
				}
			});
	}

	private stopPolling(): void {
		this.polling?.unsubscribe();
		this.polling = null;
	}

	private inputsKey(): string {
		return `${this.costCenter().trim()}|${this.owner().trim().toLowerCase()}`;
	}

	private describeRunError(error: unknown): string {
		if (error instanceof HttpErrorResponse) {
			const body = typeof error.error === 'object' && error.error ? error.error : null;
			const fieldErrors = body?.errors
				? Object.values(body.errors as Record<string, string[]>)
						.flat()
						.join(' ')
				: '';
			const detail = fieldErrors || body?.detail || body?.title || '';
			return `Could not run Press Infra (${error.status}${detail ? `: ${detail}` : ''}).`;
		}
		return 'Could not run Press Infra.';
	}

	stateLabel(state: PressInfraState): string {
		return STATE_LABELS[state] ?? state;
	}

	copyCommand(command: string): void {
		navigator.clipboard?.writeText(command).then(
			() => {
				this.copied.set(true);
				setTimeout(() => this.copied.set(false), 2000);
			},
			() => this.copied.set(false),
		);
	}

	private describeError(error: unknown): string {
		if (error instanceof HttpErrorResponse) {
			const detail = typeof error.error === 'object' && error.error ? (error.error.detail ?? error.error.title) : null;
			return `Could not check Press Infra (${error.status}${detail ? `: ${detail}` : ''}).`;
		}
		return 'Could not check Press Infra.';
	}
}
