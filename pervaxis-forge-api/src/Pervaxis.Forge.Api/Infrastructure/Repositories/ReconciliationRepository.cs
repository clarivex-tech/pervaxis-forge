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

using Microsoft.EntityFrameworkCore;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities.Identity;

namespace Pervaxis.Forge.Api.Infrastructure.Repositories;

public class ReconciliationRepository(ForgeDbContext context, ILogger<ReconciliationRepository> logger) : IReconciliationRepository
{
	public async Task<ProvisioningAuditLog> RecordAsync(
		Guid tenantId,
		Guid eventId,
		string component,
		string status = "pending",
		string? errorCode = null,
		string? errorMessage = null,
		int? durationMs = null,
		CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Recording provisioning audit: tenant {TenantId}, event {EventId}, component {Component}, status {Status}",
			tenantId, eventId, component, status);

		var auditLog = new ProvisioningAuditLog
		{
			Id = Guid.NewGuid(),
			TenantId = tenantId,
			EventId = eventId,
			Component = component,
			Status = status,
			ErrorCode = errorCode,
			ErrorMessage = errorMessage,
			RetryCount = 0,
			Timestamp = DateTime.UtcNow,
			DurationMs = durationMs
		};

		context.ProvisioningAuditLogs.Add(auditLog);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Audit log recorded: {AuditLogId}", auditLog.Id);
		return auditLog;
	}

	public async Task<IEnumerable<ProvisioningAuditLog>> GetPendingAsync(
		string component,
		int limit = 100,
		CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching pending audit logs for component {Component}, limit {Limit}", component, limit);

		return await context.ProvisioningAuditLogs
			.Where(a => a.Component == component && a.Status == "pending" && a.RetryCount < 3)
			.OrderBy(a => a.Timestamp)
			.Take(limit)
			.ToListAsync(cancellationToken);
	}

	public async Task<IEnumerable<ProvisioningAuditLog>> GetFailedAsync(
		string component,
		int limit = 100,
		CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching failed audit logs for component {Component}, limit {Limit}", component, limit);

		return await context.ProvisioningAuditLogs
			.Where(a => a.Component == component && a.Status == "failed")
			.OrderBy(a => a.Timestamp)
			.Take(limit)
			.ToListAsync(cancellationToken);
	}

	public async Task<ProvisioningAuditLog?> GetByEventAsync(
		Guid tenantId,
		Guid eventId,
		string component,
		CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching audit log for event {EventId}, component {Component}", eventId, component);

		return await context.ProvisioningAuditLogs
			.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.EventId == eventId && a.Component == component,
				cancellationToken);
	}

	public async Task MarkAsSuccessAsync(
		Guid auditLogId,
		int? durationMs = null,
		CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Marking audit log as success: {AuditLogId}", auditLogId);

		var auditLog = await context.ProvisioningAuditLogs.FirstOrDefaultAsync(a => a.Id == auditLogId, cancellationToken);
		if (auditLog == null)
		{
			logger.LogWarning("Audit log not found: {AuditLogId}", auditLogId);
			throw new KeyNotFoundException($"Audit log with ID {auditLogId} not found.");
		}

		auditLog.Status = "success";
		auditLog.ErrorCode = null;
		auditLog.ErrorMessage = null;
		auditLog.DurationMs = durationMs;

		context.ProvisioningAuditLogs.Update(auditLog);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Audit log marked as success: {AuditLogId}", auditLogId);
	}

	public async Task MarkAsFailedAsync(
		Guid auditLogId,
		string errorCode,
		string errorMessage,
		int? durationMs = null,
		CancellationToken cancellationToken = default)
	{
		logger.LogWarning("Marking audit log as failed: {AuditLogId}, error {ErrorCode}", auditLogId, errorCode);

		var auditLog = await context.ProvisioningAuditLogs.FirstOrDefaultAsync(a => a.Id == auditLogId, cancellationToken);
		if (auditLog == null)
		{
			logger.LogWarning("Audit log not found: {AuditLogId}", auditLogId);
			throw new KeyNotFoundException($"Audit log with ID {auditLogId} not found.");
		}

		auditLog.Status = "failed";
		auditLog.ErrorCode = errorCode;
		auditLog.ErrorMessage = errorMessage;
		auditLog.RetryCount++;
		auditLog.DurationMs = durationMs;

		context.ProvisioningAuditLogs.Update(auditLog);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogWarning("Audit log marked as failed: {AuditLogId}, retry count {RetryCount}",
			auditLogId, auditLog.RetryCount);
	}

	public async Task<int> GetSuccessCountAsync(
		string component,
		CancellationToken cancellationToken = default)
	{
		return await context.ProvisioningAuditLogs
			.Where(a => a.Component == component && a.Status == "success")
			.CountAsync(cancellationToken);
	}

	public async Task<int> GetFailureCountAsync(
		string component,
		CancellationToken cancellationToken = default)
	{
		return await context.ProvisioningAuditLogs
			.Where(a => a.Component == component && a.Status == "failed")
			.CountAsync(cancellationToken);
	}

	public async Task<int> GetPendingCountAsync(
		string component,
		CancellationToken cancellationToken = default)
	{
		return await context.ProvisioningAuditLogs
			.Where(a => a.Component == component && a.Status == "pending" && a.RetryCount < 3)
			.CountAsync(cancellationToken);
	}

	public async Task<IEnumerable<ProvisioningAuditLog>> GetByTenantAsync(
		Guid tenantId,
		string? status = null,
		int page = 1,
		int pageSize = 20,
		CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching audit logs for tenant {TenantId}, status {Status}, page {Page}, pageSize {PageSize}",
			tenantId, status ?? "all", page, pageSize);

		var query = context.ProvisioningAuditLogs.Where(a => a.TenantId == tenantId);

		if (!string.IsNullOrEmpty(status))
		{
			query = query.Where(a => a.Status == status);
		}

		return await query
			.OrderByDescending(a => a.Timestamp)
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.ToListAsync(cancellationToken);
	}
}
