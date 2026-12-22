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
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/** Every Launchpad page needs a signed-in Forge administrator (#441). */
export const forgeAuthGuard: CanActivateFn = async (_route, state) => {
	const auth = inject(AuthService);
	const router = inject(Router);
	if (!(await auth.ensureSession())) {
		if (auth.status() === 'unavailable') {
			return router.createUrlTree(['/login']);
		}
		await auth.login(state.url);
		return false;
	}
	return auth.isAdmin() ? true : router.createUrlTree(['/unauthorized']);
};
