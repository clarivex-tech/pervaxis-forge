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
import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, InjectionToken, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '@env/environment';
import {
	PressInfraEnvironment,
	PressInfraRun,
	PressInfraRunStarted,
	PressInfraStatus,
	StartPressInfraRunRequest,
} from '../models/press-infra.model';

export interface IPressInfraApiService {
	/** Read-only check of the Press Infra values published in the vertical's AWS account. */
	getStatus(verticalSlug: string, environment: PressInfraEnvironment): Observable<PressInfraStatus>;
	/** Starts a preview (plan) or deploy run in GitHub Actions. */
	startRun(verticalSlug: string, request: StartPressInfraRunRequest): Observable<PressInfraRunStarted>;
	/** Reads a run's state and, once finished, its result. */
	getRun(verticalSlug: string, runId: number): Observable<PressInfraRun>;
}

export const PRESS_INFRA_API_SERVICE = new InjectionToken<IPressInfraApiService>('PRESS_INFRA_API_SERVICE');

@Injectable({
	providedIn: 'root',
})
export class PressInfraApiService implements IPressInfraApiService {
	private readonly http = inject(HttpClient);

	getStatus(verticalSlug: string, pressInfraEnvironment: PressInfraEnvironment): Observable<PressInfraStatus> {
		return this.http.get<PressInfraStatus>(
			`${environment.apiBaseUrl}/verticals/${encodeURIComponent(verticalSlug)}/press-infra`,
			{ params: new HttpParams().set('environment', pressInfraEnvironment) },
		);
	}

	startRun(verticalSlug: string, request: StartPressInfraRunRequest): Observable<PressInfraRunStarted> {
		return this.http.post<PressInfraRunStarted>(
			`${environment.apiBaseUrl}/verticals/${encodeURIComponent(verticalSlug)}/press-infra/runs`,
			request,
		);
	}

	getRun(verticalSlug: string, runId: number): Observable<PressInfraRun> {
		return this.http.get<PressInfraRun>(
			`${environment.apiBaseUrl}/verticals/${encodeURIComponent(verticalSlug)}/press-infra/runs/${runId}`,
		);
	}
}
