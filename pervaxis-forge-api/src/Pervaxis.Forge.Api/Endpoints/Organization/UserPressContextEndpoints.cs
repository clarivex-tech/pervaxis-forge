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
using Pervaxis.Forge.Api.Data.Repositories.Organization;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;

namespace Pervaxis.Forge.Api.Endpoints.Organization;

public static class UserPressContextEndpoints
{
	public static void MapUserPressContextEndpoints(this WebApplication app)
	{
		var group = app.MapGroup("/api/v1/{tenantId}/users/{userId}/context")
			.WithTags("UserContext");

		group.MapPost("", CreateContext).WithName("CreateUserContext");
		group.MapGet("", GetContext).WithName("GetUserContext");
		group.MapPatch("", UpdateContext).WithName("UpdateUserContext");
		group.MapDelete("", DeleteContext).WithName("DeleteUserContext");
	}

	private static async Task<IResult> CreateContext(
		Guid tenantId,
		Guid userId,
		CreateUserPressContextRequest req,
		IUserPressContextRepository repo,
		CancellationToken ct)
	{
		var existing = await repo.GetByUserAndTenantAsync(userId, tenantId, ct);
		if (existing != null)
			return Results.BadRequest(new { error = "User context already exists for this tenant" });

		var context = new UserPressContext
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			TenantId = tenantId,
			DepartmentId = req.DepartmentId,
			PressRoleId = req.PressRoleId,
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		};

		await repo.CreateAsync(context, ct);

		var response = MapResponse(context);
		return Results.Created($"/api/v1/{tenantId}/users/{userId}/context", response);
	}

	private static async Task<IResult> GetContext(
		Guid tenantId,
		Guid userId,
		IUserPressContextRepository repo,
		CancellationToken ct)
	{
		var context = await repo.GetByUserAndTenantAsync(userId, tenantId, ct);
		if (context == null)
			return Results.NotFound();

		return Results.Ok(MapResponse(context));
	}

	private static async Task<IResult> UpdateContext(
		Guid tenantId,
		Guid userId,
		UpdateUserPressContextRequest req,
		IUserPressContextRepository repo,
		CancellationToken ct)
	{
		var context = await repo.GetByUserAndTenantAsync(userId, tenantId, ct);
		if (context == null)
			return Results.NotFound();

		if (req.DepartmentId.HasValue)
			context.DepartmentId = req.DepartmentId;
		if (req.PressRoleId.HasValue)
			context.PressRoleId = req.PressRoleId;

		context.UpdatedAt = DateTime.UtcNow;
		await repo.UpdateAsync(context, ct);

		return Results.Ok(MapResponse(context));
	}

	private static async Task<IResult> DeleteContext(
		Guid tenantId,
		Guid userId,
		IUserPressContextRepository repo,
		CancellationToken ct)
	{
		var success = await repo.DeleteAsync(userId, tenantId, ct);
		if (!success)
			return Results.NotFound();

		return Results.NoContent();
	}

	private static UserPressContextResponse MapResponse(UserPressContext context) =>
		new()
		{
			Id = context.Id,
			UserId = context.UserId,
			TenantId = context.TenantId,
			DepartmentId = context.DepartmentId,
			PressRoleId = context.PressRoleId,
			CreatedAt = context.CreatedAt,
			UpdatedAt = context.UpdatedAt
		};
}
