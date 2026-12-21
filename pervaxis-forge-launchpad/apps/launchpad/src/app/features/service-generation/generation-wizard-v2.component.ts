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

import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute } from '@angular/router';
import { AbstractControl, FormBuilder, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatRadioModule } from '@angular/material/radio';

import {
	GENERATION_API_SERVICE,
	IGenerationApiService,
} from '@core/api/generation-api.service';
import { IVerticalApiService, VERTICAL_API_SERVICE } from '@core/api/vertical-api.service';
import { MODULES_API_SERVICE, IModulesApiService } from '@core/api/modules-api.service';
import { CanvasModule, EnterpriseScaffoldOptions, GenerationEntitlementsConfig, GenerationFrappeConfig, GenerationRequest, GenesisModule, ValidationPreviewResult } from '@core/models/generation.model';
import { VerticalSummaryResponse } from '@core/models/vertical.model';
import { InfraOptionsFormControls, INFRA_OPTIONS_DEFAULTS } from './utils/infra-options-defaults';
import { mapInfraOptionsToRequest, getInfraReviewSummary } from './utils/infra-options-mapping';
import { infraOptionsValidator } from './utils/infra-options-validator';
import { InfrastructureOptionsComponent } from './steps/infrastructure-step/infrastructure-options.component';
import { PressInfraStepComponent } from './steps/press-infra-step/press-infra-step.component';
import { PressInfraEnvironment, PressInfraStatus } from '@core/models/press-infra.model';
import {
	DEFAULT_GITHUB_SETTINGS,
	GitHubApiService,
	GitHubSettings,
	RepositoryAvailability,
	repositoryNameProblem,
	repositoryPartFor,
} from '@core/api/github-api.service';
import { catchError, debounceTime, distinctUntilChanged, map, merge, of, startWith, switchMap, tap } from 'rxjs';

type BuildTypeOption = {
	label: string;
	value: 'RestApi' | 'GraphQL' | 'Grpc' | 'AngularShell' | 'AngularMfe' | 'Monolithic' | 'IdentityTokenEnrichment';
	category: 'Backend Service' | 'Frontend App' | 'Identity Infrastructure';
	live: boolean;
	note: string;
};

type ServiceCategory = BuildTypeOption['category'];

export function selectedDeploymentEnvironment(
	push: boolean, verticalSlug: string, environment: PressInfraEnvironment, status: PressInfraStatus | null,
): boolean {
	return push && status !== null && status.domain === verticalSlug && status.environment === environment;
}

/** The deployment settings part of the request; deploy-from-main only together with a deployment environment. */
export function deploymentRequest(
	push: boolean, verticalSlug: string, environment: PressInfraEnvironment, status: PressInfraStatus | null, deployFromMain: boolean,
): Pick<GenerationRequest, 'deploymentEnvironment' | 'deployFromMain'> {
	if (!selectedDeploymentEnvironment(push, verticalSlug, environment, status)) return {};
	return { deploymentEnvironment: environment, ...(deployFromMain ? { deployFromMain: true } : {}) };
}

export function missingPressInfraIdentityParameter(status: PressInfraStatus): string | null {
	const prefix = `/pervaxis/${status.domain}/${status.environment}/`;
	for (const segment of ['cognito/user-pool-id', 'cognito/ui-client-id', 'cognito/domain', 'cognito/admin-group', 'tenancy/platform-tenant-id']) {
		const path = prefix + segment;
		const value = status.parameters.find(parameter => parameter.name === path)?.value;
		if (!value?.trim() || value === '(encrypted value hidden)') return path;
	}
	return null;
}

// Cognito identifiers. The same rules are enforced by the API, which writes these values into appsettings.json.
const COGNITO_POOL_ID_PATTERN = /^[a-z]{2}(?:-[a-z]+)+-\d+_[A-Za-z0-9]+$/;
const COGNITO_CLIENT_ID_PATTERN = /^[A-Za-z0-9_+]{1,128}$/;
const COGNITO_GROUP_PATTERN = /^[A-Za-z0-9_.:/@+= -]{1,128}$/;

/** Validates managed-login origins and browser redirect URLs. */
function angularBrowserUrlValidator(kind: 'domain' | 'callback' | 'logout') {
 return (control: AbstractControl): ValidationErrors | null => {
  try {
   const url = new URL(String(control.value).trim());
   const validProtocol = url.protocol === 'https:' || (kind !== 'domain' && url.protocol === 'http:' && ['localhost', '127.0.0.1', '[::1]'].includes(url.hostname));
   if (!validProtocol || url.username || url.password || url.search || url.hash ||
       (kind === 'domain' && url.pathname !== '/') || (kind === 'callback' && url.pathname !== '/auth/callback')) return { url: true };
   return null;
  } catch { return { url: true }; }
 };
}

function angularScopesValidator(control: AbstractControl): ValidationErrors | null {
 const scopes = String(control.value).trim().split(/\s+/);
 return scopes.includes('openid') && scopes.every(scope => /^[\x21\x23-\x5B\x5D-\x7E]+$/.test(scope)) ? null : { scopes: true };
}

/** Splits "id1, id2 id3" into unique app client IDs. */
function parseCognitoClientIds(value: string | null | undefined): string[] {
	return [...new Set((value ?? '').split(/[\s,]+/).map((id) => id.trim()).filter((id) => id.length > 0))];
}

/** Like Validators.pattern, but ignores spaces around pasted values and reports an empty value as required. */
function trimmedPattern(pattern: RegExp): ValidatorFn {
	return (control: AbstractControl): ValidationErrors | null => {
		const value = String(control.value ?? '').trim();
		if (!value) return { required: true };
		return pattern.test(value) ? null : { pattern: true };
	};
}

function cognitoClientIdsValidator(control: AbstractControl): ValidationErrors | null {
	const ids = parseCognitoClientIds(control.value as string);
	if (ids.length === 0) return { required: true };
	return ids.every((id) => COGNITO_CLIENT_ID_PATTERN.test(id)) ? null : { pattern: true };
}

const SHELL_PRESELECTED_CANVAS_MODULES = ['Shell', 'Layout', 'Navigation', 'Auth', 'Workspace'] as const;
const SHARED_CANVAS_MODULES = ['Settings', 'Profile', 'Notifications', 'Search'] as const;
const MFE_ONLY_CANVAS_MODULES = ['Dashboard', 'Reports', 'Analytics', 'Admin', 'Support'] as const;

/**
 * Genesis modules shown as platform capabilities (Platform Capabilities step) even when they are backed by AWS services.
 * Their packages keep the cloud suffix, so the grouping is decided here, not by isCloudAgnostic.
 */
const PLATFORM_CAPABILITY_MODULES: ReadonlySet<string> = new Set(['Idempotency', 'TransactionalLogging', 'FeatureFlags', 'Entitlements']);

