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

/**
 * True only when a request goes to the Forge API: same origin and under its path. URLs are parsed, never compared
 * as string prefixes, so look-alike hosts (api.example.com.evil.test), other schemes, embedded credentials and
 * sibling paths (/api/v10 for /api/v1) do not match.
 */
export function isApiRequest(requestUrl: string, apiBaseUrl: string, baseUri: string): boolean {
	let api: URL;
	let url: URL;
	try {
		api = new URL(apiBaseUrl, baseUri);
		url = new URL(requestUrl, baseUri);
	} catch {
		return false;
	}
	if (url.username || url.password || url.origin !== api.origin) {
		return false;
	}
	const prefix = api.pathname.replace(/\/+$/, '');
	return prefix === '' || url.pathname === prefix || url.pathname.startsWith(`${prefix}/`);
}
