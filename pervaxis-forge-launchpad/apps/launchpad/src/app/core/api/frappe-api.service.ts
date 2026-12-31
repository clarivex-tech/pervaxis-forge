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
	HttpClient,
	HttpErrorResponse,
} from '@angular/common/http';
import {
	inject,
	InjectionToken,
	Injectable,
} from '@angular/core';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';

import {
	CreateFrappeSiteRequest,
	FrappeCloudPlan,
	FrappeSiteIntegrationStatus,
	FrappeSiteResponse,
} from '@core/models/frappe.model';
import { environment } from '@env/environment';

export const FRAPPE_API_SERVICE = new InjectionToken<FrappeApiService>('FrappeApiService');

@Injectable({
	providedIn: 'root',
	useFactory: () => {
		return environment.useMockApi
			? inject(MockFrappeApiService)
			: inject(FrappeApiService);
	},
})
export class FrappeApiService {
	private readonly http = inject(HttpClient);
	private readonly apiBaseUrl = environment.apiBaseUrl;

	createFrappeSite(
		verticalId: string,
		request: CreateFrappeSiteRequest,
	): Observable<FrappeSiteResponse> {
		return this.http
			.post<FrappeSiteResponse>(
				`${this.apiBaseUrl}/api/v1/verticals/${verticalId}/frappe-site`,
				request,
			)
			.pipe(
				catchError((err) => this.handleError(err)),
			);
	}

	getFrappeSiteStatus(verticalId: string): Observable<FrappeSiteIntegrationStatus> {
		return this.http
			.get<FrappeSiteIntegrationStatus>(
				`${this.apiBaseUrl}/api/v1/verticals/${verticalId}/frappe-site/status`,
			)
			.pipe(
				catchError((err) => this.handleError(err)),
			);
	}

	listAvailablePlans(): Observable<FrappeCloudPlan[]> {
		return this.http
			.get<FrappeCloudPlan[]>(
				`${this.apiBaseUrl}/api/v1/frappe/plans`,
			)
			.pipe(
				catchError((err) => this.handleError(err)),
			);
	}

	private handleError(error: HttpErrorResponse): Observable<never> {
		let errorMessage = 'An error occurred while processing your request.';

		if (error.error instanceof ErrorEvent) {
			// Client-side error
			errorMessage = error.error.message || errorMessage;
		} else {
			// Server-side error
			if (error.status === 400) {
				errorMessage = error.error?.message || 'Invalid input provided.';
			} else if (error.status === 404) {
				errorMessage = 'Resource not found.';
			} else if (error.status === 409) {
				errorMessage = error.error?.message || 'Site name already exists.';
			} else if (error.status >= 500) {
				errorMessage = 'Server error occurred. Please try again later.';
			}
		}

		return throwError(() => ({
			status: error.status,
			message: errorMessage,
		}));
	}
}

@Injectable({
	providedIn: 'root',
})
export class MockFrappeApiService implements Pick<FrappeApiService, keyof FrappeApiService> {
	private mockSites = new Map<string, FrappeSiteResponse>();
	private mockPlans: FrappeCloudPlan[] = [
		{
			id: 'basic',
			name: 'Basic',
			description: 'Perfect for getting started',
			monthlyPrice: 10,
			storageGb: 10,
			usersLimit: 5,
		},
		{
			id: 'professional',
			name: 'Professional',
			description: 'For growing teams',
			monthlyPrice: 50,
			storageGb: 100,
			usersLimit: 50,
		},
		{
			id: 'enterprise',
			name: 'Enterprise',
			description: 'For large scale operations',
			monthlyPrice: 200,
			storageGb: 1000,
			usersLimit: 500,
		},
	];

	createFrappeSite(
		verticalId: string,
		request: CreateFrappeSiteRequest,
	): Observable<FrappeSiteResponse> {
		const plan = this.mockPlans.find((p) => p.id === request.planId);
		if (!plan) {
			return throwError(() => ({
				status: 400,
				message: 'Invalid plan ID provided.',
			}));
		}

		const site: FrappeSiteResponse = {
			id: `site-${Date.now()}`,
			siteName: request.siteName,
			siteUrl: `https://${request.siteName}.frappe.cloud`,
			planId: request.planId,
			planName: plan.name,
			monthlyPrice: plan.monthlyPrice,
			status: 'active',
			createdAt: new Date().toISOString(),
			createdBy: 'admin@clarivex.com',
		};

		this.mockSites.set(verticalId, site);
		return new Observable((observer) => {
			setTimeout(() => {
				observer.next(site);
				observer.complete();
			}, 500);
		});
	}

	getFrappeSiteStatus(verticalId: string): Observable<FrappeSiteIntegrationStatus> {
		const site = this.mockSites.get(verticalId);
		const status: FrappeSiteIntegrationStatus = {
			isConnected: !!site,
			site: site || undefined,
			lastSyncAt: site ? new Date().toISOString() : undefined,
		};

		return new Observable((observer) => {
			setTimeout(() => {
				observer.next(status);
				observer.complete();
			}, 300);
		});
	}

	listAvailablePlans(): Observable<FrappeCloudPlan[]> {
		return new Observable((observer) => {
			setTimeout(() => {
				observer.next(this.mockPlans);
				observer.complete();
			}, 300);
		});
	}
}
