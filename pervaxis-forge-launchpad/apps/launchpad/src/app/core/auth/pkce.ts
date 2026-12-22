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

/** PKCE (RFC 7636) and random values for sign-in, from the browser's Web Crypto. */

/** A URL-safe random value: 32 bytes give a 43-character code verifier. */
export function randomToken(crypto: Crypto, bytes = 32): string {
	const values = new Uint8Array(bytes);
	crypto.getRandomValues(values);
	return base64Url(values);
}

/** S256 code challenge: BASE64URL(SHA-256(ASCII(verifier))). */
export async function codeChallenge(crypto: Crypto, verifier: string): Promise<string> {
	// The verifier is base64url, so every character is ASCII.
	const ascii = Uint8Array.from(verifier, (character) => character.charCodeAt(0));
	const digest = await crypto.subtle.digest('SHA-256', ascii);
	return base64Url(new Uint8Array(digest));
}

export function base64Url(bytes: Uint8Array): string {
	let binary = '';
	for (const byte of bytes) {
		binary += String.fromCharCode(byte);
	}
	return btoa(binary).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}
