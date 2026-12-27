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

public class TenantRepository(ForgeDbContext context, ILogger<TenantRepository> logger) : ITenantRepository
{
	public async Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching tenant with ID {TenantId}", tenantId);
		return await context.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
	}

	public async Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching tenant with slug {Slug}", slug);
		return await context.Tenants.FirstOrDefaultAsync(t => t.Slug == slug, cancellationToken);
	}

	public async Task<bool> SlugExistsAsync(string slug, Guid? excludeTenantId = null, CancellationToken cancellationToken = default)
	{
		var query = context.Tenants.Where(t => t.Slug == slug);
		if (excludeTenantId.HasValue)
		{
			query = query.Where(t => t.Id != excludeTenantId.Value);
		}
		return await query.AnyAsync(cancellationToken);
	}

	public async Task<IEnumerable<Tenant>> ListAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Listing tenants with pagination: page {Page}, pageSize {PageSize}", page, pageSize);
		return await context.Tenants
			.OrderBy(t => t.Name)
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.ToListAsync(cancellationToken);
	}

	public async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
	{
		return await context.Tenants.CountAsync(cancellationToken);
	}

	public async Task<Tenant> CreateAsync(Tenant tenant, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Creating tenant with slug {Slug}", tenant.Slug);
		
		// Check for duplicate slug
		if (await SlugExistsAsync(tenant.Slug, cancellationToken: cancellationToken))
		{
			logger.LogWarning("Tenant slug {Slug} already exists", tenant.Slug);
			throw new InvalidOperationException($"Tenant slug '{tenant.Slug}' already exists.");
		}

		tenant.Id = Guid.NewGuid();
		tenant.CreatedAt = DateTime.UtcNow;
		tenant.UpdatedAt = DateTime.UtcNow;
		tenant.DeletedAt = null;

		context.Tenants.Add(tenant);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Tenant created successfully: {TenantId}", tenant.Id);
		return tenant;
	}

	public async Task<Tenant> UpdateAsync(Tenant tenant, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Updating tenant {TenantId}", tenant.Id);

		var existing = await context.Tenants.FirstOrDefaultAsync(t => t.Id == tenant.Id, cancellationToken);
		if (existing == null)
		{
			logger.LogWarning("Tenant {TenantId} not found", tenant.Id);
			throw new KeyNotFoundException($"Tenant with ID {tenant.Id} not found.");
		}

		// Slug is immutable - never update it
		existing.Name = tenant.Name;
		existing.Status = tenant.Status;
		existing.FrappeCompanyId = tenant.FrappeCompanyId;
		existing.FrappeSiteUrl = tenant.FrappeSiteUrl;
		existing.Metadata = tenant.Metadata;
		existing.UpdatedAt = DateTime.UtcNow;

		context.Tenants.Update(existing);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Tenant {TenantId} updated successfully", tenant.Id);
		return existing;
	}

	public async Task DeleteAsync(Guid tenantId, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Soft-deleting tenant {TenantId}", tenantId);

		var tenant = await context.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
		if (tenant == null)
		{
			logger.LogWarning("Tenant {TenantId} not found for deletion", tenantId);
			throw new KeyNotFoundException($"Tenant with ID {tenantId} not found.");
		}

		tenant.DeletedAt = DateTime.UtcNow;
		context.Tenants.Update(tenant);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Tenant {TenantId} soft-deleted successfully", tenantId);
	}

	public async Task RestoreAsync(Guid tenantId, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Restoring tenant {TenantId}", tenantId);

		var tenant = await context.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
		if (tenant == null)
		{
			logger.LogWarning("Tenant {TenantId} not found for restoration", tenantId);
			throw new KeyNotFoundException($"Tenant with ID {tenantId} not found.");
		}

		tenant.DeletedAt = null;
		context.Tenants.Update(tenant);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Tenant {TenantId} restored successfully", tenantId);
	}
}
