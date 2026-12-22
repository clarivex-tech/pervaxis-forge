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
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { from, switchMap } from 'rxjs';
import { API_BASE_URL } from '@core/auth/auth.config';
import { AuthService } from '@core/auth/auth.service';
import { isApiRequest } from '@core/auth/token-destination';

/** Sends the signed-in user's access token to the Forge API, and to nothing else. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
	const apiBaseUrl = inject(API_BASE_URL);
	const baseUri = inject(DOCUMENT).baseURI;
	if (!isApiRequest(request.url, apiBaseUrl, baseUri)) {
		return next(request);
	}
	const auth = inject(AuthService);
	return from(auth.getAccessToken()).pipe(
		switchMap((token) =>
			next(token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request)
		)
	);
};
