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
import { AuthFetch, AuthSettings } from './auth.config';

export const SIGN_IN_SCOPES = ['openid', 'email', 'profile'] as const;
const REQUEST_TIMEOUT_MS = 10_000;
/** Used when the token response has no expires_in. */
const FALLBACK_LIFETIME_SECONDS = 300;

export interface TokenSet {
	readonly accessToken: string;
	/** Null on refresh: Cognito returns a new refresh token only at sign-in. */
	readonly refreshToken: string | null;
	readonly expiresIn: number;
}

/**
 * Cognito hosted login for a public client: authorization code with PKCE (S256), no client secret.
 * Access tokens are not validated here; the Forge API validates every one it receives.
 */
export class CognitoClient {
	private readonly domain: string;

	constructor(
		private readonly settings: AuthSettings,
		private readonly fetchFn: AuthFetch
	) {
		this.domain = settings.cognitoDomain.replace(/\/+$/, '');
	}

	authorizeUrl(redirectUri: string, state: string, challenge: string): string {
		const url = new URL(`${this.domain}/oauth2/authorize`);
		url.searchParams.set('client_id', this.settings.clientId);
		url.searchParams.set('response_type', 'code');
		url.searchParams.set('redirect_uri', redirectUri);
		url.searchParams.set('scope', SIGN_IN_SCOPES.join(' '));
		url.searchParams.set('state', state);
		url.searchParams.set('code_challenge', challenge);
		url.searchParams.set('code_challenge_method', 'S256');
		return url.href;
	}

	exchangeCode(code: string, codeVerifier: string, redirectUri: string): Promise<TokenSet> {
		return this.token({
			grant_type: 'authorization_code',
			client_id: this.settings.clientId,
			code,
			code_verifier: codeVerifier,
			redirect_uri: redirectUri,
		});
	}

	refresh(refreshToken: string): Promise<TokenSet> {
		return this.token({
			grant_type: 'refresh_token',
			client_id: this.settings.clientId,
			refresh_token: refreshToken,
		});
	}

	/** Revokes the refresh token and the access tokens issued from it. keepalive survives the logout navigation. */
	async revoke(refreshToken: string): Promise<void> {
		await this.fetchFn(`${this.domain}/oauth2/revoke`, {
			method: 'POST',
			headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
			body: new URLSearchParams({ token: refreshToken, client_id: this.settings.clientId }).toString(),
			keepalive: true,
		});
	}

	/** Ends the Cognito session cookie, then returns to logoutUri (registered on the app client). */
	logoutUrl(logoutUri: string): string {
		const url = new URL(`${this.domain}/logout`);
		url.searchParams.set('client_id', this.settings.clientId);
		url.searchParams.set('logout_uri', logoutUri);
		return url.href;
	}

	private async token(body: Record<string, string>): Promise<TokenSet> {
		const response = await this.fetchFn(`${this.domain}/oauth2/token`, {
			method: 'POST',
			headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
			body: new URLSearchParams(body).toString(),
			signal: timeoutSignal(),
		});
		if (!response.ok) {
			throw new Error(`The Cognito token request failed (HTTP ${response.status}).`);
		}
		const json = (await response.json()) as Record<string, unknown>;
		if (typeof json['access_token'] !== 'string' || json['token_type'] !== 'Bearer') {
			throw new Error('The Cognito token response has no bearer access token.');
		}
		return {
			accessToken: json['access_token'],
			refreshToken: typeof json['refresh_token'] === 'string' ? json['refresh_token'] : null,
			expiresIn: typeof json['expires_in'] === 'number' ? json['expires_in'] : FALLBACK_LIFETIME_SECONDS,
		};
	}
}

function timeoutSignal(): AbortSignal | undefined {
	return typeof AbortSignal !== 'undefined' && typeof AbortSignal.timeout === 'function'
		? AbortSignal.timeout(REQUEST_TIMEOUT_MS)
		: undefined;
}
