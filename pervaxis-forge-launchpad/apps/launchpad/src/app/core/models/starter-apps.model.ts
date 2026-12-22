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

/** State of a Launch Starter Apps step and of the whole flow (API issue #409). */
export type StarterAppsState = 'notStarted' | 'inProgress' | 'done' | 'failed' | 'blocked';

export type StarterAppsStepKind = 'infrastructure' | 'print' | 'deployment';

export interface StarterAppsLink {
	label: string;
	url: string;
}

export interface StarterAppsStep {
	/** `infrastructure`, `print:<key>` or `deployment:<key>`. */
	key: string;
	kind: StarterAppsStepKind;
	title: string;
	state: StarterAppsState;
	message: string | null;
	links: StarterAppsLink[];
}

/** Response of GET /api/v1/verticals/{slug}/starter-apps. */
export interface StarterAppsStatus {
	verticalSlug: string;
	environment: string;
	state: StarterAppsState;
	steps: StarterAppsStep[];
	uiUrl: string | null;
	bffUrl: string | null;
}

/** What one POST /api/v1/verticals/{slug}/starter-apps/next call did (API issue #410). */
export type StarterAppsAction =
	| 'startedPlan'
	| 'startedDeploy'
	| 'startedDeployment'
	| 'generated'
	| 'waiting'
	| 'blocked'
	| 'failed'
	| 'complete';

export interface StarterAppsNext {
	action: StarterAppsAction;
	stepKey: string | null;
	message: string | null;
	/** A GitHub run, a repository, a deployed URL, or a Launchpad path such as /verticals/x/generate. */
	url: string | null;
	status: StarterAppsStatus;
}
