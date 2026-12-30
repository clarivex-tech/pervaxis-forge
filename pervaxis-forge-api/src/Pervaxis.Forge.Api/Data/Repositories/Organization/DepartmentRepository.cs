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

public class DepartmentRepository : IDepartmentRepository
{
	private readonly ForgeDbContext _db;

	public DepartmentRepository(ForgeDbContext db)
	{
		_db = db;
	}

	public async Task<Department?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken = default)
	{
		return await _db.Departments
			.Where(d => d.TenantId == tenantId && d.Id == id)
			.FirstOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyList<Department>> GetByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
	{
		return await _db.Departments
			.Where(d => d.TenantId == tenantId)
			.OrderBy(d => d.Name)
			.ToListAsync(cancellationToken);
	}

	public async Task<Department?> GetByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken = default)
	{
		return await _db.Departments
			.Where(d => d.TenantId == tenantId && d.Code == code)
			.FirstOrDefaultAsync(cancellationToken);
	}

	public async Task<bool> ExistsAsync(Guid tenantId, string name, CancellationToken cancellationToken = default)
	{
		return await _db.Departments
			.Where(d => d.TenantId == tenantId && d.Name == name)
			.AnyAsync(cancellationToken);
	}

	public async Task<Department> CreateAsync(Department department, CancellationToken cancellationToken = default)
	{
		_db.Departments.Add(department);
		await _db.SaveChangesAsync(cancellationToken);
		return department;
	}

	public async Task<Department> UpdateAsync(Department department, CancellationToken cancellationToken = default)
	{
		_db.Departments.Update(department);
		await _db.SaveChangesAsync(cancellationToken);
		return department;
	}

	public async Task<bool> DeleteAsync(Guid tenantId, Guid id, CancellationToken cancellationToken = default)
	{
		var dept = await GetByIdAsync(tenantId, id, cancellationToken);
		if (dept == null)
			return false;

		dept.DeletedAt = DateTime.UtcNow;
		await _db.SaveChangesAsync(cancellationToken);
		return true;
	}
}
