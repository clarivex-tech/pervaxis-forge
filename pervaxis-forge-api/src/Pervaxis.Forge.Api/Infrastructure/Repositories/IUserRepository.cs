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

public interface IUserRepository
{
	Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
	Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
	Task<User?> GetByCognitoSubAsync(string cognitoSub, CancellationToken cancellationToken = default);
	Task<bool> EmailExistsAsync(string email, Guid? excludeUserId = null, CancellationToken cancellationToken = default);
	Task<bool> CognitoSubExistsAsync(string cognitoSub, Guid? excludeUserId = null, CancellationToken cancellationToken = default);
	Task<IEnumerable<User>> ListAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
	Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);
	Task<User> CreateAsync(User user, CancellationToken cancellationToken = default);
	Task<User> UpdateAsync(User user, CancellationToken cancellationToken = default);
	Task DeleteAsync(Guid userId, CancellationToken cancellationToken = default);
	Task RestoreAsync(Guid userId, CancellationToken cancellationToken = default);
}
