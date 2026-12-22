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
	StarterAppsAction,
	StarterAppsNext,
	StarterAppsState,
	StarterAppsStatus,
	StarterAppsStep,
} from '../models/starter-apps.model';
import { IStarterAppsApiService } from './starter-apps-api.service';

/** Each step takes about 3 seconds per vertical; the flow then completes with mock URLs. */
@Injectable({
	providedIn: 'root',
})
export class MockStarterAppsApiService implements IStarterAppsApiService {
	private readonly progress = new Map<string, { step: number; since: number }>();
	private static readonly StepMs = 3000;

	getStatus(verticalSlug: string): Observable<StarterAppsStatus> {
		return of(this.status(verticalSlug)).pipe(delay(200));
	}

	runNext(verticalSlug: string): Observable<StarterAppsNext> {
		const current = this.progress.get(verticalSlug);
		let action: StarterAppsAction;
		if (!current) {
			this.progress.set(verticalSlug, { step: 0, since: Date.now() });
			action = 'startedPlan';
		} else if (current.step >= 5) {
			action = 'complete';
		} else if (Date.now() - current.since < MockStarterAppsApiService.StepMs) {
			action = 'waiting';
		} else {
			this.progress.set(verticalSlug, { step: current.step + 1, since: Date.now() });
			action = current.step + 1 >= 5 ? 'complete' : current.step + 1 === 1 || current.step + 1 === 3 ? 'generated' : 'waiting';
		}
		const status = this.status(verticalSlug);
		const pending = status.steps.find((step) => step.state !== 'done') ?? null;
		return of<StarterAppsNext>({
			action,
			stepKey: pending?.key ?? null,
			message: pending?.message ?? 'The starter apps are deployed.',
			url: null,
			status,
		}).pipe(delay(300));
	}

	private status(verticalSlug: string): StarterAppsStatus {
		const reached = this.progress.get(verticalSlug)?.step ?? -1;
		const definitions: Array<Omit<StarterAppsStep, 'state' | 'message' | 'links'>> = [
			{ key: 'infrastructure', kind: 'infrastructure', title: 'Infrastructure (Press Infra, dev)' },
			{ key: 'print:bff', kind: 'print', title: 'BFF (REST API)' },
			{ key: 'deployment:bff', kind: 'deployment', title: 'Deploy BFF (REST API)' },
			{ key: 'print:ui', kind: 'print', title: 'UI (Angular)' },
			{ key: 'deployment:ui', kind: 'deployment', title: 'Deploy UI (Angular)' },
		];
		const steps = definitions.map((definition, index): StarterAppsStep => {
			const state: StarterAppsState = index < reached ? 'done' : index === reached ? 'inProgress' : 'notStarted';
			return {
				...definition,
				state: reached >= 5 ? 'done' : state,
				message: state === 'inProgress' ? 'Running…' : null,
				links: [],
			};
		});
		const done = steps.every((step) => step.state === 'done');
		return {
			verticalSlug,
			environment: 'dev',
			state: done ? 'done' : reached < 0 ? 'notStarted' : 'inProgress',
			steps,
			uiUrl: done ? `https://${verticalSlug}.example.cloudfront.net` : null,
			bffUrl: done ? `https://${verticalSlug}-bff.example.lambda-url.us-east-1.on.aws` : null,
		};
	}
}
