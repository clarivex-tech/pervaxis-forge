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
