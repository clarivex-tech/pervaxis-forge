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
/// Repository interface for UserPressContext entity CRUD and query operations.
/// One row per user per tenant. Enforces composite unique constraint (UserId, TenantId).
/// </summary>
public interface IUserPressContextRepository
{
	Task<UserPressContext?> GetByUserAndTenantAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default);
	Task<IReadOnlyList<UserPressContext>> GetByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
	Task<UserPressContext> CreateAsync(UserPressContext context, CancellationToken cancellationToken = default);
	Task<UserPressContext> UpdateAsync(UserPressContext context, CancellationToken cancellationToken = default);
	Task<bool> DeleteAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default);
}
