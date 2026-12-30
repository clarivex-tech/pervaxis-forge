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

using Pervaxis.Forge.Api.Data.Entities.Organization;

namespace Pervaxis.Forge.Api.Data.Repositories.Organization;

/// <summary>
/// Repository interface for PressRole entity CRUD and query operations.
/// Enforces tenant isolation.
/// </summary>
public interface IPressRoleRepository
{
	Task<PressRole?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken cancellationToken = default);
	Task<IReadOnlyList<PressRole>> GetByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
	Task<bool> ExistsAsync(Guid tenantId, string name, CancellationToken cancellationToken = default);
	Task<PressRole> CreateAsync(PressRole role, CancellationToken cancellationToken = default);
	Task<PressRole> UpdateAsync(PressRole role, CancellationToken cancellationToken = default);
	Task<bool> DeleteAsync(Guid tenantId, Guid id, CancellationToken cancellationToken = default);
}
