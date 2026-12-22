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
import { InjectionToken } from '@angular/core';
import { environment } from '@env/environment';

/** Launchpad sign-in settings (#441). Public values: the hosted login address and the public app client. */
export interface AuthSettings {
	/** Hosted login base URL, for example https://<prefix>.auth.us-east-1.amazoncognito.com. Empty: sign-in is unavailable. */
	readonly cognitoDomain: string;
	/** Public app client (PKCE, no secret). Empty: sign-in is unavailable. */
	readonly clientId: string;
	/** Members may change Forge. The API enforces this; the Launchpad only admits them. */
	readonly adminGroup: string;
}

export const AUTH_SETTINGS = new InjectionToken<AuthSettings>('AUTH_SETTINGS', {
	providedIn: 'root',
	factory: () => environment.auth,
});

/** The Forge API base URL: the only destination that receives the access token. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
	providedIn: 'root',
	factory: () => environment.apiBaseUrl,
});

/** Mock mode (no real API): the Launchpad runs as a signed-in administrator and sends no token. */
export const AUTH_MOCK = new InjectionToken<boolean>('AUTH_MOCK', {
	providedIn: 'root',
	factory: () => environment.useMockApi,
});

/** Full-page navigation to the hosted login and logout pages. Replaced in tests. */
export const AUTH_REDIRECT = new InjectionToken<(url: string) => void>('AUTH_REDIRECT', {
	providedIn: 'root',
	factory: () => (url: string) => window.location.assign(url),
});

export interface AuthResponse {
	readonly ok: boolean;
	readonly status: number;
	json(): Promise<unknown>;
}

/** Cognito calls use fetch, not HttpClient, so the app's interceptors never see them. */
export type AuthFetch = (url: string, init: RequestInit) => Promise<AuthResponse>;

export const AUTH_FETCH = new InjectionToken<AuthFetch>('AUTH_FETCH', {
	providedIn: 'root',
	factory: () => (url: string, init: RequestInit) => globalThis.fetch(url, init),
});

export const AUTH_CRYPTO = new InjectionToken<Crypto>('AUTH_CRYPTO', {
	providedIn: 'root',
	factory: () => globalThis.crypto,
});
