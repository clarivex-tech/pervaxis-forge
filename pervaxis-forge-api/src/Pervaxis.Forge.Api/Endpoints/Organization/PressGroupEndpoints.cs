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

public static class PressGroupEndpoints
{
	public static void MapPressGroupEndpoints(this WebApplication app)
	{
		var group = app.MapGroup("/api/v1/{tenantId}/groups")
			.WithTags("Groups");

		group.MapPost("", CreateGroup).WithName("CreateGroup");
		group.MapGet("", GetGroups).WithName("GetGroups");
		group.MapGet("{id}", GetGroupById).WithName("GetGroupById");
		group.MapPatch("{id}", UpdateGroup).WithName("UpdateGroup");
		group.MapDelete("{id}", DeleteGroup).WithName("DeleteGroup");
	}

	private static async Task<IResult> CreateGroup(
		Guid tenantId,
		CreatePressGroupRequest req,
		IPressGroupRepository repo,
		CancellationToken ct)
	{
		if (await repo.ExistsAsync(tenantId, req.Name, ct))
			return Results.BadRequest(new { error = "Group name already exists in this tenant" });

		var group = new PressGroup
		{
			Id = Guid.NewGuid(),
			TenantId = tenantId,
			Name = req.Name,
			Code = req.Code,
			IsActive = req.IsActive,
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		};

		await repo.CreateAsync(group, ct);

		var response = MapResponse(group);
		return Results.Created($"/api/v1/{tenantId}/groups/{group.Id}", response);
	}

	private static async Task<IResult> GetGroups(
		Guid tenantId,
		IPressGroupRepository repo,
		CancellationToken ct)
	{
		var groups = await repo.GetByTenantAsync(tenantId, ct);
		var responses = groups.Select(MapResponse).ToList();
		return Results.Ok(responses);
	}

	private static async Task<IResult> GetGroupById(
		Guid tenantId,
		Guid id,
		IPressGroupRepository repo,
		CancellationToken ct)
	{
		var group = await repo.GetByIdAsync(tenantId, id, ct);
		if (group == null)
			return Results.NotFound();

		return Results.Ok(MapResponse(group));
	}

	private static async Task<IResult> UpdateGroup(
		Guid tenantId,
		Guid id,
		UpdatePressGroupRequest req,
		IPressGroupRepository repo,
		CancellationToken ct)
	{
		var group = await repo.GetByIdAsync(tenantId, id, ct);
		if (group == null)
			return Results.NotFound();

		if (!string.IsNullOrEmpty(req.Name))
			group.Name = req.Name;
		if (!string.IsNullOrEmpty(req.Code))
			group.Code = req.Code;
		if (req.IsActive.HasValue)
			group.IsActive = req.IsActive.Value;

		group.UpdatedAt = DateTime.UtcNow;
		await repo.UpdateAsync(group, ct);

		return Results.Ok(MapResponse(group));
	}

	private static async Task<IResult> DeleteGroup(
		Guid tenantId,
		Guid id,
		IPressGroupRepository repo,
		CancellationToken ct)
	{
		var success = await repo.DeleteAsync(tenantId, id, ct);
		if (!success)
			return Results.NotFound();

		return Results.NoContent();
	}

	private static PressGroupResponse MapResponse(PressGroup group) =>
		new()
		{
			Id = group.Id,
			TenantId = group.TenantId,
			Name = group.Name,
			Code = group.Code,
			IsActive = group.IsActive,
			CreatedAt = group.CreatedAt,
			UpdatedAt = group.UpdatedAt
		};
}
