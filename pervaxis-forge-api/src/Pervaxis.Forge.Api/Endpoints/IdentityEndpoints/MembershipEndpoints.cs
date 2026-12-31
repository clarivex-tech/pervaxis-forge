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

internal static class MembershipEndpoints
{
	internal static IEndpointRouteBuilder MapMembershipEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/v1/memberships")
			.WithTags("Memberships")
			.WithName("Memberships");

		group.MapPost("/", CreateMembership)
			.WithName("CreateMembership")
			.WithSummary("Add a user to a tenant with a role")
			.Produces<MembershipResponse>(StatusCodes.Status201Created)
			.ProducesValidationProblem(StatusCodes.Status400BadRequest)
			.Produces(StatusCodes.Status409Conflict)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		group.MapGet("/{membershipId:guid}", GetMembership)
			.WithName("GetMembership")
			.WithSummary("Get a membership by ID")
			.Produces<MembershipResponse>(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		group.MapGet("/user/{userId:guid}", ListMembershipsByUser)
			.WithName("ListMembershipsByUser")
			.WithSummary("List all memberships for a user")
			.Produces<ListMembershipsResponse>(StatusCodes.Status200OK)
			.RequireAuthorization();

		group.MapGet("/tenant/{tenantId:guid}", ListMembershipsByTenant)
			.WithName("ListMembershipsByTenant")
			.WithSummary("List all memberships in a tenant")
			.Produces<ListMembershipsResponse>(StatusCodes.Status200OK)
			.RequireAuthorization();

		group.MapPatch("/{membershipId:guid}", UpdateMembership)
			.WithName("UpdateMembership")
			.WithSummary("Update a membership (role)")
			.Produces<MembershipResponse>(StatusCodes.Status200OK)
			.ProducesValidationProblem(StatusCodes.Status400BadRequest)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		group.MapPost("/{membershipId:guid}/suspend", SuspendMembership)
			.WithName("SuspendMembership")
			.WithSummary("Suspend a membership (revoke access temporarily)")
			.Produces(StatusCodes.Status204NoContent)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		group.MapPost("/{membershipId:guid}/revoke", RevokeMembership)
			.WithName("RevokeMembership")
			.WithSummary("Revoke a membership permanently")
			.Produces(StatusCodes.Status204NoContent)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		group.MapPost("/{membershipId:guid}/restore", RestoreMembership)
			.WithName("RestoreMembership")
			.WithSummary("Restore a suspended membership")
			.Produces(StatusCodes.Status204NoContent)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		return app;
	}

	private static async Task<IResult> CreateMembership(
		CreateMembershipRequest request,
		IMembershipRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("MembershipEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Creating membership: user {UserId}, tenant {TenantId}, role {RoleId}", request.UserId, request.TenantId, request.RoleId);
>>>>>>> origin/develop

		try
		{
			var membership = new UserTenantMembership
			{
				UserId = request.UserId,
				TenantId = request.TenantId,
				RoleId = request.RoleId,
				ActivatedBy = request.ActivatedBy
			};

			var created = await repository.CreateAsync(membership, cancellationToken);
			var response = MapToResponse(created);

			return Results.Created($"/api/v1/memberships/{created.Id}", response);
		}
		catch (InvalidOperationException ex)
		{
			logger.LogWarning("Duplicate membership: {Error}", ex.Message);
			return Results.Conflict(new { error = ex.Message });
		}
		catch (KeyNotFoundException ex)
		{
			logger.LogWarning("Related entity not found: {Error}", ex.Message);
			return Results.NotFound(new { error = ex.Message });
		}
	}

	private static async Task<IResult> GetMembership(
		Guid membershipId,
		IMembershipRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("MembershipEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Fetching membership: {MembershipId}", membershipId);
>>>>>>> origin/develop

		var membership = await repository.GetByIdAsync(membershipId, cancellationToken);
		if (membership == null)
		{
			logger.LogWarning("Membership not found: {MembershipId}", membershipId);
			return Results.NotFound();
		}

		return Results.Ok(MapToResponse(membership));
	}

	private static async Task<IResult> ListMembershipsByUser(
		Guid userId,
		[FromQuery] int page = 1,
		[FromQuery] int pageSize = 20,
		IMembershipRepository repository = default!,
		ILoggerFactory loggerFactory = default!,
		CancellationToken cancellationToken = default)
	{
		var logger = loggerFactory.CreateLogger("MembershipEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Listing memberships for user {UserId}: page={Page}, pageSize={PageSize}", userId, page, pageSize);
>>>>>>> origin/develop

		if (page < 1 || pageSize < 1 || pageSize > 100)
		{
			return Results.BadRequest(new { error = "Invalid pagination parameters" });
		}

		var memberships = await repository.ListByUserAsync(userId, page, pageSize, cancellationToken);
		var total = await repository.GetTenantCountByUserAsync(userId, cancellationToken);

		var response = new ListMembershipsResponse(
			Items: memberships.Select(MapToResponse).ToList(),
			Total: total,
			Page: page,
			PageSize: pageSize,
			TotalPages: (total + pageSize - 1) / pageSize
		);

		return Results.Ok(response);
	}

