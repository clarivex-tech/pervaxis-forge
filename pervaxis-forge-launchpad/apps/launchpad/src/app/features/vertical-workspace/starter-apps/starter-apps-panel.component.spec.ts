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
import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { IStarterAppsApiService, STARTER_APPS_API_SERVICE } from '@core/api/starter-apps-api.service';
import {
	StarterAppsAction,
	StarterAppsNext,
	StarterAppsState,
	StarterAppsStatus,
} from '@core/models/starter-apps.model';
import {
	STARTER_APPS_NEXT_MS,
	STARTER_APPS_POLL_MS,
	StarterAppsPanelComponent,
	bffHealthUrl,
	isLaunchpadPath,
	starterActionLabel,
	starterStepIcon,
} from './starter-apps-panel.component';

function status(states: StarterAppsState[], extra: Partial<StarterAppsStatus> = {}): StarterAppsStatus {
	const keys = ['infrastructure', 'print:bff', 'deployment:bff', 'print:ui', 'deployment:ui'];
	const steps = keys.map((key, index) => ({
		key,
		kind: (key === 'infrastructure' ? 'infrastructure' : key.startsWith('print') ? 'print' : 'deployment') as
			'infrastructure' | 'print' | 'deployment',
		title: key,
		state: states[index] ?? 'notStarted',
		message: `${key} ${states[index] ?? 'notStarted'}`,
		links: [] as { label: string; url: string }[],
	}));
	const overall: StarterAppsState = steps.some((s) => s.state === 'blocked')
		? 'blocked'
		: steps.some((s) => s.state === 'failed')
			? 'failed'
			: steps.every((s) => s.state === 'done')
				? 'done'
				: steps.some((s) => s.state !== 'notStarted')
					? 'inProgress'
					: 'notStarted';
	return { verticalSlug: 'demo1', environment: 'dev', state: overall, steps, uiUrl: null, bffUrl: null, ...extra };
}

function next(action: StarterAppsAction, current: StarterAppsStatus, url: string | null = null): StarterAppsNext {
	return { action, stepKey: null, message: null, url, status: current };
}

describe('starter apps helpers', () => {
	it('labels the main button by state', () => {
		expect(starterActionLabel(null)).toBeNull();
		expect(starterActionLabel(status([]))).toBe('Launch starter apps');
		expect(starterActionLabel(status(['done', 'inProgress']))).toBe('Resume');
		expect(starterActionLabel(status(['done', 'failed']))).toBe('Try again');
		expect(starterActionLabel(status(['blocked']))).toBeNull();
		expect(starterActionLabel(status(['done', 'done', 'done', 'done', 'done']))).toBeNull();
	});

	it('maps icons, Launchpad paths and the BFF health URL', () => {
		expect(starterStepIcon('done')).toBe('check_circle');
		expect(starterStepIcon('blocked')).toBe('warning');
		expect(starterStepIcon('failed')).toBe('error');
		expect(isLaunchpadPath('/verticals/demo1/generate')).toBe(true);
		expect(isLaunchpadPath('https://github.com/run/1')).toBe(false);
		expect(isLaunchpadPath('//evil.example')).toBe(false);
		expect(bffHealthUrl('https://bff.example/')).toBe('https://bff.example/healthz');
	});
});

