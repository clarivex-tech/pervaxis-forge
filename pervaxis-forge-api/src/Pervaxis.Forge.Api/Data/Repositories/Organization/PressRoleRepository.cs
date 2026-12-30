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

public class PressRoleRepository : IPressRoleRepository
{
	private readonly ForgeDbContext _db;

	public PressRoleRepository(ForgeDbContext db)
	{
		_db = db;
	}

	public async Task<PressRole?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken = default)
	{
		return await _db.PressRoles
			.Where(r => r.TenantId == tenantId && r.Id == id)
			.FirstOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<PressRole>> GetByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
	{
		return await _db.PressRoles
			.Where(r => r.TenantId == tenantId)
			.OrderBy(r => r.Name)
			.ToListAsync(cancellationToken);
	}

	public async Task<bool> ExistsAsync(Guid tenantId, string name, CancellationToken cancellationToken = default)
	{
		return await _db.PressRoles
			.Where(r => r.TenantId == tenantId && r.Name == name)
			.AnyAsync(cancellationToken);
	}

	public async Task<PressRole> CreateAsync(PressRole role, CancellationToken cancellationToken = default)
	{
		_db.PressRoles.Add(role);
		await _db.SaveChangesAsync(cancellationToken);
		return role;
	}

	public async Task<PressRole> UpdateAsync(PressRole role, CancellationToken cancellationToken = default)
	{
		_db.PressRoles.Update(role);
		await _db.SaveChangesAsync(cancellationToken);
		return role;
	}

	public async Task<bool> DeleteAsync(Guid tenantId, Guid id, CancellationToken cancellationToken = default)
	{
		var role = await GetByIdAsync(tenantId, id, cancellationToken);
		if (role == null)
			return false;

		_db.PressRoles.Remove(role);
		await _db.SaveChangesAsync(cancellationToken);
		return true;
	}
}
