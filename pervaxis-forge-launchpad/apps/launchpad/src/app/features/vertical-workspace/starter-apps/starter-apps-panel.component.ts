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
import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { Subscription, timer } from 'rxjs';
import { switchMap } from 'rxjs/operators';
import { IStarterAppsApiService, STARTER_APPS_API_SERVICE } from '../../../core/api/starter-apps-api.service';
import { StarterAppsNext, StarterAppsState, StarterAppsStatus } from '../../../core/models/starter-apps.model';

/** How long to wait before asking again while a Press Infra run or a deployment is running. */
export const STARTER_APPS_POLL_MS = 15000;
/** A print was just pushed: the next step can start right away. */
export const STARTER_APPS_NEXT_MS = 1000;

/** The icon for a step state; in progress shows a spinner instead. */
export function starterStepIcon(state: StarterAppsState): string {
	switch (state) {
		case 'done':
			return 'check_circle';
		case 'failed':
			return 'error';
		case 'blocked':
			return 'warning';
		default:
			return 'radio_button_unchecked';
	}
}

/** The main button: Launch for a new vertical, Resume part-way, Try again after a failure, none when done or blocked. */
export function starterActionLabel(status: StarterAppsStatus | null): string | null {
	if (!status || status.state === 'done' || status.state === 'blocked') {
		return null;
	}
	if (status.state === 'failed') {
		return 'Try again';
	}
	return status.steps.some((step) => step.state !== 'notStarted') ? 'Resume' : 'Launch starter apps';
}

/** The REST BFF print's anonymous health endpoint (MapHealthChecks("/health") in its ForgeHost). */
export function bffHealthUrl(bffUrl: string): string {
	return `${bffUrl.replace(/\/+$/, '')}/health`;
}

/** Launchpad paths (for example the Press Infra screen) open in the app; everything else is an external link. */
export function isLaunchpadPath(url: string | null | undefined): url is string {
	return !!url && url.startsWith('/') && !url.startsWith('//');
}

@Component({
	selector: 'forge-starter-apps-panel',
	standalone: true,
	imports: [RouterLink, MatButtonModule, MatIconModule, MatProgressSpinnerModule],
	templateUrl: './starter-apps-panel.component.html',
	styleUrls: ['./starter-apps-panel.component.scss'],
	changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StarterAppsPanelComponent implements OnInit {
	readonly slug = input.required<string>();

	private readonly api = inject(STARTER_APPS_API_SERVICE) as IStarterAppsApiService;
	private readonly destroyRef = inject(DestroyRef);
	private driving: Subscription | null = null;

	readonly status = signal<StarterAppsStatus | null>(null);
	readonly loading = signal(true);
	/** True while this page is driving the flow (calling next and waiting). */
	readonly running = signal(false);
	readonly last = signal<StarterAppsNext | null>(null);
	readonly error = signal<string | null>(null);

	readonly actionLabel = computed(() => starterActionLabel(this.status()));
	readonly done = computed(() => this.status()?.state === 'done');
	readonly blockedStep = computed(() => this.status()?.steps.find((step) => step.state === 'blocked') ?? null);
	/** Where a blocked infrastructure step is reviewed: the Press Infra screen. */
	readonly pressInfraPath = computed(() => {
		const blocked = this.blockedStep();
		if (blocked?.kind !== 'infrastructure') {
			return null;
		}
		const url = this.last()?.url;
		return isLaunchpadPath(url) ? url : `/verticals/${this.slug()}/generate`;
	});

	readonly stepIcon = starterStepIcon;
	readonly bffHealthUrl = bffHealthUrl;
	readonly isLaunchpadPath = isLaunchpadPath;

	ngOnInit(): void {
		this.api
			.getStatus(this.slug())
			.pipe(takeUntilDestroyed(this.destroyRef))
			.subscribe({
				next: (status) => {
					this.status.set(status);
					this.loading.set(false);
					// Started earlier, here or in another browser: keep it going.
					if (status.state === 'inProgress') {
						this.start();
					}
				},
				error: (error: unknown) => {
					this.loading.set(false);
					this.error.set(errorMessage(error, 'Could not read the starter apps status.'));
				},
			});
	}

	start(): void {
		if (this.running()) {
			return;
		}
		this.error.set(null);
		this.running.set(true);
		this.step(0);
	}

	private step(delayMs: number): void {
		this.driving?.unsubscribe();
		this.driving = timer(delayMs)
			.pipe(
				switchMap(() => this.api.runNext(this.slug())),
				takeUntilDestroyed(this.destroyRef),
			)
			.subscribe({
				next: (next) => {
					this.status.set(next.status);
					this.last.set(next);
					switch (next.action) {
						case 'generated':
							this.step(STARTER_APPS_NEXT_MS);
							break;
						case 'startedPlan':
						case 'startedDeploy':
						case 'startedDeployment':
						case 'waiting':
							this.step(STARTER_APPS_POLL_MS);
							break;
						default:
							// blocked, failed or complete: a person decides what happens next.
							this.running.set(false);
					}
				},
				error: (error: unknown) => {
					this.running.set(false);
					this.error.set(errorMessage(error, 'The request failed. Try again.'));
				},
			});
	}
}

function errorMessage(error: unknown, fallback: string): string {
	if (error instanceof HttpErrorResponse) {
		const body = error.error as { detail?: string; title?: string } | null;
		if (error.status === 403) {
			return body?.detail ?? 'You need the deploy and push permissions (and an approval for agents) to launch the starter apps.';
		}
		return body?.detail ?? body?.title ?? fallback;
	}
	return fallback;
}
