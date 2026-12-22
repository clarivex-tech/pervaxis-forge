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
import { HttpClient } from '@angular/common/http';
import { Injectable, InjectionToken, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '@env/environment';
import { StarterAppsNext, StarterAppsStatus } from '../models/starter-apps.model';

export interface IStarterAppsApiService {
	/** Where Launch Starter Apps stands; read-only. */
	getStatus(verticalSlug: string): Observable<StarterAppsStatus>;
	/** Starts the first step that is not done, and nothing else. Safe to repeat. */
	runNext(verticalSlug: string): Observable<StarterAppsNext>;
}

export const STARTER_APPS_API_SERVICE = new InjectionToken<IStarterAppsApiService>('STARTER_APPS_API_SERVICE');

@Injectable({
	providedIn: 'root',
})
export class StarterAppsApiService implements IStarterAppsApiService {
	private readonly http = inject(HttpClient);

	getStatus(verticalSlug: string): Observable<StarterAppsStatus> {
		return this.http.get<StarterAppsStatus>(
			`${environment.apiBaseUrl}/verticals/${encodeURIComponent(verticalSlug)}/starter-apps`,
		);
	}

	runNext(verticalSlug: string): Observable<StarterAppsNext> {
		return this.http.post<StarterAppsNext>(
			`${environment.apiBaseUrl}/verticals/${encodeURIComponent(verticalSlug)}/starter-apps/next`,
			{},
		);
	}
}
