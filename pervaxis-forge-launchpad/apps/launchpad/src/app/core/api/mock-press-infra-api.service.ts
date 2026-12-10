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

import {
	PressInfraEnvironment,
	PressInfraRun,
	PressInfraRunResult,
	PressInfraRunStarted,
	PressInfraStatus,
	StartPressInfraRunRequest,
} from '../models/press-infra.model';
import { IPressInfraApiService } from './press-infra-api.service';

interface MockRun {
	started: PressInfraRunStarted;
	startedAt: number;
}

/** Mock data: dev is onboarded, stage and prod are not. Runs finish after about 6 seconds. */
@Injectable({
	providedIn: 'root',
})
export class MockPressInfraApiService implements IPressInfraApiService {
	private readonly runs = new Map<number, MockRun>();
	private readonly deployed = new Set<string>();
	private nextRunId = 1000;

	startRun(verticalSlug: string, request: StartPressInfraRunRequest): Observable<PressInfraRunStarted> {
		const runId = this.nextRunId++;
		const started: PressInfraRunStarted = {
			runId,
			requestId: `mock-${runId}-request`,
			mode: request.mode,
			environment: request.environment,
			runUrl: `https://github.com/clarivex-tech/pervaxis-forge/actions/runs/${runId}`,
		};
		this.runs.set(runId, { started, startedAt: Date.now() });
		if (request.mode === 'deploy') {
			setTimeout(() => this.deployed.add(`${verticalSlug}-${request.environment}`), 6000);
		}
		return of(started).pipe(delay(300));
	}

	getRun(verticalSlug: string, runId: number): Observable<PressInfraRun> {
		const run = this.runs.get(runId);
		if (!run) throw new Error(`Unknown mock run ${runId}`);
		const elapsed = Date.now() - run.startedAt;
		const completed = elapsed > 6000;
		const onboarded =
			run.started.environment === 'dev' || this.deployed.has(`${verticalSlug}-${run.started.environment}`);
		const result: PressInfraRunResult | null = !completed
			? null
			: run.started.mode === 'plan'
				? {
						status: 'planned',
						failedStage: null,
						summary: onboarded ? 'No changes.' : '2 to add, 0 to modify, 0 to replace, 0 to remove; no data at risk.',
						plan: {
							hasChanges: !onboarded,
							dataRisk: false,
							resources: onboarded
								? []
								: [
										{
											change: 'add',
											type: 'AWS::DynamoDB::Table',
											logicalId: 'UsageTable28300137',
											replacement: false,
											dataResource: true,
										},
										{
											change: 'add',
											type: 'AWS::SSM::Parameter',
											logicalId: 'UsageTableNameParameter0093BAD7',
											replacement: false,
											dataResource: false,
										},
									],
							summary: {
								add: onboarded ? 0 : 2,
								modify: 0,
								remove: 0,
								replace: 0,
							},
						},
						parameters: [],
					}
				: {
						status: 'deployed',
						failedStage: null,
						summary: '2 to add, 0 to modify, 0 to replace, 0 to remove; no data at risk.',
						plan: null,
						parameters: [`/pervaxis/${verticalSlug}/${run.started.environment}/chat/usage-table`],
					};
		return of<PressInfraRun>({
			runId,
			requestId: run.started.requestId,
			mode: run.started.mode,
			environment: run.started.environment,
			state: completed ? 'completed' : elapsed > 1500 ? 'in_progress' : 'queued',
			conclusion: completed ? 'success' : null,
			runUrl: run.started.runUrl,
			result,
		}).pipe(delay(200));
	}

	getStatus(verticalSlug: string, environment: PressInfraEnvironment): Observable<PressInfraStatus> {
		const accountId = '123456789012';
		const region = 'us-east-1';
		const deployCommand =
			`.\\scripts\\deploy.ps1 -Profile <aws-profile> -AccountId ${accountId} -Domain ${verticalSlug} ` +
			`-Environment ${environment} -Owner <owner-email> -CostCenter <cost-center> -Region ${region}`;
		const usagePath = `/pervaxis/${verticalSlug}/${environment}/chat/usage-table`;

		const status: PressInfraStatus =
			environment === 'dev' || this.deployed.has(`${verticalSlug}-${environment}`)
				? {
						domain: verticalSlug,
						environment,
						accountId,
						region,
						status: 'Onboarded',
						message: null,
						parameters: [
							{
								name: usagePath,
								value: `${verticalSlug}-${environment}-usage`,
							},
						],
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
