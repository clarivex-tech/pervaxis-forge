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

public static class UserPressGroupEndpoints
{
	public static void MapUserPressGroupEndpoints(this WebApplication app)
	{
		var group = app.MapGroup("/api/v1/{tenantId}/users/{userId}/groups")
			.WithTags("UserGroups");

		group.MapPost("", AddUserToGroup).WithName("AddUserToGroup");
		group.MapGet("", GetUserGroups).WithName("GetUserGroups");
		group.MapDelete("{groupId}", RemoveUserFromGroup).WithName("RemoveUserFromGroup");
	}

	private static async Task<IResult> AddUserToGroup(
		Guid tenantId,
		Guid userId,
		CreateUserPressGroupRequest req,
		IUserPressGroupRepository repo,
		CancellationToken ct)
	{
		var isMember = await repo.IsMemberAsync(userId, tenantId, req.PressGroupId, ct);
		if (isMember)
			return Results.BadRequest(new { error = "User is already a member of this group" });

		var membership = new UserPressGroup
		{
			Id = Guid.NewGuid(),
			UserId = userId,
			TenantId = tenantId,
			PressGroupId = req.PressGroupId,
			JoinedAt = DateTime.UtcNow
		};

		await repo.CreateAsync(membership, ct);

		var response = MapResponse(membership);
		return Results.Created($"/api/v1/{tenantId}/users/{userId}/groups/{req.PressGroupId}", response);
	}

	private static async Task<IResult> GetUserGroups(
		Guid tenantId,
		Guid userId,
		IUserPressGroupRepository repo,
		CancellationToken ct)
	{
		var memberships = await repo.GetUserGroupsAsync(userId, tenantId, ct);
		var responses = memberships.Select(MapResponse).ToList();
		return Results.Ok(responses);
	}

	private static async Task<IResult> RemoveUserFromGroup(
		Guid tenantId,
		Guid userId,
		Guid groupId,
		IUserPressGroupRepository repo,
		CancellationToken ct)
	{
		var success = await repo.RemoveAsync(userId, tenantId, groupId, ct);
		if (!success)
			return Results.NotFound();

		return Results.NoContent();
	}

	private static UserPressGroupResponse MapResponse(UserPressGroup membership) =>
		new()
		{
			Id = membership.Id,
			UserId = membership.UserId,
			TenantId = membership.TenantId,
			PressGroupId = membership.PressGroupId,
			JoinedAt = membership.JoinedAt
		};
}
