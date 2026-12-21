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
import { HttpErrorResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, of, throwError } from 'rxjs';
import { delay } from 'rxjs/operators';
import { AwsAccountRequest, CreateAwsAccountRequest, StartAccountBootstrapRequest } from '../models/aws-account.model';
import { PressInfraRun, PressInfraRunStarted } from '../models/press-infra.model';
import { IAwsAccountApiService } from './aws-account-api.service';

/** Mock data: accounts are created after about 3 seconds and set up after about 4 more. The name "taken" is in use. */
@Injectable({
	providedIn: 'root',
})
export class MockAwsAccountApiService implements IAwsAccountApiService {
	private readonly requests = new Map<string, { request: AwsAccountRequest; startedAt: number }>();
	private readonly runs = new Map<number, { started: PressInfraRunStarted; startedAt: number }>();
	private nextId = 1000;

	createAccount(request: CreateAwsAccountRequest): Observable<AwsAccountRequest> {
		const accountName = `${request.verticalSlug}-${request.accountName}`;
		if (request.accountName === 'taken') {
			return throwError(() => new HttpErrorResponse({
				status: 409,
				error: { title: 'Account name in use', detail: `An AWS account named '${accountName}' already exists.` },
			}));
		}
		const created: AwsAccountRequest = {
			requestId: `car-mock${this.nextId++}abcd`,
			state: 'IN_PROGRESS',
			accountName,
			email: `mailbox+${accountName}@example.com`,
			accountId: null,
			failureReason: null,
		};
		this.requests.set(created.requestId, { request: created, startedAt: Date.now() });
		return of(created).pipe(delay(300));
	}

	getRequest(requestId: string): Observable<AwsAccountRequest> {
		const entry = this.requests.get(requestId);
		if (!entry) {
			return throwError(() => new HttpErrorResponse({ status: 404 }));
		}
		const done = Date.now() - entry.startedAt > 3000;
		return of<AwsAccountRequest>({
			...entry.request,
			email: null,
			state: done ? 'SUCCEEDED' : 'IN_PROGRESS',
			accountId: done ? '123456789012' : null,
		}).pipe(delay(200));
	}

	startBootstrap(_accountId: string, request: StartAccountBootstrapRequest): Observable<PressInfraRunStarted> {
		const runId = this.nextId++;
		const started: PressInfraRunStarted = {
			runId,
			requestId: `mock-${runId}-request`,
			mode: 'bootstrap',
			environment: request.environment,
			runUrl: `https://github.com/clarivex-tech/pervaxis-forge/actions/runs/${runId}`,
		};
		this.runs.set(runId, { started, startedAt: Date.now() });
		return of(started).pipe(delay(300));
	}

	getBootstrapRun(runId: number): Observable<PressInfraRun> {
		const entry = this.runs.get(runId);
		if (!entry) {
			return throwError(() => new HttpErrorResponse({ status: 404 }));
		}
		const elapsed = Date.now() - entry.startedAt;
		const completed = elapsed > 4000;
		return of<PressInfraRun>({
			runId,
			requestId: entry.started.requestId,
			mode: 'bootstrap',
			environment: entry.started.environment,
			state: completed ? 'completed' : elapsed > 1000 ? 'in_progress' : 'queued',
			conclusion: completed ? 'success' : null,
			runUrl: entry.started.runUrl,
			result: null,
		}).pipe(delay(200));
	}
}
