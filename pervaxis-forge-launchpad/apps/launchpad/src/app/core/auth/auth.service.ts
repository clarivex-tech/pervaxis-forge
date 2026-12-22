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
import { DOCUMENT } from '@angular/common';
import { Injectable, computed, inject, signal } from '@angular/core';
import { AUTH_CRYPTO, AUTH_FETCH, AUTH_MOCK, AUTH_REDIRECT, AUTH_SETTINGS } from './auth.config';
import { CognitoClient, TokenSet } from './cognito-client';
import { codeChallenge, randomToken } from './pkce';

export type AuthStatus = 'initializing' | 'signed-in' | 'signed-out' | 'unavailable';

/** Only the refresh token is stored, in this tab's sessionStorage. The access token stays in memory. */
export const REFRESH_TOKEN_KEY = 'forge.auth.refresh_token';
export const LOGIN_TRANSACTION_KEY = 'forge.auth.login_transaction';
const TRANSACTION_MAX_AGE_MS = 10 * 60_000;
const REFRESH_MARGIN_MS = 60_000;
const REVOKE_WAIT_MS = 2_000;

interface LoginTransaction {
	readonly state: string;
	readonly codeVerifier: string;
	readonly returnUrl: string;
	readonly createdAt: number;
}

interface Session {
	readonly accessToken: string;
	readonly expiresAt: number;
	readonly claims: Record<string, unknown>;
}

export class AuthCallbackError extends Error {
	constructor(
		readonly code: string,
		message: string
	) {
		super(message);
		this.name = 'AuthCallbackError';
	}
}