	private static async Task<IResult> ListMembershipsByTenant(
		Guid tenantId,
		[FromQuery] int page = 1,
		[FromQuery] int pageSize = 20,
		IMembershipRepository repository = default!,
		ILoggerFactory loggerFactory = default!,
		CancellationToken cancellationToken = default)
	{
		var logger = loggerFactory.CreateLogger("MembershipEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Listing memberships for tenant {TenantId}: page={Page}, pageSize={PageSize}", tenantId, page, pageSize);
>>>>>>> origin/develop

		if (page < 1 || pageSize < 1 || pageSize > 100)
		{
			return Results.BadRequest(new { error = "Invalid pagination parameters" });
		}

		var memberships = await repository.ListByTenantAsync(tenantId, page, pageSize, cancellationToken);
		var total = await repository.GetUserCountByTenantAsync(tenantId, cancellationToken);

		var response = new ListMembershipsResponse(
			Items: memberships.Select(MapToResponse).ToList(),
			Total: total,
			Page: page,
			PageSize: pageSize,
			TotalPages: (total + pageSize - 1) / pageSize
		);

		return Results.Ok(response);
	}

	private static async Task<IResult> UpdateMembership(
		Guid membershipId,
		UpdateMembershipRequest request,
		IMembershipRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("MembershipEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Updating membership: {MembershipId}", membershipId);
>>>>>>> origin/develop

		try
		{
			var membership = await repository.GetByIdAsync(membershipId, cancellationToken);
			if (membership == null)
			{
				logger.LogWarning("Membership not found: {MembershipId}", membershipId);
				return Results.NotFound();
			}

			// Only update provided fields
			if (request.RoleId.HasValue)
				membership.RoleId = request.RoleId.Value;

			var updated = await repository.UpdateAsync(membership, cancellationToken);
			return Results.Ok(MapToResponse(updated));
		}
		catch (KeyNotFoundException ex)
		{
			logger.LogWarning("Membership not found during update: {Error}", ex.Message);
			return Results.NotFound();
		}
	}

	private static async Task<IResult> SuspendMembership(
		Guid membershipId,
		IMembershipRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("MembershipEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Suspending membership: {MembershipId}", membershipId);
>>>>>>> origin/develop

		try
		{
			await repository.SuspendAsync(membershipId, cancellationToken);
			return Results.NoContent();
		}
		catch (KeyNotFoundException ex)
		{
			logger.LogWarning("Membership not found during suspension: {Error}", ex.Message);
			return Results.NotFound();
		}
	}

	private static async Task<IResult> RevokeMembership(
		Guid membershipId,
		IMembershipRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("MembershipEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Revoking membership: {MembershipId}", membershipId);
>>>>>>> origin/develop

		try
		{
			await repository.RevokeAsync(membershipId, cancellationToken);
			return Results.NoContent();
		}
		catch (KeyNotFoundException ex)
		{
			logger.LogWarning("Membership not found during revocation: {Error}", ex.Message);
			return Results.NotFound();
		}
	}

	private static async Task<IResult> RestoreMembership(
		Guid membershipId,
		IMembershipRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("MembershipEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Restoring membership: {MembershipId}", membershipId);
>>>>>>> origin/develop

		try
		{
			await repository.RestoreAsync(membershipId, cancellationToken);
			return Results.NoContent();
		}
		catch (KeyNotFoundException ex)
		{
			logger.LogWarning("Membership not found during restoration: {Error}", ex.Message);
			return Results.NotFound();
		}
		catch (InvalidOperationException ex)
		{
			logger.LogWarning("Cannot restore membership: {Error}", ex.Message);
			return Results.BadRequest(new { error = ex.Message });
		}
	}

	private static MembershipResponse MapToResponse(UserTenantMembership membership) =>
		new MembershipResponse(
			Id: membership.Id,
			UserId: membership.UserId,
			TenantId: membership.TenantId,
			RoleId: membership.RoleId,
			Status: membership.Status,
			JoinedAt: membership.JoinedAt,
			ActivatedBy: membership.ActivatedBy
		);
}
