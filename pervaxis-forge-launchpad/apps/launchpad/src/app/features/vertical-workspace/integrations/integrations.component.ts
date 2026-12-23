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
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';

import { FrappeSiteResponse } from '@core/models/frappe.model';
import { FrappeCloudFormComponent } from './frappe-cloud-form.component';

@Component({
	selector: 'forge-integrations',
	standalone: true,
	imports: [
		CommonModule,
		MatIconModule,
		MatDividerModule,
		FrappeCloudFormComponent,
	],
	template: `
		<div class="integrations-container">
			<div class="integrations-header">
				<h2>Integrations</h2>
				<p class="header-description">
					Connect third-party services and platforms to your vertical
				</p>
			</div>

			<div class="integrations-content">
				<!-- Frappe Cloud Section -->
				<forge-frappe-cloud-form
					[verticalId]="verticalId()"
					[verticalName]="verticalName()"
					(siteCreated)="onFrappeSiteCreated($event)"
				></forge-frappe-cloud-form>
			</div>
		</div>
	`,
	styles: [`
		.integrations-container {
			display: flex;
			flex-direction: column;
			gap: 24px;
		}

		.integrations-header {
			padding: 0 24px;
		}

		.integrations-header h2 {
			margin: 0 0 8px 0;
			font-size: 24px;
			font-weight: 500;
		}

		.header-description {
			margin: 0;
			color: #7f8c8d;
			font-size: 14px;
		}

		.integrations-content {
			display: flex;
			flex-direction: column;
			gap: 24px;
		}
	`],
	changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IntegrationsComponent {
	readonly verticalId = input.required<string>();
	readonly verticalName = input.required<string>();
	readonly siteCreated = output<FrappeSiteResponse>();

	onFrappeSiteCreated(site: FrappeSiteResponse): void {
		this.siteCreated.emit(site);
	}
}
