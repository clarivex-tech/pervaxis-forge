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
import { sha256, testCrypto } from '../../../testing/test-crypto';
import { base64Url, codeChallenge, randomToken } from './pkce';
import { isApiRequest } from './token-destination';

const crypto = testCrypto();

describe('PKCE', () => {
	it('uses a correct SHA-256 in specs (FIPS 180-4 test vector)', () => {
		const hex = Array.from(sha256(Uint8Array.from('abc', (c) => c.charCodeAt(0))), (b) => b.toString(16).padStart(2, '0')).join('');
		expect(hex).toBe('ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad');
		expect(base64Url(Uint8Array.from([251, 255]))).toBe('-_8');
	});

	it('computes the S256 challenge from RFC 7636 appendix B', async () => {
		await expect(codeChallenge(crypto, 'dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk')).resolves.toBe(
			'E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM'
		);
	});

	it('makes 43-character URL-safe verifiers that differ every time', () => {
		const first = randomToken(crypto);
		expect(first).toMatch(/^[A-Za-z0-9_-]{43}$/);
		expect(randomToken(crypto)).not.toBe(first);
	});
});

describe('isApiRequest', () => {
	const api = 'https://api.example.com/api/v1';
	const base = 'https://launchpad.example.com/';

	it('matches the API origin and path', () => {
		expect(isApiRequest('https://api.example.com/api/v1/verticals', api, base)).toBe(true);
		expect(isApiRequest('https://api.example.com/api/v1', api, base)).toBe(true);
	});

	it.each([
		['a look-alike host', 'https://api.example.com.evil.test/api/v1/verticals'],
		['another scheme', 'http://api.example.com/api/v1/verticals'],
		['embedded credentials', 'https://user:pw@api.example.com/api/v1/verticals'],
		['a sibling path', 'https://api.example.com/api/v10/verticals'],
		['another origin', 'https://cognito.example.com/oauth2/token'],
		['a relative app path', '/assets/config.json'],
	])('does not match %s', (_name, url) => {
		expect(isApiRequest(url, api, base)).toBe(false);
	});
});
