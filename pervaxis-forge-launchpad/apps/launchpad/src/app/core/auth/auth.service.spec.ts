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
import { TestBed } from '@angular/core/testing';
import { testCrypto } from '../../../testing/test-crypto';
import { AUTH_CRYPTO, AUTH_FETCH, AUTH_MOCK, AUTH_REDIRECT, AUTH_SETTINGS, AuthResponse, AuthSettings } from './auth.config';
import {
	AuthCallbackError,
	AuthService,
	LOGIN_TRANSACTION_KEY,
	REFRESH_TOKEN_KEY,
	sanitizeReturnUrl,
} from './auth.service';

const SETTINGS: AuthSettings = {
	cognitoDomain: 'https://forge-test.auth.us-east-1.amazoncognito.com/',
	clientId: 'test-client',
	adminGroup: 'forge-admins',
};

/** An unsigned test JWT: the Launchpad only reads claims; the API validates signatures. */
function jwt(claims: Record<string, unknown>): string {
	const encode = (value: unknown) =>
		btoa(JSON.stringify(value)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
	return `${encode({ alg: 'RS256' })}.${encode(claims)}.signature`;
}

function arg<T>(mock: jest.Mock, call: number, index = 0): T {
	const args = mock.mock.calls[call] as unknown[] | undefined;
	if (!args) {
		throw new Error(`The mock was not called ${call + 1} times.`);
	}
	return args[index] as T;
}

function tokenResponse(body: Record<string, unknown>, status = 200): AuthResponse {
	return { ok: status >= 200 && status < 300, status, json: () => Promise.resolve(body) };
}

describe('AuthService', () => {
	let redirect: jest.Mock<void, [string]>;
	let fetchFn: jest.Mock<Promise<AuthResponse>, [string, RequestInit]>;

	function create(settings: AuthSettings = SETTINGS): AuthService {
		TestBed.configureTestingModule({
			providers: [
				{ provide: AUTH_SETTINGS, useValue: settings },
				{ provide: AUTH_MOCK, useValue: false },
				{ provide: AUTH_REDIRECT, useValue: redirect },
				{ provide: AUTH_FETCH, useValue: fetchFn },
				{ provide: AUTH_CRYPTO, useValue: testCrypto() },
			],
		});
		return TestBed.inject(AuthService);
	}

	async function signIn(auth: AuthService, groups: string[]): Promise<string> {
		await auth.login('/verticals/acme');
		const authorize = new URL(arg<string>(redirect, 0));
		fetchFn.mockResolvedValueOnce(
			tokenResponse({
				access_token: jwt({ username: 'ana', 'cognito:groups': groups, token_use: 'access' }),
				refresh_token: 'refresh-1',
				token_type: 'Bearer',
				expires_in: 3600,
			})
		);
		const callback = `http://localhost/auth/callback?code=abc&state=${authorize.searchParams.get('state')}`;
		return auth.completeLogin(callback);
	}

	beforeEach(() => {
		sessionStorage.clear();
		localStorage.clear();
		redirect = jest.fn();
		fetchFn = jest.fn();
	});

	it('is unavailable without sign-in settings', async () => {
		const auth = create({ ...SETTINGS, cognitoDomain: '' });
		await auth.initialize();
		expect(auth.status()).toBe('unavailable');
		await expect(auth.login()).rejects.toThrow('not configured');
	});

	it('starts sign-in with the code flow, PKCE S256 and a random state', async () => {
		const auth = create();
		await auth.initialize();
		await auth.login('/verticals/acme');

		const url = new URL(arg<string>(redirect, 0));
		expect(url.origin + url.pathname).toBe('https://forge-test.auth.us-east-1.amazoncognito.com/oauth2/authorize');
		expect(url.searchParams.get('response_type')).toBe('code');
		expect(url.searchParams.get('client_id')).toBe('test-client');
		expect(url.searchParams.get('redirect_uri')).toBe('http://localhost/auth/callback');
		expect(url.searchParams.get('code_challenge_method')).toBe('S256');
		expect(url.searchParams.get('code_challenge')).toMatch(/^[A-Za-z0-9_-]{43}$/);
		expect(url.searchParams.get('state')).toMatch(/^[A-Za-z0-9_-]{43}$/);
		const stored = JSON.parse(sessionStorage.getItem(LOGIN_TRANSACTION_KEY) ?? '{}');
		expect(stored.state).toBe(url.searchParams.get('state'));
		expect(stored.codeVerifier).not.toBe(url.searchParams.get('code_challenge'));
	});

	it('signs in an administrator; keeps the access token in memory and the refresh token in this tab only', async () => {
		const auth = create();
		await auth.initialize();

		await expect(signIn(auth, ['forge-admins'])).resolves.toBe('/verticals/acme');

		expect(auth.isAuthenticated()).toBe(true);
		expect(auth.isAdmin()).toBe(true);
		expect(auth.username()).toBe('ana');
		const url = arg<string>(fetchFn, 0);
		const init = arg<RequestInit>(fetchFn, 0, 1);
		expect(url).toBe('https://forge-test.auth.us-east-1.amazoncognito.com/oauth2/token');
		const body = new URLSearchParams(init.body as string);
		expect(body.get('grant_type')).toBe('authorization_code');
		expect(body.get('code')).toBe('abc');
		expect(body.get('code_verifier')).toMatch(/^[A-Za-z0-9_-]{43}$/);
		expect(body.get('client_secret')).toBeNull();
		expect(sessionStorage.getItem(REFRESH_TOKEN_KEY)).toBe('refresh-1');
		expect(sessionStorage.getItem(LOGIN_TRANSACTION_KEY)).toBeNull();
		const stored = JSON.stringify({ ...sessionStorage }) + JSON.stringify({ ...localStorage });
		expect(stored).not.toContain(await auth.getAccessToken());
	});

	it('does not admit a user outside the admin group', async () => {
		const auth = create();
		await auth.initialize();
		await signIn(auth, ['readers']);
		expect(auth.isAuthenticated()).toBe(true);
		expect(auth.isAdmin()).toBe(false);
	});

	it('rejects a callback whose state does not match, without calling Cognito', async () => {
		const auth = create();
		await auth.initialize();
		await auth.login('/');

		await expect(auth.completeLogin('http://localhost/auth/callback?code=abc&state=forged')).rejects.toEqual(
			new AuthCallbackError('state_mismatch', 'The sign-in response does not belong to this sign-in.')
		);
		expect(fetchFn).not.toHaveBeenCalled();
		// The transaction is single use.
		await expect(auth.completeLogin('http://localhost/auth/callback?code=abc&state=forged')).rejects.toMatchObject({
			code: 'missing_transaction',
		});
	});

	it('restores a session from the refresh token after a reload', async () => {
		sessionStorage.setItem(REFRESH_TOKEN_KEY, 'refresh-1');
		fetchFn.mockResolvedValueOnce(
			tokenResponse({ access_token: jwt({ username: 'ana', 'cognito:groups': ['forge-admins'] }), token_type: 'Bearer', expires_in: 3600 })
		);
		const auth = create();
		await auth.initialize();

		expect(auth.isAdmin()).toBe(true);
		const body = new URLSearchParams(arg<RequestInit>(fetchFn, 0, 1).body as string);
		expect(body.get('grant_type')).toBe('refresh_token');
		expect(sessionStorage.getItem(REFRESH_TOKEN_KEY)).toBe('refresh-1');
	});

	it('ends the session when the refresh is refused', async () => {
		sessionStorage.setItem(REFRESH_TOKEN_KEY, 'revoked');
		fetchFn.mockResolvedValueOnce(tokenResponse({ error: 'invalid_grant' }, 400));
		const auth = create();
		await auth.initialize();

		expect(auth.status()).toBe('signed-out');
		expect(sessionStorage.getItem(REFRESH_TOKEN_KEY)).toBeNull();
	});

	it('signs out: clears the tab, revokes the refresh token and ends the Cognito session', async () => {
		const auth = create();
		await auth.initialize();
		await signIn(auth, ['forge-admins']);
		fetchFn.mockResolvedValueOnce(tokenResponse({}));

		await auth.logout();

		expect(auth.isAuthenticated()).toBe(false);
		expect(sessionStorage.getItem(REFRESH_TOKEN_KEY)).toBeNull();
		expect(arg<string>(fetchFn, 1)).toBe('https://forge-test.auth.us-east-1.amazoncognito.com/oauth2/revoke');
		const logout = new URL(arg<string>(redirect, 1));
		expect(logout.pathname).toBe('/logout');
		expect(logout.searchParams.get('logout_uri')).toBe('http://localhost/login');
	});

	it('only returns to app paths', () => {
		expect(sanitizeReturnUrl('/verticals/acme')).toBe('/verticals/acme');
		for (const unsafe of ['https://evil.test', '//evil.test', '/\\evil.test', 'javascript:alert(1)', '/auth/callback?x']) {
			expect(sanitizeReturnUrl(unsafe)).toBe('/');
		}
	});
});