@Component({
	selector: 'forge-generation-wizard-v2',
	standalone: true,
	imports: [
		CommonModule,
		ReactiveFormsModule,
		MatCardModule,
		MatFormFieldModule,
		MatInputModule,
		MatSelectModule,
		MatCheckboxModule,
		MatButtonModule,
		MatIconModule,
		MatSlideToggleModule,
		MatRadioModule,
		InfrastructureOptionsComponent,
		PressInfraStepComponent,
	],
	changeDetection: ChangeDetectionStrategy.OnPush,
	template: `
		<div class="wizard-container">
			<div class="wizard-header">
				<h1>Generate Service</h1>
				<p>{{ wizardSteps().length }}-Step Configuration Wizard</p>
			</div>

			<div class="wizard-progress-bar">
				<div class="progress-track">
					@for (step of wizardSteps(); track step; let index = $index) {
						<div
							class="progress-node"
							[class.complete]="index < completedStepIndex()"
							[class.current]="index === completedStepIndex()"
						>
							<div class="node-circle">{{ index + 1 }}</div>
							<div class="node-label">{{ step }}</div>
						</div>
					}
				</div>
			</div>

			<form [formGroup]="form" class="wizard-steps">
				<!-- STEP: Select Vertical -->
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Step {{ stepNumber('Select Vertical') }}: Select Vertical Context</mat-card-title>
					</mat-card-header>
					<mat-card-content>
						<mat-form-field class="full-width">
							<mat-label>Vertical *</mat-label>
							<mat-select formControlName="verticalSlug" [disabled]="isLoadingVerticals()">
								@for (vertical of verticals(); track vertical.slug) {
									<mat-option [value]="vertical.slug">
										{{ vertical.displayName }} ({{ vertical.slug }})
									</mat-option>
								}
							</mat-select>
						</mat-form-field>
					</mat-card-content>
				</mat-card>

				<!-- STEP: Infrastructure (Press Infra), before any print-level details -->
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Step {{ stepNumber('Infrastructure') }}: Infrastructure (Press Infra)</mat-card-title>
						<mat-card-subtitle>Default AWS resources published for this vertical and environment. Read-only check.</mat-card-subtitle>
					</mat-card-header>
					<mat-card-content>
						<forge-press-infra-step
							[verticalSlug]="form.controls.verticalSlug.value"
							[(environment)]="pressInfraEnvironment"
							(statusChange)="onPressInfraStatus($event)"
						/>
						@if (form.controls.type.value === 'RestApi' || form.controls.type.value === 'Monolithic') {
							<mat-checkbox [checked]="usePressInfraIdentity()" (change)="setUsePressInfraIdentity($event.checked)">
								Use Press Infra identity and initial tenant
							</mat-checkbox>
						}
					</mat-card-content>
				</mat-card>

				<!-- STEP: Choose Build Type -->
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Step {{ stepNumber('Choose Build Type') }}: What Are You Building?</mat-card-title>
					</mat-card-header>
					<mat-card-content>
						<div class="family-switch">
							@for (category of serviceCategories; track category) {
							@if (category !== 'Identity Infrastructure' || selectedVertical()?.cloudProvider === 'AWS') {
								<button
									type="button"
									class="family-button"
									[class.selected]="isTypeCategoryActive(category)"
									(click)="selectServiceCategory(category)"
								>
									{{ category }}
								</button>
							}
							}
						</div>

						<div class="build-types">
                            @if (isTypeCategoryActive('Identity Infrastructure') && selectedVertical()?.cloudProvider === 'AWS') {
                              <button type="button" class="type-button" [class.selected]="isTokenEnrichmentSelected()" (click)="selectBuildType('IdentityTokenEnrichment')">
                                <span class="type-label">Identity Token Enrichment</span>
                                <span class="type-note">AWS Lambda · inline Python · existing Cognito pool</span>
                              </button>
                            }
							<div class="build-group" [class.inactive]="!isTypeCategoryActive('Backend Service')">
								<h4>Backend Service</h4>
								<div class="type-options">
									@for (option of backendTypeOptions; track option.value) {
										<button
											type="button"
											class="type-button"
											[class.selected]="form.controls.type.value === option.value"
											[class.coming-soon]="!option.live"
											[disabled]="isTypeOptionDisabled(option)"
											(click)="selectBuildType(option.value)"
										>
											<span class="type-label">{{ option.label }}</span>
											<span class="type-note">{{ option.note }}</span>
										</button>
									}
								</div>
							</div>

							<div class="build-group" [class.inactive]="!isTypeCategoryActive('Frontend App')">
								<h4>Frontend App</h4>
								<div class="type-options">
									@for (option of frontendTypeOptions; track option.value) {
										<button
											type="button"
											class="type-button"
											[class.selected]="form.controls.type.value === option.value"
											[class.coming-soon]="!option.live"
											[disabled]="isTypeOptionDisabled(option)"
											(click)="selectBuildType(option.value)"
										>
											<span class="type-label">{{ option.label }}</span>
											<span class="type-note">{{ option.note }}</span>
										</button>
									}
								</div>
							</div>
						</div>
					</mat-card-content>
				</mat-card>

				<!-- STEP: Service Details -->
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Step {{ stepNumber('Service Details') }}: Service Details</mat-card-title>
					</mat-card-header>
					<mat-card-content>
						<div class="form-grid-2col">
							<mat-form-field>
								<mat-label>Service Name *</mat-label>
								<input matInput formControlName="name" placeholder="e.g. intake-service" />
								<mat-hint>{{ serviceNameHint() }}</mat-hint>
							</mat-form-field>

							<mat-form-field>
								<mat-label>Display Name *</mat-label>
								<input matInput formControlName="displayName" placeholder="e.g. Intake Service" />
							</mat-form-field>
						</div>

						<mat-form-field class="full-width">
							<mat-label>Description *</mat-label>
							<textarea matInput rows="3" formControlName="description" placeholder="Short description of the service"></textarea>
						</mat-form-field>

						<mat-form-field>
							<mat-label>Version</mat-label>
							<input matInput formControlName="version" placeholder="1.0.0" />
						</mat-form-field>
					</mat-card-content>
				</mat-card>

				<!-- STEP 4: Platform Modules -->
                @if (!isTokenEnrichmentSelected()) {
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Step {{ stepNumber('Platform Capabilities') }}: {{ modulesStepTitle() }}</mat-card-title>
					</mat-card-header>
					<mat-card-content>
						<ng-template #entitlementsEditor>
							@if (isEntitlementsSelected()) {
							<div class="entitlements-editor">
								<h4>Entitlement catalog</h4>
								<p class="step-hint">Declare the modules and the features inside them. Platform admins switch modules per tenant, and tenant admins grant features per role.</p>
								<h5>Modules</h5>
								@for (module of entitlementModules(); track $index; let i = $index) {
									<div class="entitlement-row">
										<mat-form-field appearance="outline">
											<mat-label>Key</mat-label>
											<input matInput [value]="module.key" (input)="updateEntitlementModule(i, 'key', $any($event.target).value)" />
										</mat-form-field>
										<mat-form-field appearance="outline">
											<mat-label>Display name</mat-label>
											<input matInput [value]="module.displayName" (input)="updateEntitlementModule(i, 'displayName', $any($event.target).value)" />
										</mat-form-field>
										<button type="button" mat-button color="warn" (click)="removeEntitlementModule(i)">Remove</button>
									</div>
								}
								<button type="button" mat-button (click)="addEntitlementModule()">Add module</button>
								<h5>Features</h5>
								@for (feature of entitlementFeatures(); track $index; let i = $index) {
									<div class="entitlement-row">
										<mat-form-field appearance="outline">
											<mat-label>Key</mat-label>
											<input matInput [value]="feature.key" (input)="updateEntitlementFeature(i, 'key', $any($event.target).value)" />
										</mat-form-field>
										<mat-form-field appearance="outline">
											<mat-label>Module key</mat-label>
											<input matInput [value]="feature.moduleKey" (input)="updateEntitlementFeature(i, 'moduleKey', $any($event.target).value)" />
										</mat-form-field>
										<mat-form-field appearance="outline">
											<mat-label>Display name</mat-label>
											<input matInput [value]="feature.displayName" (input)="updateEntitlementFeature(i, 'displayName', $any($event.target).value)" />
										</mat-form-field>
										<button type="button" mat-button color="warn" (click)="removeEntitlementFeature(i)">Remove</button>
									</div>
								}
								<button type="button" mat-button (click)="addEntitlementFeature()">Add feature</button>
							</div>
						}
						</ng-template>
						@if (isBackendTypeSelected() && isLoadingModules()) {
							<p class="loading-hint">Loading modules...</p>
						} @else if (isCanvasTypeSelected() && isLoadingCanvasModules()) {
							<p class="loading-hint">Loading Canvas modules...</p>
						} @else if (isBackendTypeSelected()) {
							<p class="step-hint">Select the platform capabilities for your service. Items that run on AWS services underneath say so in their description.</p>
							<div class="module-grid">
								@for (module of platformModules(); track module.name) {
									<button
										type="button"
										class="module-button"
										[class.selected]="isModuleSelected(module.name)"
										(click)="toggleModule(module.name)"
									>
										<span class="module-label">{{ module.label }}</span>
										<span class="module-desc">{{ module.description }}</span>
									</button>
								}
							</div>
							@if (platformModules().length > 0) {
								<div class="module-actions">
									<button type="button" mat-button (click)="selectAllPlatformModules()">Select All</button>
									<button type="button" mat-button (click)="clearModules()">Clear</button>
								</div>
							}
						@if (isFrappeSelected()) {
							<div class="frappe-config">
								<h4>Frappe connection</h4>
								<p class="step-hint">Only the site address and the secret ARN are needed. The API key and secret stay in AWS Secrets Manager.</p>
								<mat-form-field appearance="outline">
									<mat-label>Frappe cloud URL</mat-label>
									<input matInput [value]="frappeCloudUrl()" (input)="frappeCloudUrl.set($any($event.target).value)" placeholder="https://your-site.frappe.cloud" />
								</mat-form-field>
								<mat-form-field appearance="outline">
									<mat-label>Frappe API secret ARN</mat-label>
									<input matInput [value]="frappeSecretArn()" (input)="frappeSecretArn.set($any($event.target).value)" placeholder="arn:aws:secretsmanager:us-east-1:123456789012:secret:..." />
								</mat-form-field>
							</div>
						}
						<ng-container *ngTemplateOutlet="entitlementsEditor"></ng-container>
						} @else if (isCanvasTypeSelected()) {
							<div class="module-grid">
								@for (module of visibleCanvasModules(); track module.id) {
									<button
										type="button"
										class="module-button"
										[class.selected]="isCanvasModuleSelected(module.name)"
										(click)="toggleCanvasModule(module.name)"
									>
										<span class="module-label">{{ module.label }}</span>
										@if (isShellDefaultCanvasModule(module.name)) {
											<span class="module-badge">Default</span>
										}
									</button>
								}
							</div>
							@if (isMonolithicSelected()) {
								<label class="entitlements-toggle">
									<input type="checkbox" [checked]="includeEntitlementsScreen()" (change)="includeEntitlementsScreen.set($any($event.target).checked)" />
									Include the entitlements admin screen (uses the catalog below)
								</label>
							}
							@if (visibleCanvasModules().length > 0) {
								<div class="module-actions">
									<button type="button" mat-button (click)="selectAllCanvasModules()">Select All</button>
									<button type="button" mat-button (click)="clearCanvasModules()">Clear</button>
								</div>
							}
						} @else {
							<p class="loading-hint">Module selection is not available for this type.</p>
						}
					</mat-card-content>
				</mat-card>

                }
                @if (isTokenEnrichmentSelected()) {
                  <mat-card class="step-card" [class.active]="true">
                    <mat-card-header><mat-card-title>Step {{ stepNumber('Token Enrichment') }}: Token Enrichment</mat-card-title></mat-card-header>
                    <mat-card-content>
                      <p>AWS Lambda with inline Python. Deploy once per existing Cognito pool. No database connection or app client secret is required.</p>
                      <mat-form-field class="full-width">
                        <mat-label>AWS Region</mat-label>
                        <input matInput formControlName="tokenRegion" required placeholder="us-east-1" />
                        <mat-error>Enter a valid AWS region.</mat-error>
                      </mat-form-field>
                      <mat-form-field class="full-width">
                        <mat-label>Cognito User Pool ID</mat-label>
                        <input matInput formControlName="tokenUserPoolId" required placeholder="us-east-1_AbC123xyz" />
                        <mat-error>Enter a valid pool ID matching the region.</mat-error>
                      </mat-form-field>
                      <p>The pool needs V2_0 support and a protected custom:tenant_id user attribute. The generated deployment creates Lambda and permissions; attach it explicitly in Cognito after deployment. Existing triggers must be reviewed before replacement.</p>
                    </mat-card-content>
                  </mat-card>
                }
                @if (form.controls.type.value === 'Monolithic') {
                <mat-card class="step-card" [class.active]="true">
                  <mat-card-header><mat-card-title>Step {{ stepNumber('Authentication') }}: Authentication</mat-card-title></mat-card-header>
                  <mat-card-content>
                    <mat-form-field appearance="outline">
                      <mat-label>Authentication Provider</mat-label>
                      <mat-select formControlName="angularAuthProvider">

                        <mat-option value="Cognito">Amazon Cognito</mat-option>
                      </mat-select>
                    </mat-form-field>
                    @if (form.controls.angularAuthProvider.value === 'Cognito') {
                      <p>Use an existing AWS public app client with authorization code flow and PKCE. Register the callback and logout URLs and enable the selected scopes in Cognito. Region is derived from the pool ID. Multi-tenant mode is required: Cognito must issue a trusted tenant_id GUID in the access token before sign-in testing.</p>
                      @if (usesPressInfraIdentity()) {
                        <p>Identity values are read from the Press Infra parameters shown above.</p>
                      }
                      <div class="form-grid">@if (!usesPressInfraIdentity()) {<mat-form-field appearance="outline">
 <mat-label>User Pool ID</mat-label>
 <input matInput formControlName="angularUserPoolId" aria-describedby="angularUserPoolId-hint angularUserPoolId-error" />
 <mat-hint id="angularUserPoolId-hint">us-east-1_AbC123xyz</mat-hint>
 <mat-error id="angularUserPoolId-error">Enter a valid user pool id.</mat-error>
</mat-form-field>
<mat-form-field appearance="outline">
 <mat-label>Public App Client ID</mat-label>
 <input matInput formControlName="angularClientId" aria-describedby="angularClientId-hint angularClientId-error" />
 <mat-hint id="angularClientId-hint">App client without a client secret</mat-hint>
 <mat-error id="angularClientId-error">Enter a valid public app client id.</mat-error>
</mat-form-field>
<mat-form-field appearance="outline">
 <mat-label>Cognito Domain</mat-label>
 <input matInput formControlName="angularDomain" aria-describedby="angularDomain-hint angularDomain-error" />
 <mat-hint id="angularDomain-hint">https://your-domain.auth.us-east-1.amazoncognito.com</mat-hint>
 <mat-error id="angularDomain-error">Enter a valid cognito domain.</mat-error>
</mat-form-field>
}
<mat-form-field appearance="outline">
 <mat-label>OAuth Scopes</mat-label>
 <input matInput formControlName="angularScopes" aria-describedby="angularScopes-hint angularScopes-error" />
 <mat-hint id="angularScopes-hint">openid email phone</mat-hint>
 <mat-error id="angularScopes-error">Enter a valid oauth scopes.</mat-error>
</mat-form-field>
<mat-form-field appearance="outline">
 <mat-label>Callback URL</mat-label>
 <input matInput formControlName="angularRedirectUri" aria-describedby="angularRedirectUri-hint angularRedirectUri-error" />
 <mat-hint id="angularRedirectUri-hint">http://localhost:{{ selectedVertical()?.localPort ?? 4201 }}/auth/callback</mat-hint>
 <mat-error id="angularRedirectUri-error">Enter a valid callback url.</mat-error>
</mat-form-field>
<mat-form-field appearance="outline">
 <mat-label>Logout Return URL</mat-label>
 <input matInput formControlName="angularLogoutUri" aria-describedby="angularLogoutUri-hint angularLogoutUri-error" />
 <mat-hint id="angularLogoutUri-hint">http://localhost:{{ selectedVertical()?.localPort ?? 4201 }}/login</mat-hint>
 <mat-error id="angularLogoutUri-error">Enter a valid logout return url.</mat-error>
</mat-form-field></div>
                    }
                  </mat-card-content>
                </mat-card>
                }

				<!-- STEP 5: Cloud Services -->
				@if (isBackendTypeSelected()) {
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Step {{ stepNumber('Cloud Services') }}: Cloud Services</mat-card-title>
						<mat-card-subtitle>Select your cloud provider and pick the managed services you need</mat-card-subtitle>
					</mat-card-header>
					<mat-card-content>
						<!-- Cloud provider picker -->
						<div class="cloud-provider-row">
							<mat-form-field class="cloud-provider-field">
								<mat-label>Cloud Provider</mat-label>
								<mat-select formControlName="cloudProvider">
									<mat-option value="AWS">
										<span class="provider-option">AWS</span>
									</mat-option>
									<mat-option value="Azure">
										<span class="provider-option">Azure</span>
									</mat-option>
									<mat-option value="GCP">
										<span class="provider-option">GCP</span>
									</mat-option>
								</mat-select>
							</mat-form-field>
							@if (form.controls.cloudProvider.value !== (selectedVertical()?.cloudProvider ?? 'AWS')) {
								<div class="provider-override-hint">
									<mat-icon>info</mat-icon>
									<span>Overrides vertical default ({{ selectedVertical()?.cloudProvider ?? 'AWS' }})</span>
								</div>
							}
						</div>

						<!-- Cloud services are AWS-only for now -->
						@if (form.controls.cloudProvider.value === 'AWS') {
							<div class="module-grid">
								@for (module of cloudModules(); track module.name) {
									<button
										type="button"
										class="module-button"
										[class.selected]="isModuleSelected(module.name)"
										(click)="toggleModule(module.name)"
									>
										<span class="module-label">{{ module.label }}</span>
										<span class="module-desc">{{ module.description }}</span>
									</button>
								}
								<button
									type="button"
									class="module-button"
									[class.selected]="form.controls.secretsManagementEnabled.value"
									(click)="toggleSecretsManagement()"
								>
									<span class="module-label">Secrets Management</span>
									<span class="module-desc">AWS Secrets Manager &amp; SSM Parameter Store integration</span>
								</button>
								@if (form.controls.type.value === 'RestApi') {
									<button
										type="button"
										class="module-button"
										[class.selected]="form.controls.cognitoEnabled.value"
										(click)="toggleCognito()"
									>
										<span class="module-label">Cognito</span>
										<span class="module-desc">Required: JWT authentication with tenant_id access-token claims</span>
									</button>
								}
							</div>

							<!-- Cognito details: shown once the Cognito tile is selected -->
							@if (form.controls.cognitoEnabled.value) {
								<div class="settings-section">
									<h4>Cognito details</h4>
									<p class="step-hint">
										The print arrives with these values already filled into appsettings.json. They are IDs, not secrets.
									</p>
									@if (usesPressInfraIdentity()) {
										<p>Identity values are read from the Press Infra parameters shown above.</p>
									} @else {
									<div class="form-grid-2col">
										<mat-form-field>
											<mat-label>User pool ID *</mat-label>
											<input matInput formControlName="cognitoUserPoolId" placeholder="us-east-1_AbC123xyz" />
											<mat-hint>The AWS region is read from the ID.</mat-hint>
											@if (form.controls.cognitoUserPoolId.hasError('required')) {
												<mat-error>User pool ID is required.</mat-error>
											} @else if (form.controls.cognitoUserPoolId.hasError('pattern')) {
												<mat-error>Use the format us-east-1_AbC123xyz.</mat-error>
											}
										</mat-form-field>

										<mat-form-field>
											<mat-label>App client IDs *</mat-label>
											<input matInput formControlName="cognitoClientIds" placeholder="web client ID, mobile client ID" />
											<mat-hint>One per frontend, separated by commas.</mat-hint>
											@if (form.controls.cognitoClientIds.hasError('required')) {
												<mat-error>At least one app client ID is required.</mat-error>
											} @else if (form.controls.cognitoClientIds.hasError('pattern')) {
												<mat-error>Client IDs may only contain letters, digits, _ and +.</mat-error>
											}
										</mat-form-field>

										<mat-form-field>
											<mat-label>Admin group *</mat-label>
											<input matInput formControlName="cognitoAdminGroup" placeholder="Admin" />
											<mat-hint>Members of this group can use admin-only endpoints.</mat-hint>
											@if (form.controls.cognitoAdminGroup.invalid) {
												<mat-error>Use up to 128 letters, digits or . _ : / &#64; + = - characters.</mat-error>
											}
										</mat-form-field>
									</div>
									}
									<p>API keys are disabled. Tenant identity comes from validated Cognito access tokens.</p>
								</div>
							}

							<!-- Messaging queues: shown once the Messaging tile is selected -->
							@if (isModuleSelected('Messaging')) {
								<div class="settings-section">
									<h4>Messaging Queues (Optional)</h4>
									<div class="queue-builder">
										<div class="queue-col">
											<div class="queue-row">
												<mat-form-field class="queue-input">
													<mat-label>Publish Queue</mat-label>
													<input matInput formControlName="publishQueueInput" placeholder="e.g. billing-events" />
												</mat-form-field>
												<button mat-stroked-button type="button" (click)="addQueue('publish')">Add</button>
											</div>
											<div class="queue-chip-wrap">
												@for (queue of publishQueues(); track queue) {
													<button class="queue-chip" type="button" (click)="removeQueue('publish', queue)">
														{{ queue }} <span>×</span>
													</button>
												}
											</div>
										</div>

										<div class="queue-col">
											<div class="queue-row">
												<mat-form-field class="queue-input">
													<mat-label>Subscribe Queue</mat-label>
													<input matInput formControlName="subscribeQueueInput" placeholder="e.g. intake-events" />
												</mat-form-field>
												<button mat-stroked-button type="button" (click)="addQueue('subscribe')">Add</button>
											</div>
											<div class="queue-chip-wrap">
												@for (queue of subscribeQueues(); track queue) {
													<button class="queue-chip" type="button" (click)="removeQueue('subscribe', queue)">
														{{ queue }} <span>×</span>
													</button>
												}
											</div>
										</div>
									</div>
								</div>
							}
							<div class="module-actions">
								<button type="button" mat-button (click)="selectAllCloudModules()">Select All</button>
								<button type="button" mat-button (click)="clearCloudModules()">Clear</button>
							</div>
						} @else {
							<p class="loading-hint">
								No services are available for {{ form.controls.cloudProvider.value }} yet.
							</p>
						}
					</mat-card-content>
				</mat-card>
				}

				<!-- STEP 6: Production Readiness (Enterprise Scaffold) -->
                @if (isBackendTypeSelected()) {
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Step {{ stepNumber('Production Readiness') }}: Production Readiness</mat-card-title>
						<mat-card-subtitle>Enterprise Scaffold Configuration</mat-card-subtitle>
					</mat-card-header>
					<mat-card-content>
						<!-- Baseline Features (Read-only) -->
						<div class="feature-section">
							<h4 class="section-title">
								<mat-icon>lock</mat-icon> Always-On Baseline (Enabled by Default)
							</h4>
							<div class="baseline-features">
								<div class="feature-item">
									<div class="feature-badge success">✓</div>
									<div class="feature-info">
										<span class="feature-name">Security Headers</span>
										<span class="feature-desc">HSTS, X-Content-Type-Options, X-Frame-Options, CSP</span>
									</div>
								</div>
								<div class="feature-item">
									<div class="feature-badge success">✓</div>
									<div class="feature-info">
										<span class="feature-name">Authentication &amp; Authorization</span>
										<span class="feature-desc">Fail-closed by default for protected endpoints</span>
									</div>
								</div>
								<div class="feature-item">
									<div class="feature-badge success">✓</div>
									<div class="feature-info">
										<span class="feature-name">CORS Policy</span>
										<span class="feature-desc">Explicit allowed origins, configurable per service</span>
									</div>
								</div>
							</div>
						</div>

						<!-- Selectable Features -->
						<div class="feature-section">
							<h4 class="section-title">
								<mat-icon>tune</mat-icon> Selectable Features
							</h4>
							<div class="selectable-features">
								<div class="feature-checkbox">
									<mat-checkbox formControlName="resilienceEnabled">
										<strong>Resilience &amp; Polly Wiring</strong>
										<p>Retries, timeouts, circuit breakers for external calls</p>
									</mat-checkbox>
								</div>
								<div class="feature-checkbox">
									<mat-checkbox formControlName="rateLimitingEnabled">
										<strong>Rate Limiting</strong>
										<p>Request throttling with configurable limits</p>
									</mat-checkbox>
								</div>
							</div>
						</div>

						<!-- Conditional Features -->
						<div class="feature-section">
							<h4 class="section-title">
								<mat-icon>info</mat-icon> Conditional Features (Use-Case Dependent)
							</h4>
							<div class="conditional-features">
								<div class="feature-checkbox">
									<mat-checkbox formControlName="auditLoggingEnabled">
										<strong>Audit Logging</strong>
										<p>Capture actor, action, target, timestamp (recommended for admin/provisioning services)</p>
									</mat-checkbox>
								</div>
								<div class="feature-checkbox">
									<mat-checkbox formControlName="piiClassificationEnabled">
										<strong>PII &amp; Data Classification</strong>
										<p>Data classification levels and redaction patterns for logs</p>
									</mat-checkbox>
								</div>
								<div class="feature-checkbox">
									<mat-checkbox formControlName="outputCachingEnabled">
										<strong>Output Caching</strong>
										<p>Cache stable responses (opt-in, not for write-heavy endpoints)</p>
									</mat-checkbox>
								</div>
							</div>
						</div>
					</mat-card-content>
				</mat-card>

				}

				<!-- Infrastructure Options (collapsible, between Production Readiness and Deployment Settings) -->
				@if (isBackendTypeSelected()) {
				<forge-infrastructure-options
					[infraForm]="infraOptionsForm"
					[databaseConfigured]="form.controls.useDatabase.value"
				/>
				}

				<!-- Database panel (before Multi-Tenancy, which depends on it) -->
				@if (isBackendTypeSelected()) {
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Database</mat-card-title>
						<mat-card-subtitle>Persistence for the generated service</mat-card-subtitle>
					</mat-card-header>
					<mat-card-content>
						<div class="checkbox-row">
							<mat-checkbox formControlName="useDatabase" [disabled]="form.controls.type.value === 'RestApi'">
								Include database
							</mat-checkbox>
						</div>

						@if (form.controls.useDatabase.value) {
							<div class="form-grid-2col">
								<mat-form-field>
									<mat-label>Database Engine *</mat-label>
									<mat-select formControlName="databaseEngine">
										<mat-option value="postgresql">PostgreSQL</mat-option>
									</mat-select>
									<mat-hint>PostgreSQL is the only supported engine for now.</mat-hint>
								</mat-form-field>

								<mat-form-field>
									<mat-label>Database name *</mat-label>
									<input matInput formControlName="databaseSchema" placeholder="e.g. intake" />
								</mat-form-field>
							</div>
						}
					</mat-card-content>
				</mat-card>
				}

				<!-- Multi-Tenancy panel (between Infrastructure Options and Deployment Settings) -->
				@if (form.controls.type.value === 'RestApi') {
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Tenancy</mat-card-title>
						<mat-card-subtitle>Multi-tenant isolation is required, including deployments with one customer</mat-card-subtitle>
					</mat-card-header>
					<mat-card-content>
						<p class="step-hint">
                            Tenant data is resolved only from the validated tenant_id access-token claim. No single-tenant fallback is generated.
						</p>
						<p><strong>MultiTenant</strong> ? claim: <code>tenant_id</code></p>
                        @if (usesPressInfraIdentity()) {
                            <p>The initial tenant is read from the Press Infra parameters shown above.</p>
                        } @else {
                        <mat-form-field appearance="outline">
                            <mat-label>Initial Tenant GUID</mat-label>
                            <input matInput formControlName="initialTenantId" aria-describedby="initial-tenant-hint initial-tenant-error" />
                            <mat-hint id="initial-tenant-hint">Use the same GUID for this customer across related REST services and Cognito users.</mat-hint>
                            <mat-error id="initial-tenant-error">Enter a non-empty tenant GUID.</mat-error>
                        </mat-form-field>
                        <button type="button" mat-button (click)="form.controls.initialTenantId.setValue(newTenantId())">Create tenant GUID</button>
                        }
						@if (infraOptionsForm.hasError('multiTenancyRequiresDatabase')) {
							<div class="provider-override-hint">
								<mat-icon>warning</mat-icon>
								<span>{{ infraOptionsForm.getError('multiTenancyRequiresDatabase') }}</span>
							</div>
						}
						@if (infraOptionsForm.hasError('multiTenancyRequiresCognito')) {
							<div class="provider-override-hint">
								<mat-icon>warning</mat-icon>
								<span>{{ infraOptionsForm.getError('multiTenancyRequiresCognito') }}</span>
							</div>
						}
						@if (infraOptionsForm.hasError('multiTenancyRejectsApiKey')) {
							<div class="provider-override-hint">
								<mat-icon>warning</mat-icon>
								<span>{{ infraOptionsForm.getError('multiTenancyRejectsApiKey') }}</span>
							</div>
						}
						@if (infraOptionsForm.controls.multiTenancy.value) {
							<div class="settings-section">
								<h4>Cognito prerequisites</h4>
								<p class="step-hint">
									The service reads the tenant from a validated Cognito access token. Nothing here can check
									your user pool, so confirm it is set up this way before you generate.
								</p>
								<ul>
									<li>The user pool is on the Essentials or Plus feature plan.</li>
									<li>A pre-token-generation trigger (V2_0 or V3_0) adds the <code>tenant_id</code> claim to access tokens.</li>
									<li>Each user belongs to exactly one tenant, and only trusted provisioning can set it.</li>
									<li>The claim is one GUID string (not a list). Machine-to-machine tokens are not supported.</li>
								</ul>
								<mat-checkbox
									[checked]="tenancyPrerequisitesAcknowledged()"
									(change)="tenancyPrerequisitesAcknowledged.set($event.checked)"
								>
									I confirm the Cognito user pool meets these prerequisites
								</mat-checkbox>
							</div>
						}
					</mat-card-content>
				</mat-card>
				}

				<!-- STEP 7: Deployment Settings -->
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Step {{ stepNumber('Deployment Settings') }}: Deployment Settings</mat-card-title>
					</mat-card-header>
					<mat-card-content>
						<!-- Source code (docs/FORGE_GITHUB_STUDIO_SPEC.md) -->
						<div class="settings-section">
							<h4>Source code</h4>
							<div class="checkbox-col">
								<mat-checkbox formControlName="pushToGitHub">
									Push to a new GitHub repository
								</mat-checkbox>
								@if (form.controls.pushToGitHub.value) {
									<div class="repo-box">
										<mat-form-field appearance="outline" class="repo-name-field">
											<mat-label>Repository name</mat-label>
											<span matTextPrefix>{{ gitHubSettings().organization }}/</span>
											<input matInput formControlName="repositoryName" autocomplete="off" (input)="repositoryNameEdited.set(true)" />
											<mat-hint>Suggested from the vertical and build type, for example <code>loanlytic-bff</code>.</mat-hint>
										</mat-form-field>
										<div class="repo-status" [class.ok]="repositoryStatus() === 'available'" [class.bad]="repositoryStatus() === 'taken' || repositoryStatus() === 'invalid' || repositoryStatus() === 'error'">
											@switch (repositoryStatus()) {
												@case ('checking') { <mat-icon>hourglass_empty</mat-icon> Checking… }
												@case ('available') { <mat-icon>check_circle</mat-icon> Available }
												@default { <mat-icon>error</mat-icon> {{ repositoryAvailability()?.reason || repositoryCheckError() || 'Check the name.' }} }
											}
										</div>
										<p class="repo-preview">
											<mat-icon>link</mat-icon>
											github.com/{{ gitHubSettings().organization }}/{{ form.controls.repositoryName.value || '…' }}
										</p>
										<p class="step-hint">
											{{ gitHubSettings().visibility | titlecase }} · branches <code>{{ gitHubSettings().mainBranch }}</code> and
											<code>{{ gitHubSettings().defaultBranch }}</code> · default branch <code>{{ gitHubSettings().defaultBranch }}</code>
										</p>
										@if (deploymentSettingsSelected()) {
											<mat-checkbox [checked]="deployFromMain()" (change)="deployFromMain.set($event.checked)">
												Deploy to AWS automatically when <code>{{ gitHubSettings().mainBranch }}</code> changes
											</mat-checkbox>
										}
									</div>
								}
								<mat-checkbox formControlName="downloadZip">
									Download ZIP
								</mat-checkbox>
								@if (!form.controls.pushToGitHub.value && !form.controls.downloadZip.value) {
									<p class="repo-status bad"><mat-icon>error</mat-icon> Choose at least one: push to GitHub or download the ZIP.</p>
								}
							</div>
						</div>

						<!-- Infrastructure -->
						<div class="settings-section">
							<h4>Infrastructure</h4>
							<div class="checkbox-col">
                                @if (!isTokenEnrichmentSelected()) {
								<mat-checkbox formControlName="deployInfrastructure">
									Deploy infrastructure
								</mat-checkbox>
                                } @else {
                                  <p>Generates deployment files only. Deploy through CloudFormation console or SAM CLI.</p>
                                }
							</div>
						</div>
					</mat-card-content>
				</mat-card>

				<!-- STEP 8: Review & Generate -->
				<mat-card class="step-card" [class.active]="true">
					<mat-card-header>
						<mat-card-title>Step {{ stepNumber('Review & Generate') }}: Review &amp; Generate</mat-card-title>
					</mat-card-header>
					<mat-card-content>
						<div class="review-sections">
							<div class="review-section">
								<h4>Configuration Summary</h4>
								<div class="review-grid">
									@if (isTokenEnrichmentSelected()) {
                                      <div class="review-item"><span class="label">AWS Region</span><span class="value">{{ form.controls.tokenRegion.value }}</span></div>
                                      <div class="review-item"><span class="label">Cognito User Pool</span><span class="value">{{ form.controls.tokenUserPoolId.value }}</span></div>
                                    }
									<div class="review-item">
										<span class="label">Vertical</span>
										<span class="value">{{ form.controls.verticalSlug.value || 'N/A' }}</span>
									</div>
									<div class="review-item">
										<span class="label">Build Type</span>
										<span class="value">{{ selectedBuildTypeLabel() }}</span>
									</div>
									<div class="review-item">
										<span class="label">Cloud Provider</span>
										<span class="value">{{ form.controls.cloudProvider.value || 'AWS' }}</span>
									</div>
									@if (isBackendTypeSelected() || form.controls.type.value === 'Monolithic') {
										<div class="review-item">
											<span class="label">Authentication</span>
											<span class="value">{{ reviewAuthSummary() }}</span>
										</div>
									}
									<div class="review-item">
										<span class="label">Service Name</span>
										<span class="value">{{ form.controls.name.value || 'N/A' }}</span>
									</div>
									<div class="review-item">
										<span class="label">{{ reviewModulesLabel() }}</span>
										<span class="value">{{ reviewModulesSummary() }}</span>
									</div>
								</div>
							</div>

							<div class="review-section">
								<h4>Deployment Configuration</h4>
								<div class="review-grid">
									<div class="review-item">
										<span class="label">Database</span>
										<span class="value">{{ reviewDatabaseSummary() }}</span>
									</div>
									<div class="review-item">
										<span class="label">Queues</span>
										<span class="value">{{ reviewQueuesSummary() }}</span>
									</div>
									<div class="review-item">
										<span class="label">GitHub</span>
										<span class="value">{{ reviewGitHubSummary() }}</span>
									</div>
									<div class="review-item">
										<span class="label">Infrastructure</span>
										<span class="value">{{ form.controls.deployInfrastructure.value ? 'Deploy enabled' : 'Deploy disabled' }}</span>
									</div>
									<div class="review-item">
										<span class="label">Press Infra</span>
										<span class="value">{{ reviewPressInfraSummary() }}</span>
									</div>
								</div>
							</div>

							<!-- Infrastructure Options Summary -->
                            @if (isBackendTypeSelected()) {
							<div class="review-section">
								<h4>Infrastructure Options</h4>
								@if (infraReviewSummary().length === 0) {
									<div class="review-all-defaults">
										<mat-icon>check_circle</mat-icon>
										<span>All defaults</span>
									</div>
								} @else {
									@for (group of infraReviewSummary(); track group.label) {
										<div class="review-infra-group">
											<span class="review-infra-group-label">{{ group.label }}</span>
											<div class="review-infra-items">
												@for (item of group.items; track item.name) {
													<span class="review-infra-item" [class.non-default]="item.isNonDefault">
														{{ item.name }}: <strong>{{ item.value }}</strong>
													</span>
												}
											</div>
										</div>
									}
								}
							</div>
                            }
						</div>

						@if (validationPreview()) {
							<div class="preview-card" [class.invalid]="!validationPreview()!.isValid">
								<h4>Manifest Validation</h4>
								<p><strong>Status:</strong> {{ validationPreview()!.isValid ? '✓ Valid' : '✗ Invalid' }}</p>
								@if (validationPreview()!.errors.length > 0) {
									<ul class="error-list">
										@for (error of validationPreview()!.errors; track error) {
											<li>{{ error }}</li>
										}
									</ul>
								}
							</div>
						}

						@if (generationGitHubUrl(); as repoUrl) {
							<div class="success-card">
								<p><strong>Repository:</strong> <a [href]="repoUrl" target="_blank" rel="noopener">{{ repoUrl }}</a></p>
								<p><strong>Clone:</strong> <code>git clone -b {{ generationDefaultBranch() || 'develop' }} {{ repoUrl }}.git</code></p>
								@for (warning of generationWarnings(); track warning) {
									<p class="repo-warning"><mat-icon>info</mat-icon> {{ warning }}</p>
								}
							</div>
						}

						@if (generationError() || validationError()) {
							<div class="error-card">
								<p>{{ generationError() || validationError() }}</p>
							</div>
						}
					</mat-card-content>
				</mat-card>
			</form>

			<!-- Footer Actions -->
			<div class="wizard-footer">
				<div class="footer-actions">
					<button
						mat-stroked-button
						type="button"
						(click)="validateManifest()"
						[disabled]="form.invalid || isValidating() || isGenerating()"
					>
						{{ isValidating() ? 'Validating...' : 'Validate Manifest' }}
					</button>
					<button
						mat-raised-button
						color="primary"
						type="button"
						(click)="generateService()"
						[disabled]="form.invalid || !canGenerate() || isGenerating()"
					>
						{{ isGenerating() ? 'Generating...' : generateActionLabel() }}
					</button>
				</div>
			</div>
		</div>
	`,
	styles: [
		`
			.wizard-container {
				max-width: 1000px;
				margin: 0 auto;
				padding: 2rem 1rem;
				background: #fafbfc;
				min-height: 100vh;
			}

			.wizard-header {
				text-align: center;
				margin-bottom: 2rem;
			}

			.wizard-header h1 {
				font-size: 1.875rem;
				font-weight: 700;
				color: #0f172a;
				margin: 0;
			}

			.wizard-header p {
				font-size: 0.95rem;
				color: #64748b;
				margin: 0.5rem 0 0;
			}

			.wizard-progress-bar {
				margin-bottom: 2rem;
				padding: 1.5rem;
				background: #fff;
				border-radius: 0.75rem;
				box-shadow: 0 1px 2px rgba(0, 0, 0, 0.05);
			}

			.progress-track {
				display: grid;
				grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
				gap: 1rem;
			}

			.progress-node {
				display: flex;
				flex-direction: column;
				align-items: center;
				gap: 0.5rem;
				position: relative;
			}

			.progress-node.complete .node-circle {
				background: #10b981;
				color: #fff;
				font-weight: 700;
			}

			.progress-node.current .node-circle {
				background: #3b82f6;
				color: #fff;
				box-shadow: 0 0 0 4px rgba(59, 130, 246, 0.1);
			}

			.progress-node.future .node-circle {
				background: #e2e8f0;
				color: #94a3b8;
			}

			.node-circle {
				width: 32px;
				height: 32px;
				border-radius: 50%;
				display: flex;
				align-items: center;
				justify-content: center;
				font-size: 0.875rem;
				font-weight: 600;
				transition: all 0.2s ease;
			}

			.node-label {
				font-size: 0.75rem;
				font-weight: 500;
				color: #475569;
				text-align: center;
				line-height: 1.2;
			}

			.wizard-steps {
				display: flex;
				flex-direction: column;
				gap: 1.5rem;
				margin-bottom: 2rem;
			}

			.step-card {
				opacity: 0.5;
				pointer-events: none;
				transition: opacity 0.3s ease;
			}

			.step-card.active {
				opacity: 1;
				pointer-events: auto;
			}

			mat-card-header {
				margin-bottom: 1rem;
			}

			mat-card-title {
				font-size: 1.25rem;
				font-weight: 600;
				color: #0f172a;
				margin: 0;
			}

			mat-card-subtitle {
				font-size: 0.875rem;
				color: #64748b;
				margin-top: 0.25rem;
			}

			.info-grid {
				display: grid;
				grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
				gap: 1rem;
				margin-top: 1rem;
				padding-top: 1rem;
				border-top: 1px solid #e2e8f0;
			}

			.info-item {
				display: flex;
				flex-direction: column;
				gap: 0.25rem;
			}

			.info-item .label {
				font-size: 0.75rem;
				font-weight: 600;
				color: #64748b;
				text-transform: uppercase;
				letter-spacing: 0.05em;
			}

			.info-item .value {
				font-size: 0.95rem;
				font-weight: 500;
				color: #0f172a;
			}

			.family-switch {
				display: flex;
				gap: 0.75rem;
				margin-bottom: 1.5rem;
				flex-wrap: wrap;
			}

			.family-button {
				padding: 0.6rem 1rem;
				border: 2px solid #cbd5e1;
				border-radius: 0.5rem;
				background: #f8fafc;
				color: #475569;
				font-weight: 600;
				cursor: pointer;
				transition: all 0.2s ease;
			}

			.family-button.selected {
				border-color: #3b82f6;
				background: #dbeafe;
				color: #1e40af;
			}

			.build-types {
				display: grid;
				grid-template-columns: repeat(auto-fit, minmax(300px, 1fr));
				gap: 1.5rem;
			}

			.build-group h4 {
				font-size: 0.95rem;
				font-weight: 600;
				color: #0f172a;
				margin: 0 0 0.75rem;
			}

			.build-group.inactive h4 {
				color: #cbd5e1;
			}

			.type-options {
				display: flex;
				flex-direction: column;
				gap: 0.5rem;
			}

			.type-button {
				display: flex;
				flex-direction: column;
				align-items: flex-start;
				gap: 0.25rem;
				padding: 0.75rem;
				border: 1px solid #cbd5e1;
				border-radius: 0.5rem;
				background: #fff;
				cursor: pointer;
				transition: all 0.2s ease;
				text-align: left;
			}

			.type-button:hover:not(:disabled) {
				border-color: #94a3b8;
				background: #f1f5f9;
			}

			.type-button.selected {
				border-color: #3b82f6;
				background: #dbeafe;
			}

			.type-button.coming-soon {
				border-color: #cbd5e1;
				background: #f1f5f9;
				color: #94a3b8;
				cursor: not-allowed;
			}

			.type-label {
				font-weight: 600;
				font-size: 0.9rem;
				color: inherit;
			}

			.type-note {
				font-size: 0.75rem;
				color: #64748b;
			}

			.form-grid {
				display: flex;
				flex-direction: column;
				gap: 1rem;
			}

			.form-grid-2col {
				display: grid;
				grid-template-columns: repeat(2, minmax(0, 1fr));
				gap: 1rem;
				margin-bottom: 1rem;
			}

			.full-width {
				grid-column: 1 / -1;
			}

			.module-grid {
				display: grid;
				grid-template-columns: repeat(auto-fill, minmax(180px, 1fr));
				gap: 0.75rem;
				margin: 1rem 0;
			}

			.module-section-header {
				display: flex;
				align-items: center;
				gap: 0.5rem;
				margin: 1.5rem 0 0.25rem;
				font-size: 0.75rem;
				font-weight: 600;
				text-transform: uppercase;
				letter-spacing: 0.06em;
				color: #64748b;
			}

			.module-section-header:first-child {
				margin-top: 0;
			}

			.module-section-icon {
				font-size: 1rem;
				width: 1rem;
				height: 1rem;
				color: #64748b;
			}

			.module-section-header--platform {
				margin-top: 1.75rem;
			}

			.multi-tenancy-options {
				display: flex;
				gap: 1.5rem;
				margin-bottom: 0.5rem;
			}

			.step-hint {
				color: #64748b;
				font-size: 0.875rem;
				margin: 0 0 0.75rem;
			}

			.cloud-provider-row {
				display: flex;
				align-items: center;
				gap: 1rem;
				margin-bottom: 1.25rem;
				flex-wrap: wrap;
			}

			.cloud-provider-field {
				min-width: 200px;
			}

			.provider-override-hint {
				display: flex;
				align-items: center;
				gap: 0.35rem;
				font-size: 0.8rem;
				color: #f59e0b;
			}

			.provider-override-hint mat-icon {
				font-size: 1rem;
				width: 1rem;
				height: 1rem;
			}

			.module-button {
				display: flex;
				flex-direction: column;
				align-items: flex-start;
				gap: 0.25rem;
				padding: 0.75rem;
				border: 1px solid #cbd5e1;
				border-radius: 0.5rem;
				background: #fff;
				cursor: pointer;
				transition: all 0.2s ease;
				text-align: left;
				position: relative;
			}

			.module-button:disabled {
				opacity: 0.55;
				cursor: not-allowed;
			}

			.module-button:disabled:hover {
				border-color: #cbd5e1;
				background: #fff;
			}

			.module-button:hover {
				border-color: #94a3b8;
				background: #f8fafc;
			}

			.module-button.selected {
				border-color: #3b82f6;
				background: #dbeafe;
			}

			.module-label {
				font-weight: 600;
				font-size: 0.85rem;
				color: #0f172a;
			}

			.module-desc {
				font-size: 0.7rem;
				color: #64748b;
			}

			.module-badge {
				position: absolute;
				top: 0.25rem;
				right: 0.25rem;
				background: #059669;
				color: #fff;
				font-size: 0.6rem;
				padding: 0.15rem 0.35rem;
				border-radius: 999px;
				font-weight: 600;
			}

			.module-actions {
				display: flex;
				gap: 0.5rem;
				margin-top: 0.75rem;
			}

			.feature-section {
				margin-bottom: 2rem;
			}

			.section-title {
				display: flex;
				align-items: center;
				gap: 0.5rem;
				font-size: 0.95rem;
				font-weight: 600;
				color: #0f172a;
				margin: 0 0 1rem;
				text-transform: uppercase;
				letter-spacing: 0.05em;
			}

			.section-title mat-icon {
				font-size: 1.1rem;
				width: 1.1rem;
				height: 1.1rem;
			}

			.baseline-features {
				display: flex;
				flex-direction: column;
				gap: 0.75rem;
			}

			.feature-item {
				display: flex;
				align-items: flex-start;
				gap: 0.75rem;
				padding: 0.75rem;
				border: 1px solid #d1e7dd;
				border-radius: 0.5rem;
				background: #f0f9f6;
			}

			.feature-badge {
				flex-shrink: 0;
				width: 28px;
				height: 28px;
				display: flex;
				align-items: center;
				justify-content: center;
				border-radius: 50%;
				font-weight: 700;
				font-size: 0.9rem;
			}

			.feature-badge.success {
				background: #10b981;
				color: #fff;
			}

			.feature-info {
				display: flex;
				flex-direction: column;
				gap: 0.15rem;
			}

			.feature-name {
				font-weight: 600;
				font-size: 0.9rem;
				color: #0f172a;
			}

			.feature-desc {
				font-size: 0.8rem;
				color: #64748b;
			}

			.selectable-features,
			.conditional-features {
				display: flex;
				flex-direction: column;
				gap: 0.75rem;
			}

			.feature-checkbox {
				padding: 0.75rem;
				border: 1px solid #cbd5e1;
				border-radius: 0.5rem;
				background: #fff;
				transition: all 0.2s ease;
			}

			.feature-checkbox:has(input:checked) {
				border-color: #3b82f6;
				background: #dbeafe;
			}

			.feature-checkbox strong {
				display: block;
				font-size: 0.9rem;
				color: #0f172a;
				margin-bottom: 0.25rem;
			}

			.feature-checkbox p {
				font-size: 0.8rem;
				color: #64748b;
				margin: 0;
			}

			.settings-section {
				margin-bottom: 1.5rem;
				padding-bottom: 1.5rem;
				border-bottom: 1px solid #e2e8f0;
			}

			.settings-section:last-child {
				border-bottom: none;
			}

			.settings-section h4 {
				font-size: 0.95rem;
				font-weight: 600;
				color: #0f172a;
				margin: 0 0 0.75rem;
			}

			.repo-box {
				margin: 0.25rem 0 0.75rem 2rem;
				padding: 0.75rem 1rem;
				border: 1px solid #e2e8f0;
				border-radius: 0.5rem;
				background: #f8fafc;
			}

			.repo-name-field {
				width: min(100%, 520px);
			}

			.repo-status,
			.repo-preview,
			.repo-warning {
				display: flex;
				align-items: center;
				gap: 0.35rem;
				margin: 0.25rem 0;
				font-size: 0.875rem;
				color: #475569;
			}

			.repo-status.ok {
				color: #166534;
			}

			.repo-status.bad {
				color: #b91c1c;
			}

			.repo-status mat-icon,
			.repo-preview mat-icon,
			.repo-warning mat-icon {
				font-size: 18px;
				width: 18px;
				height: 18px;
			}

			.checkbox-row,
			.checkbox-col {
				display: flex;
				flex-direction: column;
				gap: 0.5rem;
			}

			.queue-builder {
				display: grid;
				grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
				gap: 1rem;
				margin-top: 0.75rem;
			}

			.queue-col {
				display: flex;
				flex-direction: column;
				gap: 0.5rem;
			}

			.queue-row {
				display: flex;
				gap: 0.5rem;
				align-items: center;
			}

			.queue-input {
				flex: 1;
			}

			.queue-chip-wrap {
				display: flex;
				gap: 0.4rem;
				flex-wrap: wrap;
			}

			.queue-chip {
				border: 1px solid #cbd5e1;
				background: #f8fafc;
				color: #0f172a;
				border-radius: 999px;
				padding: 0.3rem 0.6rem;
				font-size: 0.75rem;
				cursor: pointer;
				transition: all 0.2s ease;
			}

			.queue-chip:hover {
				background: #fee2e2;
				border-color: #ef4444;
			}

			.review-sections {
				display: flex;
				flex-direction: column;
				gap: 1.5rem;
			}

			.review-section h4 {
				font-size: 0.95rem;
				font-weight: 600;
				color: #0f172a;
				margin: 0 0 0.75rem;
			}

			.review-grid {
				display: grid;
				grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
				gap: 0.75rem;
			}

			.review-item {
				display: flex;
				flex-direction: column;
				gap: 0.25rem;
				padding: 0.75rem;
				border: 1px solid #e2e8f0;
				border-radius: 0.5rem;
				background: #f8fafc;
			}

			.review-item .label {
				font-size: 0.7rem;
				font-weight: 600;
				color: #64748b;
				text-transform: uppercase;
				letter-spacing: 0.05em;
			}

			.review-item .value {
				font-size: 0.9rem;
				color: #0f172a;
				font-weight: 500;
				word-break: break-word;
			}

			.review-all-defaults {
				display: flex;
				align-items: center;
				gap: 0.5rem;
				color: #4caf50;
				font-size: 0.85rem;
			}

			.review-all-defaults mat-icon {
				font-size: 16px;
				width: 16px;
				height: 16px;
			}

			.review-infra-group {
				margin-bottom: 0.5rem;
			}

			.review-infra-group-label {
				font-size: 0.75rem;
				font-weight: 600;
				text-transform: uppercase;
				color: #64748b;
				letter-spacing: 0.5px;
			}

			.review-infra-items {
				display: flex;
				flex-wrap: wrap;
				gap: 0.5rem;
				margin-top: 0.25rem;
			}

			.review-infra-item {
				font-size: 0.8rem;
				padding: 2px 8px;
				border-radius: 4px;
				background: #f1f5f9;
			}

			.review-infra-item.non-default {
				background: #e3f2fd;
				color: #1565c0;
			}

			.preview-card {
				border: 1px solid #d1e7dd;
				border-radius: 0.5rem;
				padding: 1rem;
				margin-top: 1rem;
				background: #f0f9f6;
			}

			.preview-card.invalid {
				border-color: #f87171;
				background: #fef2f2;
			}

			.preview-card h4 {
				margin: 0 0 0.5rem;
				font-size: 0.95rem;
				font-weight: 600;
				color: #0f172a;
			}

			.preview-card p {
				margin: 0.25rem 0;
				font-size: 0.9rem;
				color: #0f172a;
			}

			.error-list {
				list-style: none;
				margin: 0.5rem 0 0;
				padding: 0;
			}

			.error-list li {
				font-size: 0.85rem;
				color: #dc2626;
				margin: 0.25rem 0;
				padding-left: 1.25rem;
				position: relative;
			}

			.error-list li:before {
				content: '✗';
				position: absolute;
				left: 0;
				font-weight: 700;
			}

			.success-card {
				border: 1px solid #d1e7dd;
				border-radius: 0.5rem;
				padding: 1rem;
				margin-top: 1rem;
				background: #f0f9f6;
			}

			.success-card p {
				margin: 0;
				font-size: 0.9rem;
				color: #0f172a;
			}

			.success-card a {
				color: #0f766e;
				font-weight: 600;
				text-decoration: none;
			}

			.success-card a:hover {
				text-decoration: underline;
			}

			.error-card {
				border: 1px solid #f87171;
				border-radius: 0.5rem;
				padding: 1rem;
				margin-top: 1rem;
				background: #fef2f2;
			}

			.error-card p {
				margin: 0;
				font-size: 0.9rem;
				color: #dc2626;
				font-weight: 500;
			}

			.loading-hint {
				color: #64748b;
				font-size: 0.875rem;
				margin: 0.5rem 0;
			}

			.wizard-footer {
				position: sticky;
				bottom: 0;
				background: #fff;
				border-top: 1px solid #e2e8f0;
				padding: 1rem 2rem;
				display: flex;
				justify-content: center;
			}

			.footer-actions {
				display: flex;
				gap: 1rem;
				justify-content: center;
			}

			@media (max-width: 768px) {
				.wizard-container {
					padding: 1rem;
				}

				.progress-track {
					grid-template-columns: repeat(2, 1fr);
				}

				.node-label {
					font-size: 0.65rem;
				}

				.build-types {
					grid-template-columns: 1fr;
				}

				.form-grid-2col {
					grid-template-columns: 1fr;
				}

				.module-grid {
					grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));
				}

				.review-grid {
					grid-template-columns: 1fr;
				}

				.queue-builder {
					grid-template-columns: 1fr;
				}

				.wizard-footer {
					padding: 1rem;
				}

				.footer-actions {
					flex-direction: column;
					width: 100%;
				}

				.footer-actions button {
					width: 100%;
				}
			}
		`,
	],
})
export class GenerationWizardV2Component {
	private readonly fb = inject(FormBuilder);
	private readonly route = inject(ActivatedRoute);
	private readonly generationApiService = inject(GENERATION_API_SERVICE) as IGenerationApiService;
	private readonly verticalApiService = inject(VERTICAL_API_SERVICE) as IVerticalApiService;
	private readonly modulesApiService = inject(MODULES_API_SERVICE) as IModulesApiService;

