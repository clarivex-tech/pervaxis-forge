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

import { PressInfraStatus } from '@core/models/press-infra.model';
import { selectedDeploymentEnvironment } from './generation-wizard-v2.component';

describe('selected deployment environment', () => {
	const status: PressInfraStatus = {
		domain: 'example', environment: 'dev', accountId: null, region: null,
		status: 'Onboarded', message: null, parameters: [], usageTableName: null, deployCommand: null,
	};

	it('uses an onboarded environment only for the selected vertical and GitHub push', () => {
		expect(selectedDeploymentEnvironment(true, 'example', 'dev', status)).toBe(true);
		expect(selectedDeploymentEnvironment(false, 'example', 'dev', status)).toBe(false);
		expect(selectedDeploymentEnvironment(true, 'other', 'dev', status)).toBe(false);
		expect(selectedDeploymentEnvironment(true, 'example', 'stage', status)).toBe(false);
		expect(selectedDeploymentEnvironment(true, 'example', 'dev', null)).toBe(false);
		expect(selectedDeploymentEnvironment(true, 'example', 'dev', { ...status, status: 'NotOnboarded' })).toBe(false);
	});
});
