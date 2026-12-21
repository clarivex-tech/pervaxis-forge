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

export type GenerationStatus = 'pending' | 'in-progress' | 'success' | 'failed' | 'partial-failure';

export interface GenesisModule {
	name: string;
	label: string;
	description: string;
	isCloudAgnostic: boolean;
}

export interface CanvasModule {
	id: string;
	name: string;
	label: string;
}

export interface GenerationDatabaseConfig {
	engine: string;
	schema: string;
}

export interface GenerationQueueConfig {
	name: string;
	role: 'publish' | 'subscribe';
}

export interface GenerationMetadata {
	deployInfrastructure: boolean;
	pushToGitHub: boolean;
	environment: string;
}

/** Amazon Cognito settings written into the generated service's appsettings.json. IDs only, no secrets. */
export interface GenerationCognitoConfig {
	/** For example us-east-1_AbC123xyz. The AWS region is read from it. */
	userPoolId: string;
	/** App client IDs allowed to call the service (one per frontend). */
	clientIds: string[];
	/** The Cognito group allowed to use the built-in AdminOnly policy. */
	adminGroup: string;
	/** When true the service accepts API keys as well as bearer tokens. */
	allowApiKey: boolean;
}

/** Public settings for the generated Angular monolith. */
export interface AngularAuthConfig {
 provider: 'None' | 'Cognito';
 userPoolId?: string;
 clientId?: string;
 domain?: string;
 scopes?: string[];
 redirectUri?: string;
 postLogoutRedirectUri?: string;
}

export interface EnterpriseScaffoldOptions {
	authenticationEnabled?: boolean;
	secretsManagementEnabled?: boolean;
	resilienceEnabled?: boolean;
	rateLimitingEnabled?: boolean;
	auditLoggingEnabled?: boolean;
	piiClassificationEnabled?: boolean;
	outputCachingEnabled?: boolean;
}

export interface GenerationEntitlementModule {
	key: string;
	displayName: string;
}

export interface GenerationEntitlementFeature {
	key: string;
	moduleKey: string;
	displayName: string;
}

export interface GenerationEntitlementsConfig {
	modules: GenerationEntitlementModule[];
	features: GenerationEntitlementFeature[];
}

export interface GenerationFrappeConfig {
	cloudUrl: string;
	secretArn: string;
}

export interface GenerationRequest {
	verticalSlug: string;
	name: string;
	displayName: string;
	description: string;
	version: string;
	type: 'RestApi' | 'GraphQL' | 'Grpc' | 'AngularShell' | 'AngularMfe' | 'Monolithic' | 'Ionic' | 'IdentityTokenEnrichment';
	uiTargets?: ('web' | 'mobile')[];
	genesisModules: string[];
	entitlements?: GenerationEntitlementsConfig;
	frappe?: GenerationFrappeConfig;
	canvasModules?: string[];
	database: GenerationDatabaseConfig | null;
	/** Create a private repository in the Forge GitHub organization and push the print. */
	pushToGitHub: boolean;
	/** The new repository's name, for example loanlytic-bff. */
	repositoryName?: string | null;
	enterprise?: EnterpriseScaffoldOptions;

	// Infrastructure toggle fields (optional — omitted when all defaults)
	auth?: GenerationAuthConfig | null;
	resilience?: GenerationResilienceConfig | null;
	observability?: GenerationObservabilityConfig | null;
	validation?: GenerationValidationConfig | null;
	backgroundJobs?: GenerationBackgroundJobConfig | null;
	utilities?: GenerationUtilitiesConfig | null;
	multiTenancy?: boolean;
	cognito?: GenerationCognitoConfig | null;
	angularAuth?: AngularAuthConfig;
	initialTenantId?: string;
	tokenEnrichment?: { region: string; userPoolId: string };
	/** Press Infra environment whose published values Forge applies to the print. */
	pressInfraEnvironment?: 'dev' | 'stage' | 'prod';
	usePressInfraIdentity?: boolean;
	deploymentEnvironment?: 'dev' | 'stage' | 'prod';
	/** "Deploy from main?": merges to main deploy the print to AWS. Needs the deployment environment. */
	deployFromMain?: boolean;
}

// ─── Infrastructure Config Interfaces (match API payload shapes) ─────────────

export interface GenerationAuthConfig {
	apiKeyEnabled: boolean;
	jwtEnabled: boolean;
	mtlsEnabled: boolean;
}

export interface GenerationResilienceConfig {
	retryEnabled: boolean;
	circuitBreakerEnabled: boolean;
	timeoutEnabled: boolean;
	internalHttpClient: boolean;
	externalHttpClient: boolean;
}

export interface GenerationObservabilityConfig {
	serilogEnabled: boolean;
	cloudWatchEnabled: boolean;
	openTelemetryEnabled: boolean;
	correlationIdEnabled: boolean;
	prometheusEnabled: boolean;
}

export interface GenerationValidationConfig {
	fluentValidationEnabled: boolean;
}

export interface GenerationBackgroundJobConfig {
	provider: string | null;
}

export interface GenerationUtilitiesConfig {
	pdfEnabled: boolean;
	templateEngineEnabled: boolean;
	hashingEnabled: boolean;
}

export interface ValidationPreviewResult {
	isValid: boolean;
	errors: string[];
	serviceName: string | null;
	namespace: string | null;
	projectName: string | null;
}

export interface GenerationExecutionResult {
	zipBlob: Blob;
	fileName: string;
	gitHubRepoUrl: string | null;
	generatedServiceName: string | null;
	generatedVertical: string | null;
	generationTimestamp: string | null;
}

export interface GenerationArtifact {
	target: string;
	serviceType: string;
	status: 'Succeeded' | 'Failed';
	path: string;
	files: string[];
	error: string | null;
}

export interface GenerationMetadataResult {
	serviceName: string;
	verticalSlug: string;
	gitHubRepoUrl: string | null;
	/** The branch developers clone (develop), when the print was pushed. */
	defaultBranch?: string | null;
	/** Things that did not block the generation, for example branch protection not available on the plan. */
	warnings?: string[];
	generatedAt: string;
	artifacts: GenerationArtifact[];
}

export interface ServiceGenerationRequest {
	name: string;
	type: 'BFF' | 'MFE';
	modules?: string[];
	databaseEngine?: string | null;
	queues?: QueueConfig[];
}

export interface QueueConfig {
	name: string;
	role: 'publish' | 'subscribe';
}

export interface BatchGenerationRequest {
	verticalSlug: string;
	services: ServiceGenerationRequest[];
	deployInfrastructure: boolean;
	environment: string;
	generateTerraform: boolean;
	generateCdk: boolean;
	createGitHubRepos: boolean;
	githubVisibility: string;
	githubBranchProtection: boolean;
	githubSecrets: boolean;
}

export interface ServiceGenerationResult {
	name: string;
	status: 'success' | 'failed';
	namespace: string;
	dockerImage: string;
	apiRoute: string;
	githubRepo: string;
	gitCloneUrl: string;
	schemaName?: string;
	zipUrl?: string;
	errorMessage?: string;
}

export interface GenerationAuditEntry {
	id: string;
	verticalSlug: string;
	timestamp: string;
	operator: string;
	status: GenerationStatus;
	serviceCount: number;
	serviceNames: string[];
	results: ServiceGenerationResult[];
}

export interface RecentGenerationsResponse {
	generations: GenerationAuditEntry[];
}

export interface GeneratedServiceRecord {
	id: string;
	serviceName: string;
	serviceType: string;
	cloudProvider: string;
	generatedAt: string;
	generatedBy: string;
}