/**
 * Launchpad sign-in with Cognito (#441): authorization code with PKCE, public client. The Launchpad holds no API key;
 * it calls the Forge API with the signed-in user's access token, and the API decides what the user may do.
 * Groups are read from the access token only to admit administrators to the Launchpad.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
	private readonly settings = inject(AUTH_SETTINGS);
	private readonly mock = inject(AUTH_MOCK);
	private readonly redirect = inject(AUTH_REDIRECT);
	private readonly fetchFn = inject(AUTH_FETCH);
	private readonly crypto = inject(AUTH_CRYPTO);
	private readonly document = inject(DOCUMENT);

	private readonly session = signal<Session | null>(null);
	private readonly statusState = signal<AuthStatus>('initializing');
	private client: CognitoClient | null = null;
	private refreshInFlight: Promise<boolean> | null = null;
	private markReady: () => void = () => undefined;

	/** Resolves when startup (configuration check and session restore) has finished. */
	readonly ready: Promise<void> = new Promise<void>((resolve) => (this.markReady = resolve));
	readonly status = this.statusState.asReadonly();
	readonly isAuthenticated = computed(() => this.statusState() === 'signed-in');
	readonly username = computed(() => {
		const claims = this.session()?.claims ?? {};
		return readString(claims['username']) ?? readString(claims['sub']);
	});
	readonly groups = computed<readonly string[]>(() => readStringList(this.session()?.claims['cognito:groups']));
	readonly isAdmin = computed(() => this.groups().includes(this.settings.adminGroup));

	async initialize(): Promise<void> {
		try {
			if (this.mock) {
				this.session.set({
					accessToken: '',
					expiresAt: Number.MAX_SAFE_INTEGER,
					claims: { username: 'mock-admin', 'cognito:groups': [this.settings.adminGroup] },
				});
				this.statusState.set('signed-in');
				return;
			}
			if (!this.settings.cognitoDomain || !this.settings.clientId) {
				this.statusState.set('unavailable');
				return;
			}
			this.client = new CognitoClient(this.settings, this.fetchFn);
			if (this.readRefreshToken()) {
				await this.refreshShared();
			} else {
				this.statusState.set('signed-out');
			}
		} finally {
			this.markReady();
		}
	}

	/** Redirects to the hosted login page. returnUrl must be an app path; anything else becomes "/". */
	async login(returnUrl = '/'): Promise<void> {
		const client = this.client;
		if (!client) {
			throw new Error('Sign-in is not configured for this build.');
		}
		const transaction: LoginTransaction = {
			state: randomToken(this.crypto),
			codeVerifier: randomToken(this.crypto),
			returnUrl: sanitizeReturnUrl(returnUrl),
			createdAt: Date.now(),
		};
		const challenge = await codeChallenge(this.crypto, transaction.codeVerifier);
		sessionStorage.setItem(LOGIN_TRANSACTION_KEY, JSON.stringify(transaction));
		this.redirect(client.authorizeUrl(this.redirectUri(), transaction.state, challenge));
	}

	/**
	 * Completes sign-in on /auth/callback. The stored transaction is removed before anything is checked, so a callback
	 * URL works once. Returns the app path to continue to.
	 */
	async completeLogin(callbackUrl: string): Promise<string> {
		const transaction = this.takeTransaction();
		const client = this.client;
		if (!client) {
			throw new AuthCallbackError('unavailable', 'Sign-in is not configured for this build.');
		}
		if (!transaction) {
			throw new AuthCallbackError('missing_transaction', 'No sign-in is in progress in this tab.');
		}
		if (Date.now() - transaction.createdAt > TRANSACTION_MAX_AGE_MS) {
			throw new AuthCallbackError('expired_transaction', 'The sign-in took too long.');
		}
		const parameters = new URL(callbackUrl).searchParams;
		if (parameters.get('error')) {
			throw new AuthCallbackError('provider_error', 'Cognito did not complete the sign-in.');
		}
		if (parameters.get('state') !== transaction.state) {
			throw new AuthCallbackError('state_mismatch', 'The sign-in response does not belong to this sign-in.');
		}
		const code = parameters.get('code');
		if (!code) {
			throw new AuthCallbackError('missing_code', 'The sign-in response has no code.');
		}
		let tokens: TokenSet;
		try {
			tokens = await client.exchangeCode(code, transaction.codeVerifier, this.redirectUri());
		} catch {
			throw new AuthCallbackError('token_exchange_failed', 'Cognito did not accept the sign-in code.');
		}
		this.apply(tokens);
		return transaction.returnUrl;
	}

	/** An access token for the API, refreshed shortly before it expires. Null when there is no session. */
	async getAccessToken(): Promise<string | null> {
		if (this.mock) {
			return null;
		}
		const session = this.session();
		if (session && Date.now() < session.expiresAt - REFRESH_MARGIN_MS) {
			return session.accessToken;
		}
		if (!this.readRefreshToken()) {
			return session && Date.now() < session.expiresAt ? session.accessToken : null;
		}
		return (await this.refreshShared()) ? (this.session()?.accessToken ?? null) : null;
	}

	/** True when there is a usable session. For guards. */
	async ensureSession(): Promise<boolean> {
		await this.ready;
		return this.mock ? this.isAuthenticated() : (await this.getAccessToken()) !== null;
	}

	/** Signs out: clears this tab at once, revokes the refresh token (bounded wait), then ends the Cognito session. */
	async logout(): Promise<void> {
		const refreshToken = this.readRefreshToken();
		this.endSession();
		const client = this.client;
		if (!client) {
			return;
		}
		if (refreshToken) {
			await Promise.race([
				client.revoke(refreshToken).catch(() => undefined),
				new Promise((resolve) => setTimeout(resolve, REVOKE_WAIT_MS)),
			]);
		}
		this.redirect(client.logoutUrl(`${this.document.location.origin}/login`));
	}

	/** One refresh at a time: concurrent callers share it. */
	private refreshShared(): Promise<boolean> {
		if (!this.refreshInFlight) {
			this.refreshInFlight = this.runRefresh().finally(() => (this.refreshInFlight = null));
		}
		return this.refreshInFlight;
	}

	private async runRefresh(): Promise<boolean> {
		const refreshToken = this.readRefreshToken();
		if (!this.client || !refreshToken) {
			this.endSession();
			return false;
		}
		try {
			const tokens = await this.client.refresh(refreshToken);
			// A sign-out during the request wins.
			if (this.readRefreshToken() !== refreshToken) {
				return false;
			}
			this.apply(tokens);
			return true;
		} catch {
			this.endSession();
			return false;
		}
	}

	private apply(tokens: TokenSet): void {
		if (tokens.refreshToken) {
			sessionStorage.setItem(REFRESH_TOKEN_KEY, tokens.refreshToken);
		}
		this.session.set({
			accessToken: tokens.accessToken,
			expiresAt: Date.now() + tokens.expiresIn * 1000,
			claims: readClaims(tokens.accessToken),
		});
		this.statusState.set('signed-in');
	}

	private endSession(): void {
		sessionStorage.removeItem(REFRESH_TOKEN_KEY);
		sessionStorage.removeItem(LOGIN_TRANSACTION_KEY);
		this.session.set(null);
		if (this.statusState() !== 'unavailable') {
			this.statusState.set('signed-out');
		}
	}

	private takeTransaction(): LoginTransaction | null {
		const raw = sessionStorage.getItem(LOGIN_TRANSACTION_KEY);
		sessionStorage.removeItem(LOGIN_TRANSACTION_KEY);
		if (!raw) {
			return null;
		}
		try {
			const value = JSON.parse(raw) as Partial<LoginTransaction>;
			return typeof value.state === 'string' &&
				typeof value.codeVerifier === 'string' &&
				typeof value.returnUrl === 'string' &&
				typeof value.createdAt === 'number'
				? (value as LoginTransaction)
				: null;
		} catch {
			return null;
		}
	}

	private readRefreshToken(): string | null {
		return sessionStorage.getItem(REFRESH_TOKEN_KEY);
	}

	private redirectUri(): string {
		return `${this.document.location.origin}/auth/callback`;
	}
}

/** Keeps redirects inside the Launchpad: only paths like "/verticals/x" are allowed. */
export function sanitizeReturnUrl(value: string): string {
	if (!value.startsWith('/') || value.startsWith('//') || value.startsWith('/\\')) {
		return '/';
	}
	return value.startsWith('/login') || value.startsWith('/auth/callback') ? '/' : value;
}

/** Reads a JWT's payload for display and the admin check only. The API validates the token. */
export function readClaims(token: string): Record<string, unknown> {
	const payload = token.split('.')[1];
	if (!payload) {
		return {};
	}
	try {
		const base64 = payload.replace(/-/g, '+').replace(/_/g, '/');
		const json = atob(base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '='));
		const value: unknown = JSON.parse(json);
		return value && typeof value === 'object' ? (value as Record<string, unknown>) : {};
	} catch {
		return {};
	}
}

function readString(value: unknown): string | null {
	return typeof value === 'string' && value.length > 0 ? value : null;
}

function readStringList(value: unknown): readonly string[] {
	return Array.isArray(value) ? value.filter((item): item is string => typeof item === 'string') : [];
}
