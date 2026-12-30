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

public class PressGroupRepository : IPressGroupRepository
{
	private readonly ForgeDbContext _db;

	public PressGroupRepository(ForgeDbContext db)
	{
		_db = db;
	}

	public async Task<PressGroup?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken = default)
	{
		return await _db.PressGroups
			.Where(g => g.TenantId == tenantId && g.Id == id)
			.FirstOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<PressGroup>> GetByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
	{
		return await _db.PressGroups
			.Where(g => g.TenantId == tenantId)
			.OrderBy(g => g.Name)
			.ToListAsync(cancellationToken);
	}

	public async Task<PressGroup?> GetByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken = default)
	{
		return await _db.PressGroups
			.Where(g => g.TenantId == tenantId && g.Code == code)
			.FirstOrDefaultAsync(cancellationToken);
	}

	public async Task<bool> ExistsAsync(Guid tenantId, string name, CancellationToken cancellationToken = default)
	{
		return await _db.PressGroups
			.Where(g => g.TenantId == tenantId && g.Name == name)
			.AnyAsync(cancellationToken);
	}

	public async Task<PressGroup> CreateAsync(PressGroup group, CancellationToken cancellationToken = default)
	{
		_db.PressGroups.Add(group);
		await _db.SaveChangesAsync(cancellationToken);
		return group;
	}

	public async Task<PressGroup> UpdateAsync(PressGroup group, CancellationToken cancellationToken = default)
	{
		_db.PressGroups.Update(group);
		await _db.SaveChangesAsync(cancellationToken);
		return group;
	}

	public async Task<bool> DeleteAsync(Guid tenantId, Guid id, CancellationToken cancellationToken = default)
	{
		var group = await GetByIdAsync(tenantId, id, cancellationToken);
		if (group == null)
			return false;

		group.DeletedAt = DateTime.UtcNow;
		await _db.SaveChangesAsync(cancellationToken);
		return true;
	}
}
