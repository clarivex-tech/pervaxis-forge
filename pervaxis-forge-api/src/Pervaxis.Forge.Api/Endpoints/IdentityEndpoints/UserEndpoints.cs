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

using Microsoft.AspNetCore.Mvc;
using Pervaxis.Forge.Api.Data.Entities.Identity;
using Pervaxis.Forge.Api.Infrastructure.Repositories;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;

namespace Pervaxis.Forge.Api.Endpoints.IdentityEndpoints;

internal static class UserEndpoints
{
	internal static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/v1/users")
			.WithTags("Users")
			.WithName("Users");

		group.MapPost("/", CreateUser)
			.WithName("CreateUser")
			.WithSummary("Create a new user")
			.Produces<UserResponse>(StatusCodes.Status201Created)
			.ProducesValidationProblem(StatusCodes.Status400BadRequest)
			.Produces(StatusCodes.Status409Conflict)
			.RequireAuthorization();

		group.MapGet("/{userId:guid}", GetUser)
			.WithName("GetUser")
			.WithSummary("Get a user by ID")
			.Produces<UserResponse>(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		group.MapGet("/", ListUsers)
			.WithName("ListUsers")
			.WithSummary("List all users with pagination")
			.Produces<ListUsersResponse>(StatusCodes.Status200OK)
			.RequireAuthorization();

		group.MapPatch("/{userId:guid}", UpdateUser)
			.WithName("UpdateUser")
			.WithSummary("Update a user (name, status)")
			.Produces<UserResponse>(StatusCodes.Status200OK)
			.ProducesValidationProblem(StatusCodes.Status400BadRequest)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		group.MapDelete("/{userId:guid}", DeleteUser)
			.WithName("DeleteUser")
			.WithSummary("Soft-delete a user")
			.Produces(StatusCodes.Status204NoContent)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		return app;
	}

	private static async Task<IResult> CreateUser(
		CreateUserRequest request,
		IUserRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("UserEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Creating user with email: {Email}", request.Email);
>>>>>>> origin/develop

		try
		{
			var user = new User
			{
				Email = request.Email,
				CognitoSub = request.CognitoSub,
				FirstName = request.FirstName,
				LastName = request.LastName,
				Status = request.Status ?? "active"
			};

			var created = await repository.CreateAsync(user, cancellationToken);
			var response = MapToResponse(created);

			return Results.Created($"/api/v1/users/{created.Id}", response);
		}
		catch (InvalidOperationException ex)
		{
			logger.LogWarning("Duplicate user data: {Error}", ex.Message);
			return Results.Conflict(new { error = ex.Message });
		}
	}

	private static async Task<IResult> GetUser(
		Guid userId,
		IUserRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("UserEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Fetching user: {UserId}", userId);
>>>>>>> origin/develop

		var user = await repository.GetByIdAsync(userId, cancellationToken);
		if (user == null)
		{
			logger.LogWarning("User not found: {UserId}", userId);
			return Results.NotFound();
		}

		return Results.Ok(MapToResponse(user));
	}

	private static async Task<IResult> ListUsers(
		[FromQuery] int page = 1,
		[FromQuery] int pageSize = 20,
		IUserRepository repository = default!,
		ILoggerFactory loggerFactory = default!,
		CancellationToken cancellationToken = default)
	{
		var logger = loggerFactory.CreateLogger("UserEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Listing users: page={Page}, pageSize={PageSize}", page, pageSize);
>>>>>>> origin/develop

		if (page < 1 || pageSize < 1 || pageSize > 100)
		{
			return Results.BadRequest(new { error = "Invalid pagination parameters" });
		}

		var users = await repository.ListAsync(page, pageSize, cancellationToken);
		var total = await repository.GetTotalCountAsync(cancellationToken);

		var response = new ListUsersResponse(
			Items: users.Select(MapToResponse).ToList(),
			Total: total,
			Page: page,
			PageSize: pageSize,
			TotalPages: (total + pageSize - 1) / pageSize
		);

		return Results.Ok(response);
	}

	private static async Task<IResult> UpdateUser(
		Guid userId,
		UpdateUserRequest request,
		IUserRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("UserEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Updating user: {UserId}", userId);
>>>>>>> origin/develop

		try
		{
			var user = await repository.GetByIdAsync(userId, cancellationToken);
			if (user == null)
			{
				logger.LogWarning("User not found: {UserId}", userId);
				return Results.NotFound();
			}

			// Only update provided fields
			if (!string.IsNullOrEmpty(request.FirstName))
				user.FirstName = request.FirstName;

			if (!string.IsNullOrEmpty(request.LastName))
				user.LastName = request.LastName;

			if (!string.IsNullOrEmpty(request.Status))
				user.Status = request.Status;

			var updated = await repository.UpdateAsync(user, cancellationToken);
			return Results.Ok(MapToResponse(updated));
		}
		catch (KeyNotFoundException ex)
		{
			logger.LogWarning("User not found during update: {Error}", ex.Message);
			return Results.NotFound();
		}
	}

	private static async Task<IResult> DeleteUser(
		Guid userId,
		IUserRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("UserEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Deleting user: {UserId}", userId);
>>>>>>> origin/develop

		try
		{
			await repository.DeleteAsync(userId, cancellationToken);
			return Results.NoContent();
		}
		catch (KeyNotFoundException ex)
		{
			logger.LogWarning("User not found during deletion: {Error}", ex.Message);
			return Results.NotFound();
		}
	}

	private static UserResponse MapToResponse(User user) =>
		new UserResponse(
			Id: user.Id,
			Email: user.Email,
			FirstName: user.FirstName,
			LastName: user.LastName,
			Status: user.Status,
			CreatedAt: user.CreatedAt,
			UpdatedAt: user.UpdatedAt,
			DeletedAt: user.DeletedAt
		);
}
