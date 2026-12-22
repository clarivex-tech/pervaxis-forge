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
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '@core/auth/auth.config';
import { AuthService } from '@core/auth/auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
	let http: HttpClient;
	let controller: HttpTestingController;

	beforeEach(() => {
		TestBed.configureTestingModule({
			providers: [
				provideHttpClient(withInterceptors([authInterceptor])),
				provideHttpClientTesting(),
				{ provide: API_BASE_URL, useValue: 'https://api.example.com/api/v1' },
				{ provide: AuthService, useValue: { getAccessToken: () => Promise.resolve('access-1') } },
			],
		});
		http = TestBed.inject(HttpClient);
		controller = TestBed.inject(HttpTestingController);
	});

	afterEach(() => controller.verify());

	async function headerFor(url: string): Promise<string | null> {
		const response = firstValueFrom(http.get(url));
		// The token is read asynchronously before the request is sent.
		await Promise.resolve();
		await Promise.resolve();
		const request = controller.expectOne(url);
		const header = request.request.headers.get('Authorization');
		request.flush({});
		await response;
		return header;
	}

	it('sends the access token to the Forge API', async () => {
		await expect(headerFor('https://api.example.com/api/v1/verticals')).resolves.toBe('Bearer access-1');
	});

	it.each([
		'https://api.example.com.evil.test/api/v1/verticals',
		'https://elsewhere.example.com/data',
		'https://api.example.com/other',
	])('sends no token to %s', async (url) => {
		await expect(headerFor(url)).resolves.toBeNull();
	});

	it('never sends an API key', async () => {
		const response = firstValueFrom(http.get('https://api.example.com/api/v1/verticals'));
		await Promise.resolve();
		await Promise.resolve();
		const request = controller.expectOne('https://api.example.com/api/v1/verticals');
		expect(request.request.headers.has('X-Api-Key')).toBe(false);
		request.flush({});
		await response;
	});
});
