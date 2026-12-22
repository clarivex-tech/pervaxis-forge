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
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { forgeAuthGuard } from './auth.guard';
import { AuthService, AuthStatus } from './auth.service';

describe('forgeAuthGuard', () => {
	function run(session: boolean, admin: boolean, status: AuthStatus = 'signed-in') {
		const login = jest.fn(() => Promise.resolve());
		TestBed.configureTestingModule({
			providers: [
				provideRouter([]),
				{
					provide: AuthService,
					useValue: {
						ensureSession: () => Promise.resolve(session),
						isAdmin: signal(admin),
						status: signal(status),
						login,
					},
				},
			],
		});
		const result = TestBed.runInInjectionContext(() =>
			forgeAuthGuard({} as ActivatedRouteSnapshot, { url: '/verticals/acme' } as RouterStateSnapshot)
		) as Promise<boolean | UrlTree>;
		return { result, login, router: TestBed.inject(Router) };
	}

	it('admits a signed-in administrator', async () => {
		await expect(run(true, true).result).resolves.toBe(true);
	});

	it('sends a signed-in non-administrator to the access denied page', async () => {
		const { result, router } = run(true, false);
		expect(router.serializeUrl((await result) as UrlTree)).toBe('/unauthorized');
	});

	it('starts sign-in when there is no session, returning to the requested page', async () => {
		const { result, login } = run(false, false, 'signed-out');
		await expect(result).resolves.toBe(false);
		expect(login).toHaveBeenCalledWith('/verticals/acme');
	});

	it('shows the sign-in page when sign-in is not configured', async () => {
		const { result, login, router } = run(false, false, 'unavailable');
		expect(router.serializeUrl((await result) as UrlTree)).toBe('/login');
		expect(login).not.toHaveBeenCalled();
	});
});
