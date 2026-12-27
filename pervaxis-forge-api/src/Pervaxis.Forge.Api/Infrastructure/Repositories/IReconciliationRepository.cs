/*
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

using Pervaxis.Forge.Api.Data.Entities.Identity;

namespace Pervaxis.Forge.Api.Infrastructure.Repositories;

public interface IReconciliationRepository
{
	Task<ProvisioningAuditLog> RecordAsync(
		Guid tenantId,
		Guid eventId,
		string component,
		string status = "pending",
		string? errorCode = null,
		string? errorMessage = null,
		int? durationMs = null,
		CancellationToken cancellationToken = default);

	Task<IEnumerable<ProvisioningAuditLog>> GetPendingAsync(
		string component,
		int limit = 100,
		CancellationToken cancellationToken = default);

	Task<IEnumerable<ProvisioningAuditLog>> GetFailedAsync(
		string component,
		int limit = 100,
		CancellationToken cancellationToken = default);

	Task<ProvisioningAuditLog?> GetByEventAsync(
		Guid tenantId,
		Guid eventId,
		string component,
		CancellationToken cancellationToken = default);

	Task MarkAsSuccessAsync(
		Guid auditLogId,
		int? durationMs = null,
		CancellationToken cancellationToken = default);

	Task MarkAsFailedAsync(
		Guid auditLogId,
		string errorCode,
		string errorMessage,
		int? durationMs = null,
		CancellationToken cancellationToken = default);

	Task<int> GetSuccessCountAsync(
		string component,
		CancellationToken cancellationToken = default);

	Task<int> GetFailureCountAsync(
		string component,
		CancellationToken cancellationToken = default);

	Task<int> GetPendingCountAsync(
		string component,
		CancellationToken cancellationToken = default);

	Task<IEnumerable<ProvisioningAuditLog>> GetByTenantAsync(
		Guid tenantId,
		string? status = null,
		int page = 1,
		int pageSize = 20,
		CancellationToken cancellationToken = default);
}
