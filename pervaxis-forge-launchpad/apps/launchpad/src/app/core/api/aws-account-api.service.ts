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
import { AwsAccountRequest, CreateAwsAccountRequest, StartAccountBootstrapRequest } from '../models/aws-account.model';
import { PressInfraRun, PressInfraRunStarted } from '../models/press-infra.model';

export interface IAwsAccountApiService {
	/** Starts creating the vertical's AWS account in the Organization. */
	createAccount(request: CreateAwsAccountRequest): Observable<AwsAccountRequest>;
	/** Reads a creation request; the account ID is set once it succeeds. */
	getRequest(requestId: string): Observable<AwsAccountRequest>;
	/** Moves the new account into the forge-verticals OU and starts its one-time setup. */
	startBootstrap(accountId: string, request: StartAccountBootstrapRequest): Observable<PressInfraRunStarted>;
	/** Reads a setup run. */
	getBootstrapRun(runId: number): Observable<PressInfraRun>;
}

export const AWS_ACCOUNT_API_SERVICE = new InjectionToken<IAwsAccountApiService>('AWS_ACCOUNT_API_SERVICE');

@Injectable({
	providedIn: 'root',
})
export class AwsAccountApiService implements IAwsAccountApiService {
	private readonly http = inject(HttpClient);

	createAccount(request: CreateAwsAccountRequest): Observable<AwsAccountRequest> {
		return this.http.post<AwsAccountRequest>(`${environment.apiBaseUrl}/aws-accounts`, request);
	}

	getRequest(requestId: string): Observable<AwsAccountRequest> {
		return this.http.get<AwsAccountRequest>(
			`${environment.apiBaseUrl}/aws-accounts/requests/${encodeURIComponent(requestId)}`,
		);
	}

	startBootstrap(accountId: string, request: StartAccountBootstrapRequest): Observable<PressInfraRunStarted> {
		return this.http.post<PressInfraRunStarted>(
			`${environment.apiBaseUrl}/aws-accounts/${encodeURIComponent(accountId)}/bootstrap`,
			request,
		);
	}

	getBootstrapRun(runId: number): Observable<PressInfraRun> {
		return this.http.get<PressInfraRun>(`${environment.apiBaseUrl}/aws-accounts/bootstrap-runs/${runId}`);
	}
}
