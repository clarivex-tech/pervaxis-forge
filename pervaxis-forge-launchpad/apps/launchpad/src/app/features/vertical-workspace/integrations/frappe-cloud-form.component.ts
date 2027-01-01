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

import {
	ChangeDetectionStrategy,
	Component,
	input,
	output,
	signal,
	computed,
	effect,
	inject,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';

import { FRAPPE_API_SERVICE } from '@core/api/frappe-api.service';
import {
	CreateFrappeSiteRequest,
	FrappeCloudPlan,
	FrappeSiteResponse,
} from '@core/models/frappe.model';
import { FrappeSiteModalComponent } from './frappe-site-modal.component';

@Component({
	selector: 'forge-frappe-cloud-form',
	standalone: true,
	imports: [
		CommonModule,
		ReactiveFormsModule,
		MatButtonModule,
		MatIconModule,
		MatInputModule,
		MatFormFieldModule,
		MatSelectModule,
		MatChipsModule,
		MatProgressSpinnerModule,
		MatTooltipModule,
		MatSnackBarModule,
		MatDialogModule,
	],
	template: `
		<div class="frappe-cloud-section">
			<div class="section-header">
				<div class="header-content">
					<h3>Frappe Cloud</h3>
					<p class="section-description">
						Register and manage Frappe Cloud sites for this vertical
					</p>
				</div>
				@if (isConnected()) {
					<mat-chip class="connected-chip" disabled>
						<mat-icon>check_circle</mat-icon>
						Connected
					</mat-chip>
				}
				@if (!isConnected()) {
					<mat-chip class="disconnected-chip" disabled>
						<mat-icon>cancel</mat-icon>
						Not Connected
					</mat-chip>
				}
			</div>

			@if (isConnected() && currentSite()) {
				<div class="connected-state">
					<div class="site-info">
						<div class="site-detail">
							<span class="detail-label">Site Name:</span>
							<span class="detail-value">{{ currentSite()?.siteName }}</span>
						</div>
						<div class="site-detail">
							<span class="detail-label">Site URL:</span>
							<a [href]="currentSite()?.siteUrl" target="_blank" class="detail-value site-url">
								{{ currentSite()?.siteUrl }}
								<mat-icon class="external-link">open_in_new</mat-icon>
							</a>
						</div>
						<div class="site-detail">
							<span class="detail-label">Plan:</span>
							<span class="detail-value">{{ currentSite()?.planName }}</span>
						</div>
						<div class="site-detail">
							<span class="detail-label">Monthly Cost:</span>
							<span class="detail-value">\${{ currentSite()?.monthlyPrice }}</span>
						</div>
					</div>
				</div>
			}

			@if (!isConnected()) {
				<form [formGroup]="createForm" class="frappe-form">
					<mat-form-field appearance="outline" class="full-width">
						<mat-label>Site Name</mat-label>
						<input
							matInput
							formControlName="siteName"
							placeholder="e.g., clarivolt-dev"
							[matTooltip]="'Frappe site names are lowercase with hyphens'"
						/>
						@if (createForm.get('siteName')?.hasError('required') && createForm.get('siteName')?.touched) {
							<mat-error>Site name is required</mat-error>
						}
						@if (createForm.get('siteName')?.hasError('pattern') && createForm.get('siteName')?.touched) {
							<mat-error>Site name must be lowercase with hyphens and numbers only</mat-error>
						}
					</mat-form-field>

					<mat-form-field appearance="outline" class="full-width">
						<mat-label>Plan</mat-label>
						<mat-select formControlName="planId">
							@for (plan of availablePlans(); track plan.id) {
								<mat-option [value]="plan.id">
									{{ plan.name }} - \${{ plan.monthlyPrice }}/month
								</mat-option>
							}
						</mat-select>
						@if (createForm.get('planId')?.hasError('required') && createForm.get('planId')?.touched) {
							<mat-error>Plan is required</mat-error>
						}
					</mat-form-field>

					<div class="plan-info">
						@if (selectedPlan()) {
							<div class="plan-details">
								<p class="plan-description">{{ selectedPlan()?.description }}</p>
								<ul class="plan-features">
									<li>
										<mat-icon>storage</mat-icon>
										{{ selectedPlan()?.storageGb }}GB Storage
									</li>
									<li>
										<mat-icon>people</mat-icon>
										Up to {{ selectedPlan()?.usersLimit }} Users
									</li>
									<li>
										<mat-icon>attach_money</mat-icon>
										\${{ selectedPlan()?.monthlyPrice }}/month
									</li>
								</ul>
							</div>
						}
					</div>

					<div class="form-actions">
						<button
							mat-raised-button
							color="primary"
							(click)="onCreateClick()"
							[disabled]="!createForm.valid || isCreating()"
							class="create-btn"
						>
							@if (isCreating()) {
								<mat-spinner diameter="20" class="spinner"></mat-spinner>
							}
							@if (!isCreating()) {
								<mat-icon>add_circle</mat-icon>
							}
							{{ isCreating() ? 'Creating Site...' : 'Create Frappe Site' }}
						</button>
					</div>
				</form>
			}

			@if (isLoadingStatus()) {
				<div class="loading-state">
					<mat-spinner diameter="30"></mat-spinner>
					<p>Loading site status...</p>
				</div>
			}
		</div>
	`,
	styles: [`
		.frappe-cloud-section {
			padding: 24px;
			background: #fafbfc;
			border-radius: 8px;
		}

		.section-header {
			display: flex;
			justify-content: space-between;
			align-items: flex-start;
			margin-bottom: 24px;
		}

		.header-content h3 {
			margin: 0 0 4px 0;
			font-size: 18px;
			font-weight: 500;
		}

		.section-description {
			margin: 0;
			font-size: 14px;
			color: #7f8c8d;
		}

		.connected-chip {
			background: #d4edda;
			color: #155724;
		}

		.connected-chip mat-icon {
			color: #28a745;
		}

		.disconnected-chip {
			background: #f8d7da;
			color: #721c24;
		}

		.disconnected-chip mat-icon {
			color: #dc3545;
		}

		.connected-state {
			background: white;
			border: 1px solid #c8e6c9;
			border-radius: 4px;
			padding: 16px;
		}

		.site-info {
			display: flex;
			flex-direction: column;
			gap: 12px;
		}

		.site-detail {
			display: flex;
			justify-content: space-between;
			align-items: center;
			padding: 8px 0;
			font-size: 14px;
		}

		.detail-label {
			font-weight: 500;
			color: #34495e;
			min-width: 120px;
		}

		.detail-value {
			color: #2c3e50;
		}

		.site-url {
			display: flex;
			align-items: center;
			gap: 4px;
			color: #3498db;
			text-decoration: none;
		}

		.site-url:hover {
			text-decoration: underline;
		}

		.external-link {
			font-size: 16px;
			width: 16px;
			height: 16px;
		}

		.frappe-form {
			display: flex;
			flex-direction: column;
			gap: 16px;
		}

		.full-width {
			width: 100%;
		}

		.plan-info {
			margin-top: 16px;
		}

		.plan-details {
			background: white;
			border: 1px solid #e0e0e0;
			border-radius: 4px;
			padding: 16px;
		}

		.plan-description {
			margin: 0 0 12px 0;
			font-size: 14px;
			color: #34495e;
		}

		.plan-features {
			list-style: none;
			margin: 0;
			padding: 0;
			display: flex;
			flex-direction: column;
			gap: 8px;
		}

		.plan-features li {
			display: flex;
			align-items: center;
			gap: 8px;
			font-size: 13px;
			color: #555;
		}

		.plan-features mat-icon {
			font-size: 18px;
			width: 18px;
			height: 18px;
			color: #3498db;
		}

		.form-actions {
			display: flex;
			gap: 8px;
			margin-top: 20px;
		}

		.create-btn {
			display: flex;
			align-items: center;
			gap: 8px;
		}

		.spinner {
			margin-right: 4px;
		}

		.loading-state {
			display: flex;
			flex-direction: column;
			align-items: center;
			justify-content: center;
			gap: 12px;
			padding: 40px 20px;
		}

		.loading-state p {
			margin: 0;
			color: #7f8c8d;
			font-size: 14px;
		}
	`],
	changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FrappeCloudFormComponent {
	readonly verticalId = input.required<string>();
	readonly verticalName = input.required<string>();
	readonly siteCreated = output<FrappeSiteResponse>();

	private readonly fb = inject(FormBuilder);
	private readonly frappeApiService = inject(FRAPPE_API_SERVICE);
	private readonly dialog = inject(MatDialog);
	private readonly snackBar = inject(MatSnackBar);

	readonly isLoadingStatus = signal(false);
	readonly isCreating = signal(false);
	readonly availablePlans = signal<FrappeCloudPlan[]>([]);
	readonly currentSite = signal<FrappeSiteResponse | null>(null);
	readonly isConnected = computed(() => this.currentSite() !== null);

	readonly createForm = this.fb.group({
		siteName: ['', [Validators.required, Validators.pattern(/^[a-z0-9-]+$/)]],
		planId: ['basic', Validators.required],
	});

	// The form value is not a signal, so mirror it; a computed over createForm.get('planId')?.value never updates.
	private readonly planId = toSignal(this.createForm.controls.planId.valueChanges, {
		initialValue: this.createForm.controls.planId.value,
	});
	readonly selectedPlan = computed(() => this.availablePlans().find((p) => p.id === this.planId()) ?? null);

	constructor() {
		effect(() => {
			const verticalId = this.verticalId();
			const verticalName = this.verticalName();

			if (verticalId && verticalName) {
				this.loadPlans();
				this.loadSiteStatus(verticalId);
				// Pre-fill site name from vertical name
				this.createForm.patchValue({
					siteName: this.slugifyName(verticalName),
				});
			}
		});
	}

	private loadPlans(): void {
		this.frappeApiService.listAvailablePlans().subscribe({
			next: (plans) => {
				this.availablePlans.set(plans);
			},
			error: (err) => {
				this.snackBar.open('Failed to load Frappe plans', 'Close', {
					duration: 5000,
					panelClass: 'error-snackbar',
				});
			},
		});
	}

	private loadSiteStatus(verticalId: string): void {
		this.isLoadingStatus.set(true);
		this.frappeApiService.getFrappeSiteStatus(verticalId).subscribe({
			next: (status) => {
				this.currentSite.set(status.site || null);
				this.isLoadingStatus.set(false);
			},
			error: (err) => {
				this.isLoadingStatus.set(false);
			},
		});
	}

	onCreateClick(): void {
		if (!this.createForm.valid) {
			return;
		}

		const selectedPlan = this.selectedPlan();
		if (!selectedPlan) {
			return;
		}

		const dialogRef = this.dialog.open(FrappeSiteModalComponent, {
			width: '500px',
			data: {
				siteName: this.createForm.get('siteName')?.value,
				planName: selectedPlan.name,
				monthlyPrice: selectedPlan.monthlyPrice,
			},
		});

		dialogRef.afterClosed().subscribe((confirmed) => {
			if (confirmed) {
				this.createFrappeSite();
			}
		});
	}

	private createFrappeSite(): void {
		if (!this.createForm.valid) {
			return;
		}

		this.isCreating.set(true);
		const request: CreateFrappeSiteRequest = {
			siteName: this.createForm.get('siteName')?.value || '',
			planId: this.createForm.get('planId')?.value || 'basic',
		};

		this.frappeApiService.createFrappeSite(this.verticalId(), request).subscribe({
			next: (site) => {
				this.isCreating.set(false);
				this.currentSite.set(site);
				this.createForm.reset();
				this.snackBar.open('Frappe site created successfully!', 'Close', {
					duration: 5000,
					panelClass: 'success-snackbar',
				});
				this.siteCreated.emit(site);
			},
			error: (err) => {
				this.isCreating.set(false);
				const errorMessage = err?.message || 'Failed to create Frappe site';
				this.snackBar.open(errorMessage, 'Close', {
					duration: 5000,
					panelClass: 'error-snackbar',
				});
			},
		});
	}

	private slugifyName(name: string): string {
		return name
			.toLowerCase()
			.replace(/\s+/g, '-')
			.replace(/[^\w-]/g, '')
			.replace(/-+/g, '-')
			.substring(0, 50);
	}
}
