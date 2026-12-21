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

/** Press Infra environments (docs/FORGE_PRESS_INFRA_V1_SPEC.md, R1.2). */
export const PRESS_INFRA_ENVIRONMENTS = ['dev', 'stage', 'prod'] as const;
export type PressInfraEnvironment = (typeof PRESS_INFRA_ENVIRONMENTS)[number];

/**
 * Onboarded: the values a print needs were found.
 * NotOnboarded: the account is reachable but Press Infra is not deployed for this environment.
 * NotConfigured: the vertical has no AWS account and role, or its slug is not a valid Press Infra domain.
 * Unreachable: the vertical's role could not be assumed, or SSM could not be read.
 */
export type PressInfraState = 'Onboarded' | 'NotOnboarded' | 'NotConfigured' | 'Unreachable';

export interface PressInfraParameter {
	name: string;
	value: string;
}

/** Response of GET /api/v1/verticals/{slug}/press-infra?environment=... */
export interface PressInfraStatus {
	domain: string;
	environment: PressInfraEnvironment;
	accountId: string | null;
	region: string | null;
	status: PressInfraState;
	message: string | null;
	parameters: PressInfraParameter[];
	usageTableName: string | null;
	deployCommand: string | null;
}

/** plan: preview the changes only. deploy: apply them. */
/** bootstrap: the one-time setup of a new vertical account (issue #395). */
export type PressInfraRunMode = 'plan' | 'deploy' | 'bootstrap';

/** Body of POST /api/v1/verticals/{slug}/press-infra/runs. Account, region and domain come from the vertical. */
export interface StartPressInfraRunRequest {
	mode: PressInfraRunMode;
	environment: PressInfraEnvironment;
	costCenter: string;
	/** Defaults to the vertical's owner email when empty. */
	owner?: string | null;
	/** Deploy only: DEPLOY, or REPLACE <domain>-<environment> when the preview reported data at risk. */
	confirmation?: string | null;
}

export interface PressInfraRunStarted {
	runId: number;
	requestId: string;
	mode: PressInfraRunMode;
	environment: PressInfraEnvironment;
	runUrl: string;
}

export type PressInfraRunState = 'queued' | 'in_progress' | 'completed';

export interface PressInfraPlanResource {
	change: 'add' | 'modify' | 'remove';
	type: string;
	logicalId: string;
	replacement: boolean;
	dataResource: boolean;
}

export interface PressInfraPlan {
	hasChanges: boolean;
	/** A data resource would be replaced or removed. Deploying then needs REPLACE <domain>-<environment>. */
	dataRisk: boolean;
	resources: PressInfraPlanResource[];
	summary: { add: number; modify: number; remove: number; replace: number };
}

/** result.json written by the press-infra-deploy workflow. */
export interface PressInfraRunResult {
	status: 'planned' | 'deployed' | 'no-changes' | 'blocked' | 'failed';
	failedStage: string | null;
	summary: string | null;
	plan: PressInfraPlan | null;
	parameters: string[];
}

/** Response of GET /api/v1/verticals/{slug}/press-infra/runs/{runId}. */
export interface PressInfraRun {
	runId: number;
	requestId: string | null;
	mode: PressInfraRunMode;
	environment: PressInfraEnvironment;
	state: PressInfraRunState;
	/** GitHub's conclusion once completed, for example success, failure or cancelled. */
	conclusion: string | null;
	runUrl: string;
	result: PressInfraRunResult | null;
}
