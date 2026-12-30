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

public interface ITenantRepository
{
	Task<Tenant?> GetByIdAsync(Guid tenantId, CancellationToken cancellationToken = default);
	Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
	Task<bool> SlugExistsAsync(string slug, Guid? excludeTenantId = null, CancellationToken cancellationToken = default);
	Task<IEnumerable<Tenant>> ListAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
	Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);
	Task<Tenant> CreateAsync(Tenant tenant, CancellationToken cancellationToken = default);
	Task<Tenant> UpdateAsync(Tenant tenant, CancellationToken cancellationToken = default);
	Task DeleteAsync(Guid tenantId, CancellationToken cancellationToken = default);
	Task RestoreAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
