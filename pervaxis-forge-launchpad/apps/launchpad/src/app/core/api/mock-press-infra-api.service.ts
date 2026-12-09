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
import { Injectable } from '@angular/core';
import { Observable, of } from 'rxjs';
import { delay } from 'rxjs/operators';

import { PressInfraEnvironment, PressInfraStatus } from '../models/press-infra.model';
import { IPressInfraApiService } from './press-infra-api.service';

/** Mock data: dev is onboarded, stage and prod are not. */
@Injectable({
	providedIn: 'root',
})
export class MockPressInfraApiService implements IPressInfraApiService {
	getStatus(verticalSlug: string, environment: PressInfraEnvironment): Observable<PressInfraStatus> {
		const accountId = '123456789012';
		const region = 'us-east-1';
		const deployCommand =
			`.\\scripts\\deploy.ps1 -Profile <aws-profile> -AccountId ${accountId} -Domain ${verticalSlug} ` +
			`-Environment ${environment} -Owner <owner-email> -CostCenter <cost-center> -Region ${region}`;
		const usagePath = `/pervaxis/${verticalSlug}/${environment}/chat/usage-table`;

		const status: PressInfraStatus =
			environment === 'dev'
				? {
						domain: verticalSlug,
						environment,
						accountId,
						region,
						status: 'Onboarded',
						message: null,
						parameters: [{ name: usagePath, value: `${verticalSlug}-${environment}-usage` }],
						usageTableName: `${verticalSlug}-${environment}-usage`,
						deployCommand,
					}
				: {
						domain: verticalSlug,
						environment,
						accountId,
						region,
						status: 'NotOnboarded',
						message: `Press Infra is not deployed for ${verticalSlug} (${environment}): ${usagePath} was not found.`,
						parameters: [],
						usageTableName: null,
						deployCommand,
					};
		return of(status).pipe(delay(300));
	}
}