	readonly serviceCategories: ServiceCategory[] = ['Backend Service', 'Frontend App', 'Identity Infrastructure'];
	readonly buildTypeOptions: BuildTypeOption[] = [
        { label: 'Identity Token Enrichment', value: 'IdentityTokenEnrichment', category: 'Identity Infrastructure', live: true, note: 'AWS Lambda' },
		{ label: 'REST API', value: 'RestApi', category: 'Backend Service', live: true, note: 'Live now' },
		{ label: 'GraphQL', value: 'GraphQL', category: 'Backend Service', live: true, note: 'Live now' },
		{ label: 'gRPC', value: 'Grpc', category: 'Backend Service', live: true, note: 'Live now' },
		{ label: 'Shell App', value: 'AngularShell', category: 'Frontend App', live: true, note: 'Live now' },
		{ label: 'Micro Frontend (MFE)', value: 'AngularMfe', category: 'Frontend App', live: true, note: 'Live now' },
		{ label: 'Monolithic App', value: 'Monolithic', category: 'Frontend App', live: true, note: 'Live now' },
	];

	readonly backendTypeOptions = this.buildTypeOptions.filter((option) => option.category === 'Backend Service');
	readonly frontendTypeOptions = this.buildTypeOptions.filter((option) => option.category === 'Frontend App');

