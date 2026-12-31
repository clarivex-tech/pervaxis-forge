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

public static class PressRoleEndpoints
{
	public static void MapPressRoleEndpoints(this WebApplication app)
	{
		var group = app.MapGroup("/api/v1/{tenantId}/roles")
			.WithTags("Roles");

		group.MapPost("", CreateRole).WithName("CreateRole");
		group.MapGet("", GetRoles).WithName("GetRoles");
		group.MapGet("{id}", GetRoleById).WithName("GetRoleById");
		group.MapPatch("{id}", UpdateRole).WithName("UpdateRole");
		group.MapDelete("{id}", DeleteRole).WithName("DeleteRole");
	}

	private static async Task<IResult> CreateRole(
		Guid tenantId,
		CreatePressRoleRequest req,
		IPressRoleRepository repo,
		CancellationToken ct)
	{
		if (await repo.ExistsAsync(tenantId, req.Name, ct))
			return Results.BadRequest(new { error = "Role name already exists in this tenant" });

		var role = new PressRole
		{
			Id = Guid.NewGuid(),
			TenantId = tenantId,
			Name = req.Name,
			Permissions = req.Permissions.ToList(),
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		};

		await repo.CreateAsync(role, ct);

		var response = MapResponse(role);
		return Results.Created($"/api/v1/{tenantId}/roles/{role.Id}", response);
	}

	private static async Task<IResult> GetRoles(
		Guid tenantId,
		IPressRoleRepository repo,
		CancellationToken ct)
	{
		var roles = await repo.GetByTenantAsync(tenantId, ct);
		var responses = roles.Select(MapResponse).ToList();
		return Results.Ok(responses);
	}

	private static async Task<IResult> GetRoleById(
		Guid tenantId,
		Guid id,
		IPressRoleRepository repo,
		CancellationToken ct)
	{
		var role = await repo.GetByIdAsync(tenantId, id, ct);
		if (role == null)
			return Results.NotFound();

		return Results.Ok(MapResponse(role));
	}

	private static async Task<IResult> UpdateRole(
		Guid tenantId,
		Guid id,
		UpdatePressRoleRequest req,
		IPressRoleRepository repo,
		CancellationToken ct)
	{
		var role = await repo.GetByIdAsync(tenantId, id, ct);
		if (role == null)
			return Results.NotFound();

		if (!string.IsNullOrEmpty(req.Name))
			role.Name = req.Name;
		if (req.Permissions != null)
			role.Permissions = req.Permissions.ToList();

		role.UpdatedAt = DateTime.UtcNow;
		await repo.UpdateAsync(role, ct);

		return Results.Ok(MapResponse(role));
	}

	private static async Task<IResult> DeleteRole(
		Guid tenantId,
		Guid id,
		IPressRoleRepository repo,
		CancellationToken ct)
	{
		var success = await repo.DeleteAsync(tenantId, id, ct);
		if (!success)
			return Results.NotFound();

		return Results.NoContent();
	}

	private static PressRoleResponse MapResponse(PressRole role) =>
		new()
		{
			Id = role.Id,
			TenantId = role.TenantId,
			Name = role.Name,
			Permissions = (role.Permissions ?? []).AsReadOnly(),
			CreatedAt = role.CreatedAt,
			UpdatedAt = role.UpdatedAt
		};
}