describe('StarterAppsPanelComponent', () => {
	let api: jest.Mocked<IStarterAppsApiService>;

	function create() {
		const fixture = TestBed.createComponent(StarterAppsPanelComponent);
		fixture.componentRef.setInput('slug', 'demo1');
		fixture.detectChanges();
		return { fixture, component: fixture.componentInstance, element: fixture.nativeElement as HTMLElement };
	}

	afterEach(() => jest.useRealTimers());

	beforeEach(() => {
		jest.useFakeTimers();
		api = { getStatus: jest.fn(), runNext: jest.fn() } as jest.Mocked<IStarterAppsApiService>;
		api.getStatus.mockReturnValue(of(status([])));
		TestBed.configureTestingModule({
			imports: [StarterAppsPanelComponent],
			providers: [provideNoopAnimations(), provideRouter([]), { provide: STARTER_APPS_API_SERVICE, useValue: api }],
		});
	});

	it('shows every step and the Launch button for a new vertical, without starting anything', () => {
		const { element } = create();

		expect(element.querySelectorAll('.step')).toHaveLength(5);
		expect(element.querySelector('.launch-btn')?.textContent).toContain('Launch starter apps');
		expect(api.runNext).not.toHaveBeenCalled();
	});

	it('drives the flow to complete, polling while runs are going, and shows the URLs', () => {
		const deployed = status(['done', 'done', 'done', 'done', 'done'], { uiUrl: 'https://ui.example', bffUrl: 'https://bff.example' });
		api.runNext
			.mockReturnValueOnce(of(next('startedPlan', status(['inProgress']))))
			.mockReturnValueOnce(of(next('waiting', status(['inProgress']))))
			.mockReturnValueOnce(of(next('generated', status(['done', 'done']))))
			.mockReturnValueOnce(of(next('complete', deployed)));
		const { fixture, component, element } = create();

		component.start();
		jest.advanceTimersByTime(0);
		expect(api.runNext).toHaveBeenCalledTimes(1);
		expect(component.running()).toBe(true);

		jest.advanceTimersByTime(STARTER_APPS_POLL_MS);
		expect(api.runNext).toHaveBeenCalledTimes(2);
		jest.advanceTimersByTime(STARTER_APPS_POLL_MS);
		expect(api.runNext).toHaveBeenCalledTimes(3);
		jest.advanceTimersByTime(STARTER_APPS_NEXT_MS);
		expect(api.runNext).toHaveBeenCalledTimes(4);

		expect(component.running()).toBe(false);
		fixture.detectChanges();
		const links = Array.from(element.querySelectorAll('.urls a')).map((a) => a.getAttribute('href'));
		expect(links).toEqual(['https://ui.example', 'https://bff.example/healthz']);
		expect(element.querySelector('.launch-btn')).toBeNull();
		expect(element.querySelector('.notice-success')).not.toBeNull();
		jest.advanceTimersByTime(STARTER_APPS_POLL_MS * 4);
		expect(api.runNext).toHaveBeenCalledTimes(4);
	});

	it('keeps polling after starting a deployment', () => {
		api.runNext
			.mockReturnValueOnce(of(next('startedDeployment', status(['done', 'done', 'inProgress', 'done', 'done']))))
			.mockReturnValueOnce(of(next('complete', status(['done', 'done', 'done', 'done', 'done']))));
		const { component } = create();

		component.start();
		jest.advanceTimersByTime(0);
		expect(component.running()).toBe(true);
		jest.advanceTimersByTime(STARTER_APPS_POLL_MS);

		expect(api.runNext).toHaveBeenCalledTimes(2);
		expect(component.status()?.state).toBe('done');
	});

	it('stops on data at risk and links to the Press Infra screen', () => {
		api.runNext.mockReturnValue(of(next('blocked', status(['blocked']), '/verticals/demo1/generate')));
		const { fixture, component, element } = create();

		component.start();
		jest.advanceTimersByTime(0);
		fixture.detectChanges();

		expect(component.running()).toBe(false);
		const link = element.querySelector('.notice-warning a');
		expect(link?.textContent).toContain('Open Press Infra');
		expect(link?.getAttribute('href')).toBe('/verticals/demo1/generate');
		jest.advanceTimersByTime(STARTER_APPS_POLL_MS * 4);
		expect(api.runNext).toHaveBeenCalledTimes(1);
	});

	it('offers Try again after a failure and resumes from there', () => {
		api.runNext
			.mockReturnValueOnce(of(next('failed', status(['done', 'failed']))))
			.mockReturnValueOnce(of(next('generated', status(['done', 'done']))))
			.mockReturnValueOnce(of(next('complete', status(['done', 'done', 'done', 'done', 'done']))));
		const { fixture, component, element } = create();

		component.start();
		jest.advanceTimersByTime(0);
		fixture.detectChanges();
		expect(element.querySelector('.launch-btn')?.textContent).toContain('Try again');

		(element.querySelector('.launch-btn') as HTMLButtonElement).click();
		jest.advanceTimersByTime(STARTER_APPS_NEXT_MS);

		expect(api.runNext).toHaveBeenCalledTimes(3);
		expect(component.status()?.state).toBe('done');
	});

	it('resumes on its own when the flow is already in progress (refresh or another browser)', () => {
		api.getStatus.mockReturnValue(of(status(['done', 'done', 'inProgress'])));
		api.runNext.mockReturnValue(of(next('waiting', status(['done', 'done', 'inProgress']))));
		const { component } = create();

		jest.advanceTimersByTime(0);

		expect(api.runNext).toHaveBeenCalledTimes(1);
		expect(component.running()).toBe(true);
	});

	it('shows the API message when the request is refused', () => {
		api.runNext.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 403, error: { detail: 'Approval required.' } })));
		const { fixture, component, element } = create();

		component.start();
		jest.advanceTimersByTime(0);
		fixture.detectChanges();

		expect(component.running()).toBe(false);
		expect(element.querySelector('.notice-error')?.textContent).toContain('Approval required.');
	});
});
