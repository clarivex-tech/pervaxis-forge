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

public class UserPressContextRepository : IUserPressContextRepository
{
	private readonly ForgeDbContext _db;

	public UserPressContextRepository(ForgeDbContext db)
	{
		_db = db;
	}

	public async Task<UserPressContext?> GetByUserAndTenantAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default)
	{
		return await _db.UserPressContexts
			.Where(c => c.UserId == userId && c.TenantId == tenantId)
			.FirstOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<UserPressContext>> GetByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
	{
		return await _db.UserPressContexts
			.Where(c => c.TenantId == tenantId)
			.ToListAsync(cancellationToken);
	}

	public async Task<UserPressContext> CreateAsync(UserPressContext context, CancellationToken cancellationToken = default)
	{
		_db.UserPressContexts.Add(context);
		await _db.SaveChangesAsync(cancellationToken);
		return context;
	}

	public async Task<UserPressContext> UpdateAsync(UserPressContext context, CancellationToken cancellationToken = default)
	{
		_db.UserPressContexts.Update(context);
		await _db.SaveChangesAsync(cancellationToken);
		return context;
	}

	public async Task<bool> DeleteAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default)
	{
		var context = await GetByUserAndTenantAsync(userId, tenantId, cancellationToken);
		if (context == null)
			return false;

		context.DeletedAt = DateTime.UtcNow;
		await _db.SaveChangesAsync(cancellationToken);
		return true;
	}
}
