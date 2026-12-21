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
import { PressInfraEnvironment } from './press-infra.model';

/** Body of POST /api/v1/aws-accounts (issue #394). */
export interface CreateAwsAccountRequest {
	verticalSlug: string;
	/** One word: lowercase letters and digits, starting with a letter, 3 to 20 characters. */
	accountName: string;
}

export type AwsAccountRequestState = 'IN_PROGRESS' | 'SUCCEEDED' | 'FAILED';

/** An account creation request and where it stands. */
export interface AwsAccountRequest {
	requestId: string;
	state: AwsAccountRequestState;
	accountName: string;
	/** The derived root email; only returned when the request is created. */
	email: string | null;
	/** Set once the state is SUCCEEDED. */
	accountId: string | null;
	/** The AWS reason when the state is FAILED, for example EMAIL_ALREADY_EXISTS. */
	failureReason: string | null;
}

/** Body of POST /api/v1/aws-accounts/{accountId}/bootstrap (issue #395). */
export interface StartAccountBootstrapRequest {
	verticalSlug: string;
	environment: PressInfraEnvironment;
	owner: string;
	costCenter: string;
	region: string;
}

/** The pattern the API enforces for account names. */
export const ACCOUNT_NAME_PATTERN = /^[a-z][a-z0-9]{2,19}$/;

/** Every new vertical account is set up in this region (owner decision, issue #396). */
export const VERTICAL_REGION = 'us-east-1';

/** The role Forge reads a vertical account through; the account bootstrap creates it (PressInfra-Access stack). */
export const FORGE_READ_ROLE_NAME = 'pervaxis-forge-read';
