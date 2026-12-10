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
import { ChangeDetectionStrategy, Component, computed, inject, input, model, output, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { HttpErrorResponse } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { Subject, catchError, map, merge, of, switchMap, tap } from 'rxjs';

import { PRESS_INFRA_API_SERVICE } from '@core/api/press-infra-api.service';
import {
	PRESS_INFRA_ENVIRONMENTS,
	PressInfraEnvironment,
	PressInfraState,
	PressInfraStatus,
} from '@core/models/press-infra.model';

const STATE_LABELS: Record<PressInfraState, string> = {
	Onboarded: 'Onboarded',
	NotOnboarded: 'Not onboarded',
	NotConfigured: 'Not configured',
	Unreachable: 'Unreachable',
};

/**
 * Press Infra step (read-only, Stage 1): shows whether the default AWS resources exist for the selected vertical and
 * environment, lists the published values, and gives the deploy command when they do not exist yet.
 */
@Component({
	selector: 'forge-press-infra-step',
	standalone: true,
	imports: [MatButtonModule, MatFormFieldModule, MatIconModule, MatSelectModule],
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
							<tr><th>SSM parameter</th><th>Value</th></tr>
						</thead>
						<tbody>
							@for (parameter of current.parameters; track parameter.name) {
								<tr><td><code>{{ parameter.name }}</code></td><td><code>{{ parameter.value }}</code></td></tr>
							}
						</tbody>
					</table>
				}

				@if (current.status === 'Onboarded') {
					<p class="step-hint">
						REST API prints use these values automatically, for example the chat usage table
						<code>{{ current.usageTableName }}</code>.
					</p>
				} @else if (current.deployCommand) {
					<div class="press-infra-command">
						<p class="step-hint">
							To onboard, run this from <code>pervaxis-forge-infra</code> after the account is CDK-bootstrapped.
							Replace the values in angle brackets. Prints generated before onboarding use the default values.
						</p>
						<pre>{{ current.deployCommand }}</pre>
						<button mat-stroked-button type="button" (click)="copyCommand(current.deployCommand)">
							<mat-icon>content_copy</mat-icon>
							{{ copied() ? 'Copied' : 'Copy command' }}
						</button>
					</div>
				}
			</div>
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

			.state-onboarded { border-left-color: #16a34a; }
			.state-notonboarded { border-left-color: #d97706; }
			.state-notconfigured { border-left-color: #64748b; }
			.state-unreachable { border-left-color: #dc2626; }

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

			.state-onboarded .state-badge { background: #dcfce7; color: #166534; }
			.state-notonboarded .state-badge { background: #fef3c7; color: #92400e; }
			.state-unreachable .state-badge { background: #fee2e2; color: #991b1b; }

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

	private readonly refresh$ = new Subject<void>();
	private readonly target = computed(() => ({ slug: this.verticalSlug().trim(), environment: this.environment() }));

	constructor() {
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
			const detail = typeof error.error === 'object' && error.error ? error.error.detail ?? error.error.title : null;
			return `Could not check Press Infra (${error.status}${detail ? `: ${detail}` : ''}).`;
		}
		return 'Could not check Press Infra.';
	}
}
