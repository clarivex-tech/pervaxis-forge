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

public static class DepartmentEndpoints
{
	public static void MapDepartmentEndpoints(this WebApplication app)
	{
		var group = app.MapGroup("/api/v1/{tenantId}/departments")
			.WithTags("Departments");

		group.MapPost("", CreateDepartment).WithName("CreateDepartment");
		group.MapGet("", GetDepartments).WithName("GetDepartments");
		group.MapGet("{id}", GetDepartmentById).WithName("GetDepartmentById");
		group.MapPatch("{id}", UpdateDepartment).WithName("UpdateDepartment");
		group.MapDelete("{id}", DeleteDepartment).WithName("DeleteDepartment");
	}

	private static async Task<IResult> CreateDepartment(
		Guid tenantId,
		CreateDepartmentRequest req,
		IDepartmentRepository repo,
		CancellationToken ct)
	{
		if (await repo.ExistsAsync(tenantId, req.Name, ct))
			return Results.BadRequest(new { error = "Department name already exists in this tenant" });

		var dept = new Department
		{
			Id = Guid.NewGuid(),
			TenantId = tenantId,
			Name = req.Name,
			Code = req.Code,
			IsActive = req.IsActive,
			CreatedAt = DateTime.UtcNow,
			UpdatedAt = DateTime.UtcNow
		};

		await repo.CreateAsync(dept, ct);

		var response = MapResponse(dept);
		return Results.Created($"/api/v1/{tenantId}/departments/{dept.Id}", response);
	}

	private static async Task<IResult> GetDepartments(
		Guid tenantId,
		IDepartmentRepository repo,
		CancellationToken ct)
	{
		var depts = await repo.GetByTenantAsync(tenantId, ct);
		var responses = depts.Select(MapResponse).ToList();
		return Results.Ok(responses);
	}

	private static async Task<IResult> GetDepartmentById(
		Guid tenantId,
		Guid id,
		IDepartmentRepository repo,
		CancellationToken ct)
	{
		var dept = await repo.GetByIdAsync(tenantId, id, ct);
		if (dept == null)
			return Results.NotFound();

		return Results.Ok(MapResponse(dept));
	}

	private static async Task<IResult> UpdateDepartment(
		Guid tenantId,
		Guid id,
		UpdateDepartmentRequest req,
		IDepartmentRepository repo,
		CancellationToken ct)
	{
		var dept = await repo.GetByIdAsync(tenantId, id, ct);
		if (dept == null)
			return Results.NotFound();

		if (!string.IsNullOrEmpty(req.Name))
			dept.Name = req.Name;
		if (!string.IsNullOrEmpty(req.Code))
			dept.Code = req.Code;
		if (req.IsActive.HasValue)
			dept.IsActive = req.IsActive.Value;

		dept.UpdatedAt = DateTime.UtcNow;
		await repo.UpdateAsync(dept, ct);

		return Results.Ok(MapResponse(dept));
	}

	private static async Task<IResult> DeleteDepartment(
		Guid tenantId,
		Guid id,
		IDepartmentRepository repo,
		CancellationToken ct)
	{
		var success = await repo.DeleteAsync(tenantId, id, ct);
		if (!success)
			return Results.NotFound();

		return Results.NoContent();
	}

	private static DepartmentResponse MapResponse(Department dept) =>
		new()
		{
			Id = dept.Id,
			TenantId = dept.TenantId,
			Name = dept.Name,
			Code = dept.Code,
			IsActive = dept.IsActive,
			CreatedAt = dept.CreatedAt,
			UpdatedAt = dept.UpdatedAt
		};
}
