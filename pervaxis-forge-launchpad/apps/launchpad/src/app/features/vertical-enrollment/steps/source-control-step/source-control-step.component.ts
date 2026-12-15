// Copyright © Clarivex Technologies. All rights reserved.
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormGroup } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatStepperModule } from '@angular/material/stepper';
import { catchError, of } from 'rxjs';

import { DEFAULT_GITHUB_SETTINGS, GitHubApiService, GitHubSettings } from '@core/api/github-api.service';

/**
 * GitHub for the vertical: every vertical uses the Forge organization and Forge's own token, so there is nothing to
 * enter (docs/FORGE_GITHUB_STUDIO_SPEC.md, G1–G5). The form group only carries the fixed values to the request.
 */
@Component({
	selector: 'forge-source-control-step',
	standalone: true,
	imports: [MatButtonModule, MatIconModule, MatStepperModule],
	changeDetection: ChangeDetectionStrategy.OnPush,
	template: `
		<div class="github-panel">
			<div class="github-row">
				<mat-icon>corporate_fare</mat-icon>
				<div>
					<div class="label">GitHub organization</div>
					<div class="value">
						<a [href]="'https://github.com/' + settings().organization" target="_blank" rel="noopener">
							{{ settings().organization }}
						</a>
					</div>
				</div>
			</div>
			<ul class="github-facts">
				<li>Repositories are <strong>{{ settings().visibility }}</strong>.</li>
				<li>
					Each print gets its own repository, for example
					<code>&lt;vertical&gt;-ui</code> and <code>&lt;vertical&gt;-bff</code>.
				</li>
				<li>
					Branches <code>{{ settings().mainBranch }}</code> and <code>{{ settings().defaultBranch }}</code>;
					developers work from <code>{{ settings().defaultBranch }}</code> (the default branch).
				</li>
				<li>Forge uses its own GitHub access. No token is needed here.</li>
			</ul>
		</div>
		<div class="actions">
			<button mat-button matStepperPrevious>Back</button>
			<button mat-raised-button color="primary" matStepperNext>Next</button>
		</div>
	`,
	styles: [
		`
			.github-panel {
				border: 1px solid #e2e8f0;
				border-radius: 0.5rem;
				padding: 1rem;
				background: #f8fafc;
			}
			.github-row {
				display: flex;
				align-items: center;
				gap: 0.75rem;
			}
			.label {
				font-size: 0.8rem;
				color: #64748b;
			}
			.value {
				font-weight: 600;
			}
			.github-facts {
				margin: 0.75rem 0 0;
				padding-left: 1.25rem;
				color: #475569;
				font-size: 0.9rem;
				line-height: 1.6;
			}
			.actions {
				display: flex;
				justify-content: flex-end;
				gap: 0.5rem;
				margin-top: 1rem;
			}
		`,
	],
})
export class SourceControlStepComponent implements OnInit {
	/** Carries the fixed values (platform, organization) into the enrollment request. */
	readonly formGroup = input.required<FormGroup>();
	readonly settings = signal<GitHubSettings>(DEFAULT_GITHUB_SETTINGS);

	private readonly gitHubApi = inject(GitHubApiService);
	private readonly destroyRef = inject(DestroyRef);

	ngOnInit(): void {
		this.gitHubApi
			.getSettings()
			.pipe(
				catchError(() => of(DEFAULT_GITHUB_SETTINGS)),
				takeUntilDestroyed(this.destroyRef),
			)
			.subscribe((settings) => {
				this.settings.set(settings);
				this.formGroup().patchValue({ gitHubOrg: settings.organization });
			});
	}
}
