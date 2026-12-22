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
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { ActivatedRoute } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '@core/auth/auth.service';

const MESSAGES: Readonly<Record<string, string>> = {
	session_ended: 'Your session has ended. Sign in again.',
	expired_transaction: 'The sign-in took too long. Try again.',
	missing_transaction: 'The sign-in was started in another tab. Try again here.',
	state_mismatch: 'The sign-in could not be verified. Try again.',
};

/** /login: where sign-out returns to, and where a failed sign-in explains itself. */
@Component({
	selector: 'forge-login',
	standalone: true,
	imports: [MatCardModule, MatButtonModule],
	changeDetection: ChangeDetectionStrategy.OnPush,
	template: `
		<mat-card class="login-card">
			<mat-card-header>
				<mat-card-title>Sign in to Pervaxis Forge</mat-card-title>
			</mat-card-header>
			<mat-card-content>
				@if (auth.status() === 'unavailable') {
					<p role="alert">Sign-in is not configured for this build.</p>
				} @else {
					@if (message()) {
						<p role="alert">{{ message() }}</p>
					}
					<p>Forge administrators sign in with their Forge account and authenticator app.</p>
				}
			</mat-card-content>
			@if (auth.status() !== 'unavailable') {
				<mat-card-actions>
					<button mat-flat-button color="primary" type="button" (click)="signIn()">Sign in</button>
				</mat-card-actions>
			}
		</mat-card>
	`,
	styles: [
		`
			.login-card {
				max-width: 28rem;
				margin: 4rem auto;
			}
		`,
	],
})
export class LoginComponent {
	readonly auth = inject(AuthService);
	private readonly query = toSignal(inject(ActivatedRoute).queryParamMap.pipe(map((params) => params)));
	readonly message = computed(() => {
		const params = this.query();
		const code = params?.get('error') ?? params?.get('reason');
		return code ? (MESSAGES[code] ?? 'Sign-in did not complete. Try again.') : null;
	});

	signIn(): void {
		void this.auth.login(this.query()?.get('returnUrl') ?? '/');
	}
}
