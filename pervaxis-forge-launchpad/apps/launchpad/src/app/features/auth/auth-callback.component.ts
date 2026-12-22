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
import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthCallbackError, AuthService } from '@core/auth/auth.service';

/**
 * /auth/callback: Cognito returns here after sign-in. Checks the state, exchanges the code, then continues to the
 * page the user asked for. The URL with the code is replaced in history either way.
 */
@Component({
	selector: 'forge-auth-callback',
	standalone: true,
	changeDetection: ChangeDetectionStrategy.OnPush,
	template: `<p class="auth-callback" role="status">Signing you in…</p>`,
	styles: [
		`
			.auth-callback {
				padding: 2rem;
				text-align: center;
			}
		`,
	],
})
export class AuthCallbackComponent implements OnInit {
	private readonly auth = inject(AuthService);
	private readonly router = inject(Router);
	private readonly document = inject(DOCUMENT);

	async ngOnInit(): Promise<void> {
		await this.auth.ready;
		try {
			const returnUrl = await this.auth.completeLogin(this.document.location.href);
			await this.router.navigateByUrl(returnUrl, { replaceUrl: true });
		} catch (error) {
			const code = error instanceof AuthCallbackError ? error.code : 'sign_in_failed';
			await this.router.navigate(['/login'], { queryParams: { error: code }, replaceUrl: true });
		}
	}
}
