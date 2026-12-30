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

public class MembershipRepository(ForgeDbContext context, ILogger<MembershipRepository> logger) : IMembershipRepository
{
	public async Task<UserTenantMembership?> GetByIdAsync(Guid membershipId, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching membership with ID {MembershipId}", membershipId);
		return await context.UserTenantMemberships
			.Include(m => m.User)
			.Include(m => m.Tenant)
			.Include(m => m.Role)
			.FirstOrDefaultAsync(m => m.Id == membershipId, cancellationToken);
	}

	public async Task<UserTenantMembership?> GetByUserAndTenantAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching membership for user {UserId} and tenant {TenantId}", userId, tenantId);
		return await context.UserTenantMemberships
			.Include(m => m.User)
			.Include(m => m.Tenant)
			.Include(m => m.Role)
			.FirstOrDefaultAsync(m => m.UserId == userId && m.TenantId == tenantId, cancellationToken);
	}

	public async Task<IEnumerable<UserTenantMembership>> ListByUserAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Listing memberships for user {UserId}: page {Page}, pageSize {PageSize}", userId, page, pageSize);
		return await context.UserTenantMemberships
			.Where(m => m.UserId == userId)
			.Include(m => m.Tenant)
			.Include(m => m.Role)
			.OrderBy(m => m.JoinedAt)
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.ToListAsync(cancellationToken);
	}

	public async Task<IEnumerable<UserTenantMembership>> ListByTenantAsync(Guid tenantId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Listing memberships for tenant {TenantId}: page {Page}, pageSize {PageSize}", tenantId, page, pageSize);
		return await context.UserTenantMemberships
			.Where(m => m.TenantId == tenantId)
			.Include(m => m.User)
			.Include(m => m.Role)
			.OrderBy(m => m.JoinedAt)
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.ToListAsync(cancellationToken);
	}

	public async Task<int> GetUserCountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
	{
		return await context.UserTenantMemberships
			.Where(m => m.TenantId == tenantId && m.Status == "active")
			.CountAsync(cancellationToken);
	}

	public async Task<int> GetTenantCountByUserAsync(Guid userId, CancellationToken cancellationToken = default)
	{
		return await context.UserTenantMemberships
			.Where(m => m.UserId == userId && m.Status == "active")
			.CountAsync(cancellationToken);
	}

	public async Task<bool> IsMemberAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default)
	{
		return await context.UserTenantMemberships
			.AnyAsync(m => m.UserId == userId && m.TenantId == tenantId && m.Status == "active", cancellationToken);
	}

	public async Task<UserTenantMembership> CreateAsync(UserTenantMembership membership, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Creating membership for user {UserId} in tenant {TenantId}", membership.UserId, membership.TenantId);

		// Check if membership already exists for this user-tenant pair
		var existing = await context.UserTenantMemberships
			.FirstOrDefaultAsync(m => m.UserId == membership.UserId && m.TenantId == membership.TenantId, cancellationToken);

		if (existing != null)
		{
			logger.LogWarning("Membership already exists for user {UserId} in tenant {TenantId}", membership.UserId, membership.TenantId);
			throw new InvalidOperationException($"User is already a member of this tenant.");
		}

		membership.Id = Guid.NewGuid();
		membership.JoinedAt = DateTime.UtcNow;
		membership.Status = "active";

		context.UserTenantMemberships.Add(membership);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Membership created successfully: {MembershipId}", membership.Id);
		return membership;
	}

	public async Task<UserTenantMembership> UpdateAsync(UserTenantMembership membership, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Updating membership {MembershipId}", membership.Id);

		var existing = await context.UserTenantMemberships.FirstOrDefaultAsync(m => m.Id == membership.Id, cancellationToken);
		if (existing == null)
		{
			logger.LogWarning("Membership {MembershipId} not found", membership.Id);
			throw new KeyNotFoundException($"Membership with ID {membership.Id} not found.");
		}

		// UserId and TenantId are immutable
		existing.RoleId = membership.RoleId;
		existing.Metadata = membership.Metadata;

		context.UserTenantMemberships.Update(existing);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Membership {MembershipId} updated successfully", membership.Id);
		return existing;
	}

	public async Task SuspendAsync(Guid membershipId, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Suspending membership {MembershipId}", membershipId);

		var membership = await context.UserTenantMemberships.FirstOrDefaultAsync(m => m.Id == membershipId, cancellationToken);
		if (membership == null)
		{
			logger.LogWarning("Membership {MembershipId} not found for suspension", membershipId);
			throw new KeyNotFoundException($"Membership with ID {membershipId} not found.");
		}

		membership.Status = "suspended";
		context.UserTenantMemberships.Update(membership);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Membership {MembershipId} suspended successfully", membershipId);
	}

	public async Task RevokeAsync(Guid membershipId, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Revoking membership {MembershipId}", membershipId);

		var membership = await context.UserTenantMemberships.FirstOrDefaultAsync(m => m.Id == membershipId, cancellationToken);
		if (membership == null)
		{
			logger.LogWarning("Membership {MembershipId} not found for revocation", membershipId);
			throw new KeyNotFoundException($"Membership with ID {membershipId} not found.");
		}

		membership.Status = "revoked";
		context.UserTenantMemberships.Update(membership);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Membership {MembershipId} revoked successfully", membershipId);
	}

	public async Task RestoreAsync(Guid membershipId, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Restoring membership {MembershipId}", membershipId);

		var membership = await context.UserTenantMemberships.FirstOrDefaultAsync(m => m.Id == membershipId, cancellationToken);
		if (membership == null)
		{
			logger.LogWarning("Membership {MembershipId} not found for restoration", membershipId);
			throw new KeyNotFoundException($"Membership with ID {membershipId} not found.");
		}

		if (membership.Status == "revoked")
		{
			logger.LogWarning("Cannot restore revoked membership {MembershipId}", membershipId);
			throw new InvalidOperationException("Revoked memberships cannot be restored.");
		}

		membership.Status = "active";
		context.UserTenantMemberships.Update(membership);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Membership {MembershipId} restored successfully", membershipId);
	}
}
