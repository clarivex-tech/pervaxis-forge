/**
 ******************************************************************************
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
 ******************************************************************************
 */

export interface FrappeCloudPlan {
	id: string;
	name: string;
	description: string;
	monthlyPrice: number;
	storageGb: number;
	usersLimit: number;
}

export interface CreateFrappeSiteRequest {
	readonly siteName: string;
	readonly planId: string;
}

export interface FrappeSiteResponse {
	readonly id: string;
	readonly siteName: string;
	readonly siteUrl: string;
	readonly planId: string;
	readonly planName: string;
	readonly monthlyPrice: number;
	readonly status: 'active' | 'inactive' | 'pending' | 'failed';
	readonly createdAt: string;
	readonly createdBy: string;
}

export interface FrappeSiteIntegrationStatus {
	readonly isConnected: boolean;
	readonly site?: FrappeSiteResponse;
	readonly lastSyncAt?: string;
}
