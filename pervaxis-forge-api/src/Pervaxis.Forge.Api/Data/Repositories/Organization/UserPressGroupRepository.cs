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
using Pervaxis.Forge.Api.Data.Entities.Organization;

namespace Pervaxis.Forge.Api.Data.Repositories.Organization;

public class UserPressGroupRepository : IUserPressGroupRepository
{
	private readonly ForgeDbContext _db;

	public UserPressGroupRepository(ForgeDbContext db)
	{
		_db = db;
	}

	public async Task<UserPressGroup?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{
		return await _db.UserPressGroups
			.Where(m => m.Id == id)
			.FirstOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<UserPressGroup>> GetUserGroupsAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default)
	{
		return await _db.UserPressGroups
			.Where(m => m.UserId == userId && m.TenantId == tenantId)
			.OrderBy(m => m.PressGroupId)
			.ToListAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<UserPressGroup>> GetGroupMembersAsync(Guid groupId, Guid tenantId, CancellationToken cancellationToken = default)
	{
		return await _db.UserPressGroups
			.Where(m => m.PressGroupId == groupId && m.TenantId == tenantId)
			.OrderBy(m => m.UserId)
			.ToListAsync(cancellationToken);
	}

	public async Task<bool> IsMemberAsync(Guid userId, Guid tenantId, Guid groupId, CancellationToken cancellationToken = default)
	{
		return await _db.UserPressGroups
			.Where(m => m.UserId == userId && m.TenantId == tenantId && m.PressGroupId == groupId)
			.AnyAsync(cancellationToken);
	}

	public async Task<UserPressGroup> CreateAsync(UserPressGroup membership, CancellationToken cancellationToken = default)
	{
		_db.UserPressGroups.Add(membership);
		await _db.SaveChangesAsync(cancellationToken);
		return membership;
	}

	public async Task<bool> RemoveAsync(Guid userId, Guid tenantId, Guid groupId, CancellationToken cancellationToken = default)
	{
		var membership = await _db.UserPressGroups
			.Where(m => m.UserId == userId && m.TenantId == tenantId && m.PressGroupId == groupId)
			.FirstOrDefaultAsync(cancellationToken);

		if (membership == null)
			return false;

		membership.DeletedAt = DateTime.UtcNow;
		await _db.SaveChangesAsync(cancellationToken);
		return true;
	}
}
