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

public interface IMembershipRepository
{
	Task<UserTenantMembership?> GetByIdAsync(Guid membershipId, CancellationToken cancellationToken = default);
	Task<UserTenantMembership?> GetByUserAndTenantAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default);
	Task<IEnumerable<UserTenantMembership>> ListByUserAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
	Task<IEnumerable<UserTenantMembership>> ListByTenantAsync(Guid tenantId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
	Task<int> GetUserCountByTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
	Task<int> GetTenantCountByUserAsync(Guid userId, CancellationToken cancellationToken = default);
	Task<bool> IsMemberAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default);
	Task<UserTenantMembership> CreateAsync(UserTenantMembership membership, CancellationToken cancellationToken = default);
	Task<UserTenantMembership> UpdateAsync(UserTenantMembership membership, CancellationToken cancellationToken = default);
	Task SuspendAsync(Guid membershipId, CancellationToken cancellationToken = default);
	Task RevokeAsync(Guid membershipId, CancellationToken cancellationToken = default);
	Task RestoreAsync(Guid membershipId, CancellationToken cancellationToken = default);
}