	readonly form = this.fb.nonNullable.group({
		verticalSlug: ['', Validators.required],
		serviceCategory: ['Backend Service' as ServiceCategory],
		name: ['', [Validators.required, Validators.pattern(/^[a-z0-9]+(?:-[a-z0-9]+)*$/)]],
		displayName: ['', Validators.required],
		description: ['', [Validators.required, Validators.minLength(10)]],
		version: ['1.0.0', Validators.required],
		type: ['RestApi' as BuildTypeOption['value']],
		publishQueueInput: [''],
		subscribeQueueInput: [''],
        initialTenantId: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [trimmedPattern(/^(?!00000000-0000-0000-0000-000000000000$)[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i)] }),
		useDatabase: [false],
		databaseEngine: [''],
		databaseSchema: [''],
		deployInfrastructure: [false],
		pushToGitHub: [true],
		downloadZip: [false],
		repositoryName: [''],
		authenticationEnabled: [true],
		secretsManagementEnabled: [false],
		resilienceEnabled: [false],
		rateLimitingEnabled: [false],
		auditLoggingEnabled: [false],
		piiClassificationEnabled: [false],
		outputCachingEnabled: [false],
		cloudProvider: ['AWS'],
        tokenRegion: new FormControl({ value: 'us-east-1', disabled: true }, { nonNullable: true, validators: [trimmedPattern(/^[a-z]{2}(?:-[a-z]+)+-\d+$/)] }),
        tokenUserPoolId: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [trimmedPattern(COGNITO_POOL_ID_PATTERN)] }),
		// Cognito (Step 5). The detail fields stay disabled, so they are ignored by form validation, until the tile is selected.
        angularAuthProvider: new FormControl<'Cognito'>('Cognito', { nonNullable: true }),
        angularUserPoolId: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [trimmedPattern(COGNITO_POOL_ID_PATTERN)] }),
        angularClientId: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [trimmedPattern(/^[A-Za-z0-9_+]{1,128}$/)] }),
        angularDomain: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [Validators.required, angularBrowserUrlValidator('domain')] }),
        angularScopes: new FormControl({ value: 'openid email profile', disabled: true }, { nonNullable: true, validators: [Validators.required, angularScopesValidator] }),
        angularRedirectUri: new FormControl({ value: 'http://localhost:4201/auth/callback', disabled: true }, { nonNullable: true, validators: [Validators.required, angularBrowserUrlValidator('callback')] }),
        angularLogoutUri: new FormControl({ value: 'http://localhost:4201/login', disabled: true }, { nonNullable: true, validators: [Validators.required, angularBrowserUrlValidator('logout')] }),
		cognitoEnabled: [false],
		cognitoUserPoolId: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [trimmedPattern(COGNITO_POOL_ID_PATTERN)] }),
		cognitoClientIds: new FormControl({ value: '', disabled: true }, { nonNullable: true, validators: [cognitoClientIdsValidator] }),
		cognitoAdminGroup: new FormControl({ value: 'Admin', disabled: true }, { nonNullable: true, validators: [trimmedPattern(COGNITO_GROUP_PATTERN)] }),
		cognitoAllowApiKey: new FormControl({ value: false, disabled: true }, { nonNullable: true }),
	});

	/** Nested FormGroup for infrastructure toggle options */
	readonly infraOptionsForm = new FormGroup<InfraOptionsFormControls>({
		mtlsEnabled: new FormControl<boolean>({ value: INFRA_OPTIONS_DEFAULTS.mtlsEnabled, disabled: true }, { nonNullable: true }),
		retryEnabled: new FormControl<boolean>(INFRA_OPTIONS_DEFAULTS.retryEnabled, { nonNullable: true }),
		serilogEnabled: new FormControl<boolean>(INFRA_OPTIONS_DEFAULTS.serilogEnabled, { nonNullable: true }),
		openTelemetryEnabled: new FormControl<boolean>(INFRA_OPTIONS_DEFAULTS.openTelemetryEnabled, { nonNullable: true }),
		correlationIdEnabled: new FormControl<boolean>(INFRA_OPTIONS_DEFAULTS.correlationIdEnabled, { nonNullable: true }),
		prometheusEnabled: new FormControl<boolean>({ value: INFRA_OPTIONS_DEFAULTS.prometheusEnabled, disabled: true }, { nonNullable: true }),
		multiTenancy: new FormControl<boolean>(INFRA_OPTIONS_DEFAULTS.multiTenancy, { nonNullable: true }),
		fluentValidationEnabled: new FormControl<boolean>(INFRA_OPTIONS_DEFAULTS.fluentValidationEnabled, { nonNullable: true }),
		backgroundJobProvider: new FormControl<string | null>({ value: INFRA_OPTIONS_DEFAULTS.backgroundJobProvider, disabled: true }),
		pdfEnabled: new FormControl<boolean>({ value: INFRA_OPTIONS_DEFAULTS.pdfEnabled, disabled: true }, { nonNullable: true }),
		templateEngineEnabled: new FormControl<boolean>({ value: INFRA_OPTIONS_DEFAULTS.templateEngineEnabled, disabled: true }, { nonNullable: true }),
	}, {
		validators: [
			infraOptionsValidator(
				() => this.form.controls.useDatabase.value,
				() => ({
					cognitoEnabled: this.form.controls.cognitoEnabled.value,
					allowApiKey: this.form.controls.cognitoEnabled.value && this.form.controls.cognitoAllowApiKey.value,
				}),
			),
		],
	});

	/** Whether a database is configured (derived from Deployment Settings) */
	readonly databaseConfigured = computed(() => this.form.controls.useDatabase.value);

	/** Infrastructure review summary for the review step */
	readonly infraReviewSummary = computed(() => getInfraReviewSummary(this.infraOptionsForm.getRawValue()));

	readonly verticals = signal<VerticalSummaryResponse[]>([]);
	readonly selectedVertical = signal<VerticalSummaryResponse | null>(null);
	readonly isLoadingVerticals = signal(false);
	readonly availableModules = signal<GenesisModule[]>([]);
	readonly selectedModules = signal<string[]>([]);
	readonly isLoadingModules = signal(false);
	readonly availableCanvasModules = signal<CanvasModule[]>([]);
	readonly selectedCanvasModules = signal<string[]>([]);
	readonly isLoadingCanvasModules = signal(false);
	readonly publishQueues = signal<string[]>([]);
	readonly subscribeQueues = signal<string[]>([]);

	/** Cloud-provider-specific Genesis modules (AWS services) */
	readonly cloudModules = computed(() => this.availableModules().filter(m => !m.isCloudAgnostic && !PLATFORM_CAPABILITY_MODULES.has(m.name)));

	/** Cloud-agnostic platform modules */
	readonly platformModules = computed(() => this.availableModules().filter(m => m.isCloudAgnostic || PLATFORM_CAPABILITY_MODULES.has(m.name)));

	readonly isEntitlementsSelected = computed(() => this.selectedModules().includes('Entitlements'));
	readonly isFrappeSelected = computed(() => this.selectedModules().includes('Frappe'));
	readonly frappeCloudUrl = signal('');
	readonly frappeSecretArn = signal('');

	/** Only the site address and the secret reference are sent. The key and secret stay in Secrets Manager. */
	private frappePayload(): GenerationFrappeConfig | string {
		const cloudUrl = this.frappeCloudUrl().trim();
		const secretArn = this.frappeSecretArn().trim();
		try {
			const parsed = new URL(cloudUrl);
			if (parsed.protocol !== 'https:') return 'The Frappe cloud URL must start with https://.';
		} catch {
			return 'Enter a valid Frappe cloud URL.';
		}
		if (!/^arn:aws:secretsmanager:[a-z0-9-]+:\d{12}:secret:.+$/.test(secretArn)) {
			return 'Enter the Frappe API secret ARN from Secrets Manager.';
		}
		return { cloudUrl, secretArn };
	}
	/** Plain method, not computed: the form value is not a signal, so a computed would never refresh. */
	isMonolithicSelected(): boolean {
		return this.form.controls.type.value === 'Monolithic';
	}
	readonly includeEntitlementsScreen = signal(false);
	/** The catalog is needed by the API print (Entitlements module) or by the Angular UI print (screen opt-in). */
	readonly entitlementModules = signal<{ key: string; displayName: string }[]>([]);
	readonly entitlementFeatures = signal<{ key: string; moduleKey: string; displayName: string }[]>([]);

	addEntitlementModule(): void {
		this.entitlementModules.update(list => [...list, { key: '', displayName: '' }]);
	}

	updateEntitlementModule(index: number, field: 'key' | 'displayName', value: string): void {
		this.entitlementModules.update(list => list.map((item, i) => (i === index ? { ...item, [field]: value } : item)));
	}

	removeEntitlementModule(index: number): void {
		this.entitlementModules.update(list => list.filter((_, i) => i !== index));
	}

	addEntitlementFeature(): void {
		this.entitlementFeatures.update(list => [...list, { key: '', moduleKey: '', displayName: '' }]);
	}

	updateEntitlementFeature(index: number, field: 'key' | 'moduleKey' | 'displayName', value: string): void {
		this.entitlementFeatures.update(list => list.map((item, i) => (i === index ? { ...item, [field]: value } : item)));
	}

	removeEntitlementFeature(index: number): void {
		this.entitlementFeatures.update(list => list.filter((_, i) => i !== index));
	}

	/** Returns the catalog, or the first problem found, so the user sees what to fix before generation. */
	private entitlementsPayload(): GenerationEntitlementsConfig | string {
		const modules = this.entitlementModules().map(module => ({ key: module.key.trim(), displayName: module.displayName.trim() }));
		const features = this.entitlementFeatures().map(feature => ({
			key: feature.key.trim(),
			moduleKey: feature.moduleKey.trim(),
			displayName: feature.displayName.trim(),
		}));
		if (modules.length === 0) return 'Add at least one entitlement module.';
		if (modules.some(module => !module.key || !module.displayName)) return 'Every entitlement module needs a key and a display name.';
		const moduleKeys = new Set(modules.map(module => module.key));
		if (moduleKeys.size !== modules.length) return 'Entitlement module keys must be unique.';
		if (features.some(feature => !feature.key || !feature.displayName)) return 'Every entitlement feature needs a key and a display name.';
		const unknown = features.find(feature => !moduleKeys.has(feature.moduleKey));
		if (unknown) return `Feature '${unknown.key}' must belong to a module listed above.`;
		return { modules, features };
	}

    wizardSteps(): readonly string[] {
        const steps = ['Select Vertical', 'Infrastructure', 'Choose Build Type', 'Service Details', this.isTokenEnrichmentSelected() ? 'Token Enrichment' : 'Platform Capabilities'];
        if (this.isBackendTypeSelected()) steps.push('Cloud Services', 'Production Readiness');
        else if (this.form.controls.type.value === 'Monolithic') steps.push('Authentication');
        return [...steps, 'Deployment Settings', 'Review & Generate'];
    }

    stepNumber(label: string): number {
        return this.wizardSteps().indexOf(label) + 1;
    }
	readonly activeStep = signal(0);

	/** Press Infra environment checked in the Infrastructure step. */
	readonly pressInfraEnvironment = signal<PressInfraEnvironment>('dev');
	readonly usePressInfraIdentity = signal(false);
	/** "Deploy from main?" confirmation; off until the operator opts in. */
	readonly deployFromMain = signal(false);
	/** Latest Press Infra check result, or null while checking or when the check failed. */
	readonly pressInfraStatus = signal<PressInfraStatus | null>(null);

	onPressInfraStatus(status: PressInfraStatus | null): void {
		this.pressInfraStatus.set(status);
		this.syncPressInfraIdentityControls();
		// The print's values may change, so an earlier validation no longer applies.
		this.validationPreview.set(null);
	}

	/** Forge writes the repository's deployment settings (and can confirm deploy-from-main) only in this case. */
	deploymentSettingsSelected(): boolean {
		return selectedDeploymentEnvironment(this.form.controls.pushToGitHub.value, this.form.controls.verticalSlug.value,
			this.pressInfraEnvironment(), this.pressInfraStatus());
	}

	setUsePressInfraIdentity(enabled: boolean): void {
		this.usePressInfraIdentity.set(enabled);
		this.syncPressInfraIdentityControls();
		this.validationPreview.set(null);
	}

	/** Press Infra values are applied to REST API prints when the selected environment is onboarded. */
	usesPressInfra(): boolean {
		const status = this.pressInfraStatus();
		return this.form.controls.type.value === 'RestApi' && status?.status === 'Onboarded' && !!status.usageTableName;
	}

	usesPressInfraIdentity(): boolean {
		const type = this.form.controls.type.value;
		return (type === 'RestApi' || type === 'Monolithic') && this.usePressInfraIdentity();
	}

	private syncPressInfraIdentityControls(): void {
		const type = this.form.controls.type.value;
		const fromInfra = this.usesPressInfraIdentity();
		const restControls = [this.form.controls.cognitoUserPoolId, this.form.controls.cognitoClientIds,
			this.form.controls.cognitoAdminGroup, this.form.controls.initialTenantId];
		const angularControls = [this.form.controls.angularUserPoolId, this.form.controls.angularClientId, this.form.controls.angularDomain];
		for (const control of restControls) {
			if (type === 'RestApi' && !fromInfra) control.enable({ emitEvent: false });
			else control.disable({ emitEvent: false });
		}
		for (const control of angularControls) {
			if (type === 'Monolithic' && !fromInfra && this.form.controls.angularAuthProvider.value === 'Cognito') control.enable({ emitEvent: false });
			else control.disable({ emitEvent: false });
		}
	}

	reviewPressInfraSummary(): string {
		const status = this.pressInfraStatus();
		if (!status) return 'Not checked';
		if (this.usesPressInfra()) return `${status.domain} (${status.environment}) · usage table ${status.usageTableName}`;
		if (status.status === 'Onboarded') return `${status.domain} (${status.environment}) · not used by this build type`;
		return `${status.environment}: not onboarded · default values`;
	}

	/** The user confirmed the Cognito prerequisites for Multi-Tenancy (they live outside the generated service). */
	readonly tenancyPrerequisitesAcknowledged = signal(false);

	readonly isValidating = signal(false);
	readonly isGenerating = signal(false);
	readonly validationPreview = signal<ValidationPreviewResult | null>(null);
	readonly validationError = signal<string | null>(null);
	readonly generationError = signal<string | null>(null);
	readonly generationGitHubUrl = signal<string | null>(null);
	readonly generationDefaultBranch = signal<string | null>(null);
	readonly generationWarnings = signal<string[]>([]);

	// Source code: the Forge GitHub organization and the repository name check (docs/FORGE_GITHUB_STUDIO_SPEC.md).
	private readonly gitHubApi = inject(GitHubApiService);
	readonly gitHubSettings = signal<GitHubSettings>(DEFAULT_GITHUB_SETTINGS);
	readonly repositoryAvailability = signal<RepositoryAvailability | null>(null);
	readonly repositoryChecking = signal(false);
	readonly repositoryCheckError = signal<string | null>(null);
	/** Once the user types a name, changing the vertical or build type no longer replaces it. */
	readonly repositoryNameEdited = signal(false);
	readonly repositoryStatus = computed<'checking' | 'available' | 'taken' | 'invalid' | 'error'>(() => {
		if (this.repositoryChecking()) return 'checking';
		if (this.repositoryCheckError()) return 'error';
		const result = this.repositoryAvailability();
		if (!result) return 'checking';
		if (!result.valid) return 'invalid';
		return result.available ? 'available' : 'taken';
	});
	readonly generatedZipFileName = signal<string | null>(null);
	readonly generatedAt = signal<string | null>(null);

	constructor() {
		const routeSlug = this.route.snapshot.paramMap.get('slug')?.trim() ?? '';
		if (routeSlug) {
			this.form.controls.verticalSlug.setValue(routeSlug, { emitEvent: false });
		}

		this.syncRequiredTenancy();
		this.loadVerticals(routeSlug);
		this.loadModules();
		this.loadCanvasModules();

		this.form.controls.verticalSlug.valueChanges.subscribe((slug) => {
			this.applyVerticalSelection(slug);
		});

		// Cloud services are AWS-only: drop hidden AWS selections when switching provider.
		this.form.controls.cloudProvider.valueChanges.subscribe((provider) => {
			if (provider !== 'AWS') {
				this.clearCloudModules();
			}
		});

		this.form.controls.cognitoAllowApiKey.valueChanges.subscribe(() => this.infraOptionsForm.updateValueAndValidity());

		// Switching tenancy off clears the prerequisite acknowledgment, so it must be given again if re-enabled.
		this.infraOptionsForm.controls.multiTenancy.valueChanges.subscribe((enabled) => {
			if (!enabled) {
				this.tenancyPrerequisitesAcknowledged.set(false);
			}
		});

		this.gitHubApi
			.getSettings()
			.pipe(catchError(() => of(DEFAULT_GITHUB_SETTINGS)))
			.subscribe((settings) => this.gitHubSettings.set(settings));

		// Suggest <vertical>-bff / -ui / -token-enrichment until the user types their own name (spec G6).
		merge(this.form.controls.verticalSlug.valueChanges, this.form.controls.type.valueChanges)
			.pipe(startWith(null))
			.subscribe(() => {
				if (this.repositoryNameEdited()) return;
				const slug = this.form.controls.verticalSlug.value.trim();
				const type = this.form.controls.type.value;
				const suggestion = slug ? `${slug}-${repositoryPartFor(type)}` : '';
				if (suggestion !== this.form.controls.repositoryName.value) {
					this.form.controls.repositoryName.setValue(suggestion);
				}
			});

		// Live name check against GitHub, only while "Push to GitHub" is ticked.
		merge(this.form.controls.repositoryName.valueChanges, this.form.controls.pushToGitHub.valueChanges)
			.pipe(
				startWith(null),
				map(() => (this.form.controls.pushToGitHub.value ? this.form.controls.repositoryName.value.trim() : null)),
				distinctUntilChanged(),
				tap(() => {
					this.repositoryChecking.set(true);
					this.repositoryCheckError.set(null);
				}),
				debounceTime(400),
				switchMap((name) => {
					if (name === null) return of(null);
					const problem = repositoryNameProblem(name);
					if (problem) {
						return of<RepositoryAvailability>({ name, valid: false, available: false, reason: problem, url: '' });
					}
					return this.gitHubApi.checkAvailability(name).pipe(
						catchError(() => {
							this.repositoryCheckError.set('Could not check the name with GitHub. Try again in a moment.');
							return of(null);
						}),
					);
				}),
			)
			.subscribe((result) => {
				this.repositoryChecking.set(false);
				this.repositoryAvailability.set(result);
			});

		this.form.controls.useDatabase.valueChanges.subscribe((enabled) => {
			if (!enabled) {
				this.form.controls.databaseEngine.setValue('', { emitEvent: false });
				this.form.controls.databaseSchema.setValue('', { emitEvent: false });
			} else if (!this.form.controls.databaseEngine.value) {
				// PostgreSQL is the only supported engine, so preselect it.
				this.form.controls.databaseEngine.setValue('postgresql', { emitEvent: false });
			}
		});

        this.form.controls.angularAuthProvider.valueChanges.subscribe(() => {
			this.syncAngularAuthControls();
			this.syncPressInfraIdentityControls();
		});
        this.form.controls.type.valueChanges.subscribe(() => {
            this.syncAngularAuthControls(); this.syncRequiredTenancy();
			this.syncPressInfraIdentityControls();
            for (const control of [this.form.controls.tokenRegion, this.form.controls.tokenUserPoolId]) {
                if (this.isTokenEnrichmentSelected()) control.enable({ emitEvent: false });
                else control.disable({ emitEvent: false });
            }
        });

		this.form.valueChanges.subscribe(() => {
			this.validationPreview.set(null);
			this.validationError.set(null);
			this.generationError.set(null);
		});
	}

	selectBuildType(type: BuildTypeOption['value']): void {
        if (type === 'IdentityTokenEnrichment' && this.selectedVertical()?.cloudProvider !== 'AWS') return;
        if (type === 'IdentityTokenEnrichment') {
            this.form.controls.cloudProvider.setValue('AWS', { emitEvent: false });
            this.form.controls.deployInfrastructure.setValue(false, { emitEvent: false });
        }
		const option = this.buildTypeOptions.find((item) => item.value === type);
		if (!option || !option.live) return;

		this.form.controls.serviceCategory.setValue(option.category, { emitEvent: false });
		this.form.controls.type.setValue(type);

		// Cognito settings are only supported for REST API services.
		if (type !== 'RestApi') {
			this.disableCognito();
		}

		if (option.category !== 'Backend Service') {
			this.clearModules();
			this.form.controls.useDatabase.setValue(false);
			this.publishQueues.set([]);
			this.subscribeQueues.set([]);
			this.form.controls.publishQueueInput.setValue('');
			this.form.controls.subscribeQueueInput.setValue('');
			this.syncCanvasModulesToType(type);
		} else {
			this.clearCanvasModules();
		}
	}

	selectServiceCategory(category: ServiceCategory): void {
		if (this.form.controls.serviceCategory.value === category) return;

		this.form.controls.serviceCategory.setValue(category);
		const nextOption = this.buildTypeOptions.find((option) => option.category === category && option.live);
		if (nextOption) this.selectBuildType(nextOption.value);
	}

	isTypeCategoryActive(category: ServiceCategory): boolean {
		return this.form.controls.serviceCategory.value === category;
	}

	isTypeOptionDisabled(option: BuildTypeOption): boolean {
		return !option.live || !this.isTypeCategoryActive(option.category);
	}

	completedStepIndex(): number {
		// Indexes come from wizardSteps(), so inserting a step does not shift them. The Infrastructure step is informational.
		if (!this.form.controls.verticalSlug.value.trim()) return this.stepNumber('Select Vertical') - 1;
		if (!this.form.controls.type.value) return this.stepNumber('Choose Build Type') - 1;
		if (!this.form.controls.name.valid || !this.form.controls.displayName.valid || !this.form.controls.description.valid) return this.stepNumber('Service Details') - 1;
		if (this.isBackendTypeSelected() && this.form.controls.useDatabase.value && (!this.form.controls.databaseEngine.value.trim() || !this.form.controls.databaseSchema.value.trim())) return this.stepNumber('Deployment Settings') - 1;
		if (!this.canGenerate()) return this.stepNumber('Review & Generate') - 1;
		return this.wizardSteps().length;
	}

	isBackendTypeSelected(): boolean {
		return ['RestApi', 'GraphQL', 'Grpc'].includes(this.form.controls.type.value);
	}

    isTokenEnrichmentSelected(): boolean {
        return this.form.controls.type.value === 'IdentityTokenEnrichment';
    }

	isCanvasTypeSelected(): boolean {
		return ['AngularShell', 'AngularMfe', 'Monolithic'].includes(this.form.controls.type.value);
	}

	canGenerate(): boolean {
		// Cognito setup cannot be checked from here, so Multi-Tenancy needs an explicit acknowledgment.
		if (this.isBackendTypeSelected() && this.infraOptionsForm.controls.multiTenancy.value && !this.tenancyPrerequisitesAcknowledged()) {
			return false;
		}

		const push = this.form.controls.pushToGitHub.value;
		const zip = this.form.controls.downloadZip.value;
		if (!push && !zip) return false;
		if (push && this.repositoryStatus() !== 'available') return false;

		return this.validationPreview()?.isValid === true;
	}

	generateActionLabel(): string {
		const push = this.form.controls.pushToGitHub.value;
		const zip = this.form.controls.downloadZip.value;
		if (push && zip) return 'Generate + Push + ZIP';
		return push ? 'Generate + Push' : 'Generate ZIP';
	}

	selectedBuildTypeLabel(): string {
		const selected = this.buildTypeOptions.find((option) => option.value === this.form.controls.type.value);
		return selected?.label ?? this.form.controls.type.value;
	}

	serviceNameHint(): string {
		if (this.form.controls.type.value === 'AngularShell') return 'Kebab-case, must end with -shell.';
		if (this.form.controls.type.value === 'AngularMfe') return 'Kebab-case, must not end with -shell or -service.';
		return 'Kebab-case only, e.g. intake-service';
	}

	modulesStepTitle(): string {
		if (this.form.controls.type.value === 'AngularShell') return 'Canvas Modules (Shell)';
		if (this.form.controls.type.value === 'AngularMfe') return 'Canvas Modules (Micro Frontend)';
		if (this.form.controls.type.value === 'Monolithic') return 'Canvas Modules (Monolithic)';
		return 'Platform Capabilities (Backend)';
	}

	reviewModulesLabel(): string {
		return this.isCanvasTypeSelected() ? 'Canvas Modules' : 'Genesis Modules';
	}

	reviewModulesSummary(): string {
		if (this.isCanvasTypeSelected()) {
			const modules = this.selectedCanvasModules();
			return modules.length > 0 ? modules.join(', ') : 'No modules';
		}
		if (!this.isBackendTypeSelected()) return 'N/A';
		const modules = this.selectedModules();
		return modules.length > 0 ? modules.join(', ') : 'No modules';
	}

	reviewDatabaseSummary(): string {
		if (!this.isBackendTypeSelected()) return 'N/A';
		if (!this.form.controls.useDatabase.value) return 'Not included';
		const engine = this.form.controls.databaseEngine.value || '?';
		const schema = this.form.controls.databaseSchema.value || '?';
		return `${engine} / ${schema}`;
	}

	reviewGitHubSummary(): string {
		const parts: string[] = [];
		if (this.form.controls.pushToGitHub.value) {
			parts.push(`New repository ${this.gitHubSettings().organization}/${this.form.controls.repositoryName.value.trim()}`);
		}
		if (this.form.controls.downloadZip.value) parts.push('ZIP download');
		return parts.length > 0 ? parts.join(' + ') : 'Nothing selected';
	}

	reviewQueuesSummary(): string {
		if (!this.isBackendTypeSelected()) return 'N/A';
		const publish = this.publishQueues();
		const subscribe = this.subscribeQueues();
		if (publish.length === 0 && subscribe.length === 0) return 'None';
		const parts: string[] = [];
		if (publish.length > 0) parts.push(`Pub: ${publish.join(',')}`);
		if (subscribe.length > 0) parts.push(`Sub: ${subscribe.join(',')}`);
		return parts.join(' | ');
	}

	toggleModule(name: string): void {
		const current = this.selectedModules();
		this.selectedModules.set(current.includes(name) ? current.filter((m) => m !== name) : [...current, name]);
	}

	isModuleSelected(name: string): boolean {
		return this.selectedModules().includes(name);
	}

	toggleCanvasModule(name: string): void {
		const current = this.selectedCanvasModules();
		this.selectedCanvasModules.set(current.includes(name) ? current.filter((m) => m !== name) : [...current, name]);
	}

	isCanvasModuleSelected(name: string): boolean {
		return this.selectedCanvasModules().includes(name);
	}

	selectAllModules(): void {
		this.selectedModules.set(this.availableModules().map((m) => m.name));
	}

	selectAllPlatformModules(): void {
		const platformNames = this.platformModules().map((m) => m.name);
		const current = this.selectedModules();
		const merged = [...new Set([...current, ...platformNames])];
		this.selectedModules.set(merged);
	}

	selectAllCloudModules(): void {
		const cloudNames = this.cloudModules().map((m) => m.name);
		const current = this.selectedModules();
		const merged = [...new Set([...current, ...cloudNames])];
		this.selectedModules.set(merged);
		this.form.controls.secretsManagementEnabled.setValue(true);
	}

	clearCloudModules(): void {
		const cloudNames = new Set(this.cloudModules().map((m) => m.name));
		this.selectedModules.set(this.selectedModules().filter((n) => !cloudNames.has(n)));
		this.form.controls.secretsManagementEnabled.setValue(false);
		this.disableCognito();
	}

    private syncAngularAuthControls(): void {
      const enabled = this.form.controls.type.value === 'Monolithic' && this.form.controls.angularAuthProvider.value === 'Cognito';
      for (const control of [this.form.controls.angularUserPoolId, this.form.controls.angularClientId,
        this.form.controls.angularDomain, this.form.controls.angularScopes, this.form.controls.angularRedirectUri,
        this.form.controls.angularLogoutUri]) {
        if (enabled) control.enable({ emitEvent: false });
        else control.disable({ emitEvent: false });
      }
    }

    newTenantId(): string { return crypto.randomUUID(); }

    private syncRequiredTenancy(): void {
        const rest = this.form.controls.type.value === 'RestApi';
        this.infraOptionsForm.controls.multiTenancy.setValue(rest, { emitEvent: false });
        if (rest) {
            this.form.controls.initialTenantId.enable({ emitEvent: false });
            this.form.controls.useDatabase.setValue(true, { emitEvent: false });
            this.form.controls.useDatabase.disable({ emitEvent: false });
            this.form.controls.databaseEngine.setValue('postgresql', { emitEvent: false });
            this.setCognitoEnabled(true);
        } else {
            this.form.controls.initialTenantId.disable({ emitEvent: false });
            this.form.controls.useDatabase.enable({ emitEvent: false });
        }
        this.infraOptionsForm.updateValueAndValidity();
    }

	toggleCognito(): void {
		this.setCognitoEnabled(!this.form.controls.cognitoEnabled.value);
	}

	/** Switches Cognito off (and its fields out of validation). Typed values are kept in case it is turned on again. */
	private disableCognito(): void {
		this.setCognitoEnabled(false);
	}

	private setCognitoEnabled(enabled: boolean): void {
        if (this.form.controls.type.value === 'RestApi') enabled = true;
		this.form.controls.cognitoEnabled.setValue(enabled);

		for (const control of [
			this.form.controls.cognitoUserPoolId,
			this.form.controls.cognitoClientIds,
			this.form.controls.cognitoAdminGroup,
			this.form.controls.cognitoAllowApiKey,
		]) {
			if (enabled) {
				control.enable({ emitEvent: false });
			} else {
				control.disable({ emitEvent: false });
			}
		}

        this.form.controls.cognitoAllowApiKey.setValue(false, { emitEvent: false });
        this.form.controls.cognitoAllowApiKey.disable({ emitEvent: false });
        this.syncPressInfraIdentityControls();
		// Multi-Tenancy depends on the authentication choice, so re-check it.
		this.infraOptionsForm.updateValueAndValidity();
	}

	reviewAuthSummary(): string {
        if (this.form.controls.type.value === 'Monolithic') return this.form.controls.angularAuthProvider.value;
		if (!this.form.controls.cognitoEnabled.value) return 'API key';

		const ids = parseCognitoClientIds(this.form.controls.cognitoClientIds.value);
		const mode = this.form.controls.cognitoAllowApiKey.value ? 'Cognito + API key' : 'Cognito';
		return `${mode} (${ids.length} app client${ids.length === 1 ? '' : 's'})`;
	}

	toggleSecretsManagement(): void {
		const control = this.form.controls.secretsManagementEnabled;
		control.setValue(!control.value);
	}

	selectAllCanvasModules(): void {
		this.selectedCanvasModules.set(this.visibleCanvasModules().map((m) => m.name));
	}

	clearModules(): void {
		this.selectedModules.set([]);
	}

	clearCanvasModules(): void {
		this.selectedCanvasModules.set([]);
	}

	visibleCanvasModules(): CanvasModule[] {
		const allowed = new Set(this.allowedCanvasModuleNamesForCurrentType());
		return this.availableCanvasModules().filter((module) => allowed.has(module.name));
	}

	isShellDefaultCanvasModule(name: string): boolean {
		return this.form.controls.type.value === 'AngularShell' && SHELL_PRESELECTED_CANVAS_MODULES.includes(name as any);
	}

	addQueue(role: 'publish' | 'subscribe'): void {
		const sourceControl = role === 'publish' ? this.form.controls.publishQueueInput : this.form.controls.subscribeQueueInput;
		const value = sourceControl.value.trim();
		if (!value) return;

		const existing = role === 'publish' ? this.publishQueues() : this.subscribeQueues();
		if (existing.includes(value)) {
			sourceControl.setValue('');
			return;
		}

		const next = [...existing, value];
		if (role === 'publish') {
			this.publishQueues.set(next);
		} else {
			this.subscribeQueues.set(next);
		}
		sourceControl.setValue('');
	}

	removeQueue(role: 'publish' | 'subscribe', queueName: string): void {
		if (role === 'publish') {
			this.publishQueues.set(this.publishQueues().filter((q) => q !== queueName));
		} else {
			this.subscribeQueues.set(this.subscribeQueues().filter((q) => q !== queueName));
		}
	}

	validateManifest(): void {
		const request = this.buildRequest();
		if (!request) return;

		this.isValidating.set(true);
		this.validationError.set(null);
		this.generationApiService.validateManifest(request).subscribe({
			next: (preview) => {
				this.validationPreview.set(preview);
				this.isValidating.set(false);
			},
			error: () => {
				this.validationPreview.set(null);
				this.validationError.set('Manifest validation failed.');
				this.isValidating.set(false);
			},
		});
	}

	generateService(): void {
		const request = this.buildRequest();
		if (!request || !this.canGenerate()) return;

		this.isGenerating.set(true);
		this.generationError.set(null);

		this.generationGitHubUrl.set(null);
		this.generationDefaultBranch.set(null);
		this.generationWarnings.set([]);
		this.generationApiService.generateService(request).subscribe({
			next: (metadata) => {
				this.generatedAt.set(metadata.generatedAt);
				this.generationGitHubUrl.set(metadata.gitHubRepoUrl);
				this.generationDefaultBranch.set(metadata.defaultBranch ?? null);
				this.generationWarnings.set(metadata.warnings ?? []);
				this.generatedZipFileName.set(`${metadata.serviceName}-scaffold.zip`);

				if (!this.form.controls.downloadZip.value) {
					this.isGenerating.set(false);
					// The name is now taken; check again so the form shows the real state.
					this.form.controls.repositoryName.updateValueAndValidity();
					return;
				}

				// Download the ZIP as well, because it was requested. The ZIP request never pushes to GitHub.
				this.generationApiService.downloadServiceZip({ ...request, pushToGitHub: false }).subscribe({
					next: (zipResult) => {
						this.downloadZip(zipResult.zipBlob, zipResult.fileName);
						this.isGenerating.set(false);
					},
					error: () => {
						this.generationError.set('Generation succeeded but ZIP download failed. You can retry the download.');
						this.isGenerating.set(false);
					},
				});
			},
			error: (error) => this.handleGenerationError(error),
		});
	}

	private handleGenerationError(error: unknown): void {
		if (!(error instanceof HttpErrorResponse)) {
			this.generationError.set('Generation failed.');
			this.isGenerating.set(false);
			return;
		}

		if (Array.isArray(error.error?.errors)) {
			this.generationError.set(error.error.errors.join(' '));
		} else if (error.error instanceof Blob) {
			error.error.text().then((text) => {
				try {
					const payload = JSON.parse(text);
					this.generationError.set(payload.errors?.[0] || payload.message || text);
				} catch {
					this.generationError.set(text.trim() || 'Generation failed.');
				}
				this.isGenerating.set(false);
			});
			return;
		} else {
			this.generationError.set(error.message || 'Generation failed.');
		}
		this.isGenerating.set(false);
	}

	private buildRequest(): GenerationRequest | null {
		const identityStatus = this.usesPressInfraIdentity() ? this.pressInfraStatus() : null;
		if (this.usesPressInfraIdentity() && (!identityStatus
			|| identityStatus.domain !== this.form.controls.verticalSlug.value.trim()
			|| identityStatus.environment !== this.pressInfraEnvironment()
			|| identityStatus.status === 'Unreachable' || identityStatus.status === 'NotConfigured')) {
			this.validationError.set(identityStatus?.message || 'Check Press Infra for the selected vertical and environment before using its identity settings.');
			return null;
		}
		if (identityStatus) {
			const missing = missingPressInfraIdentityParameter(identityStatus);
			if (missing) {
				this.validationError.set(`Required Press Infra parameter ${missing} is missing or unavailable.`);
				return null;
			}
		}
		let entitlements: GenerationEntitlementsConfig | undefined;
		let frappe: GenerationFrappeConfig | undefined;
		if (this.isBackendTypeSelected() && this.isFrappeSelected()) {
			const result = this.frappePayload();
			if (typeof result === 'string') {
				this.validationError.set(result);
				return null;
			}
			frappe = result;
		}
		if (this.isBackendTypeSelected() && this.isEntitlementsSelected()) {
			const result = this.entitlementsPayload();
			if (typeof result === 'string') {
				this.validationError.set(result);
				return null;
			}
			entitlements = result;
		} else if (this.isMonolithicSelected() && this.includeEntitlementsScreen()) {
			// The Angular print only needs to know the screen is wanted. The screen reads the catalog from the API.
			entitlements = { modules: [], features: [] };
		}

		if (this.form.controls.cognitoEnabled.value && !identityStatus) {
			const cognitoControls = [
				this.form.controls.cognitoUserPoolId,
				this.form.controls.cognitoClientIds,
				this.form.controls.cognitoAdminGroup,
			];
			if (cognitoControls.some((control) => control.invalid)) {
				cognitoControls.forEach((control) => control.markAsTouched());
				this.validationError.set(`Please complete the Cognito details in Step ${this.stepNumber('Cloud Services')}.`);
				return null;
			}
		}

		if (this.form.invalid) {
			this.validationError.set('Please complete required fields.');
			return null;
		}

        const value = this.form.getRawValue();
        if (value.type === 'IdentityTokenEnrichment' &&
            (this.selectedVertical()?.cloudProvider !== 'AWS' || !value.tokenUserPoolId.trim().startsWith(value.tokenRegion.trim() + '_'))) {
            this.validationError.set('Token enrichment requires an AWS vertical and a user pool matching the AWS region.');
            return null;
        }
        if (value.type === 'Monolithic' && value.angularAuthProvider === 'Cognito' &&
            new URL(value.angularRedirectUri.trim()).origin !== new URL(value.angularLogoutUri.trim()).origin) {
          this.validationError.set('Callback and logout URLs must use the same app origin.');
          return null;
        }
		const verticalSlug = value.verticalSlug.trim();
		const serviceName = value.name.trim();

		if (!verticalSlug) {
			this.validationError.set('Please select a vertical.');
			return null;
		}

		if (value.type === 'AngularShell' && !serviceName.endsWith('-shell')) {
			this.validationError.set('Shell names must end with -shell.');
			return null;
		}

		if (value.type === 'AngularMfe' && (serviceName.endsWith('-shell') || serviceName.endsWith('-service'))) {
			this.validationError.set('MFE names must not end with -shell or -service.');
			return null;
		}

		const databaseEngineMap: Record<string, string> = {
			postgresql: 'PostgreSQL',
		};

		const enterprise: EnterpriseScaffoldOptions = {
			authenticationEnabled: value.authenticationEnabled,
			secretsManagementEnabled: value.secretsManagementEnabled,
			resilienceEnabled: value.resilienceEnabled,
			rateLimitingEnabled: value.rateLimitingEnabled,
			auditLoggingEnabled: value.auditLoggingEnabled,
			piiClassificationEnabled: value.piiClassificationEnabled,
			outputCachingEnabled: value.outputCachingEnabled,
		};

		return {
			verticalSlug,
			name: serviceName,
			displayName: value.displayName.trim(),
			description: value.description.trim(),
			version: value.version.trim(),
			type: value.type,
            ...(value.type === 'IdentityTokenEnrichment' ? {
                tokenEnrichment: { region: value.tokenRegion.trim(), userPoolId: value.tokenUserPoolId.trim() },
            } : {}),
            ...(value.type === 'Monolithic' ? {
              uiTargets: ['web'],
              angularAuth: value.angularAuthProvider === 'Cognito' ? {
                provider: 'Cognito' as const,
                userPoolId: value.angularUserPoolId.trim(),
                clientId: value.angularClientId.trim(),
                domain: value.angularDomain.trim().replace(/\/$/, ''),
                scopes: [...new Set(value.angularScopes.trim().split(/\s+/))],
                redirectUri: value.angularRedirectUri.trim(),
                postLogoutRedirectUri: value.angularLogoutUri.trim(),
              } : { provider: 'None' as const },
            } : {}),
			genesisModules: this.isBackendTypeSelected() ? this.selectedModules() : [],
			entitlements,
			frappe,
			canvasModules: this.isCanvasTypeSelected() ? this.selectedCanvasModules() : undefined,
			database: this.isBackendTypeSelected() && value.useDatabase ? {
				engine: databaseEngineMap[value.databaseEngine.trim()] ?? value.databaseEngine.trim(),
				schema: value.databaseSchema.trim(),
			} : null,
			pushToGitHub: value.pushToGitHub,
			...(value.pushToGitHub ? { repositoryName: value.repositoryName.trim() } : {}),
			...(this.isBackendTypeSelected() ? { enterprise } : {}),
			...(value.cognitoEnabled && value.type === 'RestApi' && !identityStatus
				? {
						cognito: {
							userPoolId: value.cognitoUserPoolId.trim(),
							clientIds: parseCognitoClientIds(value.cognitoClientIds),
							adminGroup: value.cognitoAdminGroup.trim(),
							allowApiKey: value.cognitoAllowApiKey,
						},
					}
				: {}),
			...(this.isBackendTypeSelected() ? mapInfraOptionsToRequest(this.infraOptionsForm.getRawValue()) : {}),
            ...(value.type === 'RestApi' ? { multiTenancy: true, ...(identityStatus ? {} : { initialTenantId: value.initialTenantId.trim() }) } : {}),
			// Forge reads the values itself from the vertical's account; the wizard only names the environment.
			...(this.usesPressInfra() || identityStatus ? { pressInfraEnvironment: this.pressInfraEnvironment() } : {}),
			...(identityStatus ? { usePressInfraIdentity: true } : {}),
			...deploymentRequest(value.pushToGitHub, verticalSlug, this.pressInfraEnvironment(), this.pressInfraStatus(), this.deployFromMain()),
		};
	}

	private loadVerticals(preferredSlug: string): void {
		this.isLoadingVerticals.set(true);
		this.verticalApiService.listVerticals().subscribe({
			next: (verticals) => {
				this.verticals.set(verticals);
				const initialVertical = verticals.find((v) => v.slug === preferredSlug) ?? verticals[0] ?? null;
				if (initialVertical) {
					this.form.controls.verticalSlug.setValue(initialVertical.slug, { emitEvent: false });
					this.selectedVertical.set(initialVertical);
					if (initialVertical.cloudProvider) {
						this.form.controls.cloudProvider.setValue(initialVertical.cloudProvider, { emitEvent: false });
					}
					const local = `http://localhost:${initialVertical.localPort}`;
					this.form.controls.angularRedirectUri.setValue(`${local}/auth/callback`, { emitEvent: false });
					this.form.controls.angularLogoutUri.setValue(`${local}/login`, { emitEvent: false });
				}
				this.isLoadingVerticals.set(false);
			},
			error: () => {
				this.validationError.set('Unable to load verticals.');
				this.isLoadingVerticals.set(false);
			},
		});
	}

	private applyVerticalSelection(slug: string): void {
		const vertical = this.verticals().find((v) => v.slug === slug) ?? null;
		this.selectedVertical.set(vertical);
		if (vertical?.cloudProvider) {
			this.form.controls.cloudProvider.setValue(vertical.cloudProvider, { emitEvent: false });
		}
		if (vertical) {
			const local = `http://localhost:${vertical.localPort}`;
			this.form.controls.angularRedirectUri.setValue(`${local}/auth/callback`, { emitEvent: false });
			this.form.controls.angularLogoutUri.setValue(`${local}/login`, { emitEvent: false });
		}
	}

	private loadModules(): void {
		this.isLoadingModules.set(true);
		this.modulesApiService.listModules().subscribe({
			next: (modules) => {
				this.availableModules.set(modules);
				this.isLoadingModules.set(false);
			},
			error: () => this.isLoadingModules.set(false),
		});
	}

	private loadCanvasModules(): void {
		this.isLoadingCanvasModules.set(true);
		this.modulesApiService.listCanvasModules().subscribe({
			next: (modules) => {
				this.availableCanvasModules.set(modules);
				this.syncCanvasModulesToType(this.form.controls.type.value);
				this.isLoadingCanvasModules.set(false);
			},
			error: () => this.isLoadingCanvasModules.set(false),
		});
	}

	private allowedCanvasModuleNamesForCurrentType(): string[] {
		if (this.form.controls.type.value === 'AngularShell' || this.form.controls.type.value === 'Monolithic') {
			return [...SHELL_PRESELECTED_CANVAS_MODULES, ...SHARED_CANVAS_MODULES];
		}
		if (this.form.controls.type.value === 'AngularMfe') {
			return [...SHARED_CANVAS_MODULES, ...MFE_ONLY_CANVAS_MODULES];
		}
		return [];
	}

	private syncCanvasModulesToType(type: BuildTypeOption['value']): void {
		if (!['AngularShell', 'AngularMfe', 'Monolithic'].includes(type)) {
			this.clearCanvasModules();
			return;
		}

		const allowed = new Set(this.allowedCanvasModuleNamesForCurrentType());
		const next = this.selectedCanvasModules().filter((name) => allowed.has(name));

		if (type === 'AngularShell' || type === 'Monolithic') {
			for (const moduleName of SHELL_PRESELECTED_CANVAS_MODULES) {
				if (!next.includes(moduleName)) next.push(moduleName);
			}
		}

		this.selectedCanvasModules.set([...new Set(next)]);
	}

	private downloadZip(blob: Blob, fileName: string): void {
		const objectUrl = URL.createObjectURL(blob);
		const anchor = document.createElement('a');
		anchor.href = objectUrl;
		anchor.download = fileName;
		anchor.click();
		URL.revokeObjectURL(objectUrl);
	}
}
