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
	inject,
	signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';
import {
	MAT_DIALOG_DATA,
	MatDialogModule,
	MatDialogRef,
} from '@angular/material/dialog';

export interface FrappeSiteModalData {
	readonly siteName: string;
	readonly planName: string;
	readonly monthlyPrice: number;
}

@Component({
	selector: 'forge-frappe-site-modal',
	standalone: true,
	imports: [
		CommonModule,
		MatButtonModule,
		MatIconModule,
		MatDividerModule,
		MatDialogModule,
	],
	template: `
		<div class="modal-container">
			<div class="modal-header">
				<h2 mat-dialog-title>Create Frappe Cloud Site</h2>
				<button mat-icon-button (click)="onCancel()" class="close-btn">
					<mat-icon>close</mat-icon>
				</button>
			</div>

			<mat-divider></mat-divider>

			<div mat-dialog-content class="modal-content">
				<div class="disclaimer-box">
					<div class="disclaimer-icon">
						<mat-icon>info</mat-icon>
					</div>
					<div class="disclaimer-text">
						<h3>Important Notice</h3>
						<p>
							Creating a Frappe Cloud site will incur charges to your account.
						</p>
						<div class="charge-summary">
							<div class="charge-item">
								<span class="charge-label">Site Name:</span>
								<span class="charge-value">{{ data.siteName }}</span>
							</div>
							<div class="charge-item">
								<span class="charge-label">Plan:</span>
								<span class="charge-value">{{ data.planName }}</span>
							</div>
							<div class="charge-item charge-total">
								<span class="charge-label">Monthly Cost:</span>
								<span class="charge-value">\${{ data.monthlyPrice }}</span>
							</div>
						</div>
						<p class="disclaimer-footer">
							This charge will be billed monthly to your Frappe Cloud account.
							You can cancel or modify the site at any time through the Frappe Cloud console.
						</p>
					</div>
				</div>
			</div>

			<mat-divider></mat-divider>

			<div mat-dialog-actions class="modal-actions">
				<button mat-button (click)="onCancel()">
					Cancel
				</button>
				<button
					mat-raised-button
					color="primary"
					(click)="onConfirm()"
					[disabled]="isConfirming()"
				>
					@if (isConfirming()) {
						<mat-spinner diameter="20" class="spinner"></mat-spinner>
					}
					{{ isConfirming() ? 'Creating...' : 'Yes, Create Site' }}
				</button>
			</div>
		</div>
	`,
	styles: [`
		.modal-container {
			display: flex;
			flex-direction: column;
			gap: 0;
			max-width: 500px;
		}

		.modal-header {
			display: flex;
			justify-content: space-between;
			align-items: center;
			padding: 20px;
		}

		.modal-header h2 {
			margin: 0;
			font-size: 20px;
			font-weight: 500;
		}

		.close-btn {
			margin-left: auto;
		}

		.modal-content {
			padding: 24px;
		}

		.disclaimer-box {
			display: flex;
			gap: 16px;
			background: #fef5e7;
			border-left: 4px solid #f39c12;
			padding: 16px;
			border-radius: 4px;
		}

		.disclaimer-icon {
			display: flex;
			justify-content: center;
			align-items: flex-start;
		}

		.disclaimer-icon mat-icon {
			color: #f39c12;
			font-size: 24px;
		}

		.disclaimer-text {
			flex: 1;
		}

		.disclaimer-text h3 {
			margin: 0 0 8px 0;
			font-size: 16px;
			font-weight: 500;
			color: #2c3e50;
		}

		.disclaimer-text > p:first-of-type {
			margin: 0 0 16px 0;
			color: #34495e;
			font-size: 14px;
		}

		.charge-summary {
			background: white;
			border: 1px solid #e0d5c8;
			border-radius: 4px;
			padding: 12px;
			margin-bottom: 16px;
		}

		.charge-item {
			display: flex;
			justify-content: space-between;
			align-items: center;
			padding: 8px 0;
			font-size: 14px;
		}

		.charge-item:not(:last-child) {
			border-bottom: 1px solid #ecf0f1;
		}

		.charge-label {
			font-weight: 500;
			color: #34495e;
		}

		.charge-value {
			color: #2c3e50;
		}

		.charge-total {
			margin-top: 4px;
			font-weight: 600;
		}

		.charge-total .charge-value {
			color: #e74c3c;
		}

		.disclaimer-footer {
			margin: 0;
			color: #7f8c8d;
			font-size: 12px;
		}

		.modal-actions {
			display: flex;
			justify-content: flex-end;
			gap: 8px;
			padding: 16px 20px;
		}

		.spinner {
			margin-right: 8px;
		}
	`],
	changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FrappeSiteModalComponent {
	readonly isConfirming = signal(false);

	readonly dialogRef = inject<MatDialogRef<FrappeSiteModalComponent>>(MatDialogRef);
	readonly data = inject<FrappeSiteModalData>(MAT_DIALOG_DATA);

	onCancel(): void {
		this.dialogRef.close(false);
	}

	onConfirm(): void {
		this.isConfirming.set(true);
		// Brief delay to show confirmation state
		setTimeout(() => {
			this.dialogRef.close(true);
		}, 300);
	}
}
