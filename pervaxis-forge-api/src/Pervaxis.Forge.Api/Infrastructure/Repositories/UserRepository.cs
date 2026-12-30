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
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities.Identity;

namespace Pervaxis.Forge.Api.Infrastructure.Repositories;

public class UserRepository(ForgeDbContext context, ILogger<UserRepository> logger) : IUserRepository
{
	public async Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching user with ID {UserId}", userId);
		return await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
	}

	public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching user with email {Email}", email);
		return await context.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
	}

	public async Task<User?> GetByCognitoSubAsync(string cognitoSub, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching user with Cognito sub {CognitoSub}", cognitoSub);
		return await context.Users.FirstOrDefaultAsync(u => u.CognitoSub == cognitoSub, cancellationToken);
	}

	public async Task<bool> EmailExistsAsync(string email, Guid? excludeUserId = null, CancellationToken cancellationToken = default)
	{
		var query = context.Users.Where(u => u.Email == email);
		if (excludeUserId.HasValue)
		{
			query = query.Where(u => u.Id != excludeUserId.Value);
		}
		return await query.AnyAsync(cancellationToken);
	}

	public async Task<bool> CognitoSubExistsAsync(string cognitoSub, Guid? excludeUserId = null, CancellationToken cancellationToken = default)
	{
		var query = context.Users.Where(u => u.CognitoSub == cognitoSub);
		if (excludeUserId.HasValue)
		{
			query = query.Where(u => u.Id != excludeUserId.Value);
		}
		return await query.AnyAsync(cancellationToken);
	}

	public async Task<IEnumerable<User>> ListAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Listing users with pagination: page {Page}, pageSize {PageSize}", page, pageSize);
		return await context.Users
			.OrderBy(u => u.Email)
			.Skip((page - 1) * pageSize)
			.Take(pageSize)
			.ToListAsync(cancellationToken);
	}

	public async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
	{
		return await context.Users.CountAsync(cancellationToken);
	}

	public async Task<User> CreateAsync(User user, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Creating user with email {Email}", user.Email);

		// Check for duplicate email
		if (await EmailExistsAsync(user.Email, cancellationToken: cancellationToken))
		{
			logger.LogWarning("User email {Email} already exists", user.Email);
			throw new InvalidOperationException($"User email '{user.Email}' already exists.");
		}

		// Check for duplicate cognito sub
		if (await CognitoSubExistsAsync(user.CognitoSub, cancellationToken: cancellationToken))
		{
			logger.LogWarning("User Cognito sub {CognitoSub} already exists", user.CognitoSub);
			throw new InvalidOperationException($"User Cognito sub '{user.CognitoSub}' already exists.");
		}

		user.Id = Guid.NewGuid();
		user.CreatedAt = DateTime.UtcNow;
		user.UpdatedAt = DateTime.UtcNow;
		user.DeletedAt = null;

		context.Users.Add(user);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("User created successfully: {UserId}", user.Id);
		return user;
	}

	public async Task<User> UpdateAsync(User user, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Updating user {UserId}", user.Id);

		var existing = await context.Users.FirstOrDefaultAsync(u => u.Id == user.Id, cancellationToken);
		if (existing == null)
		{
			logger.LogWarning("User {UserId} not found", user.Id);
			throw new KeyNotFoundException($"User with ID {user.Id} not found.");
		}

		// Email and CognitoSub are immutable - never update them
		existing.FirstName = user.FirstName;
		existing.LastName = user.LastName;
		existing.Status = user.Status;
		existing.Metadata = user.Metadata;
		existing.UpdatedAt = DateTime.UtcNow;

		context.Users.Update(existing);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("User {UserId} updated successfully", user.Id);
		return existing;
	}

	public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Soft-deleting user {UserId}", userId);

		var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
		if (user == null)
		{
			logger.LogWarning("User {UserId} not found for deletion", userId);
			throw new KeyNotFoundException($"User with ID {userId} not found.");
		}

		user.DeletedAt = DateTime.UtcNow;
		context.Users.Update(user);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("User {UserId} soft-deleted successfully", userId);
	}

	public async Task RestoreAsync(Guid userId, CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Restoring user {UserId}", userId);

		var user = await context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
		if (user == null)
		{
			logger.LogWarning("User {UserId} not found for restoration", userId);
			throw new KeyNotFoundException($"User with ID {userId} not found.");
		}

		user.DeletedAt = null;
		context.Users.Update(user);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("User {UserId} restored successfully", userId);
	}
}
