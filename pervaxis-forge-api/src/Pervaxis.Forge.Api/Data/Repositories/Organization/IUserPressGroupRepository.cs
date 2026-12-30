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
/// Repository interface for UserPressGroup entity CRUD and query operations.
/// N:M junction table for user-group membership with tenant isolation.
/// </summary>
public interface IUserPressGroupRepository
{
	Task<UserPressGroup?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
	Task<IReadOnlyList<UserPressGroup>> GetUserGroupsAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken = default);
	Task<IReadOnlyList<UserPressGroup>> GetGroupMembersAsync(Guid groupId, Guid tenantId, CancellationToken cancellationToken = default);
	Task<bool> IsMemberAsync(Guid userId, Guid tenantId, Guid groupId, CancellationToken cancellationToken = default);
	Task<UserPressGroup> CreateAsync(UserPressGroup membership, CancellationToken cancellationToken = default);
	Task<bool> RemoveAsync(Guid userId, Guid tenantId, Guid groupId, CancellationToken cancellationToken = default);
}
