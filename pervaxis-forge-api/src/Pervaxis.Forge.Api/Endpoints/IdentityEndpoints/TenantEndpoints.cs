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

internal static class TenantEndpoints
{
	internal static IEndpointRouteBuilder MapTenantEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/v1/tenants")
			.WithTags("Tenants")
			.WithName("Tenants");

		group.MapPost("/", CreateTenant)
			.WithName("CreateTenant")
			.WithSummary("Create a new tenant")
			.Produces<TenantResponse>(StatusCodes.Status201Created)
			.ProducesValidationProblem(StatusCodes.Status400BadRequest)
			.Produces(StatusCodes.Status409Conflict)
			.RequireAuthorization();

		group.MapGet("/{tenantId:guid}", GetTenant)
			.WithName("GetTenant")
			.WithSummary("Get a tenant by ID")
			.Produces<TenantResponse>(StatusCodes.Status200OK)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		group.MapGet("/", ListTenants)
			.WithName("ListTenants")
			.WithSummary("List all tenants with pagination")
			.Produces<ListTenantsResponse>(StatusCodes.Status200OK)
			.RequireAuthorization();

		group.MapPatch("/{tenantId:guid}", UpdateTenant)
			.WithName("UpdateTenant")
			.WithSummary("Update a tenant (name, status, Frappe fields)")
			.Produces<TenantResponse>(StatusCodes.Status200OK)
			.ProducesValidationProblem(StatusCodes.Status400BadRequest)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		group.MapDelete("/{tenantId:guid}", DeleteTenant)
			.WithName("DeleteTenant")
			.WithSummary("Soft-delete a tenant")
			.Produces(StatusCodes.Status204NoContent)
			.Produces(StatusCodes.Status404NotFound)
			.RequireAuthorization();

		return app;
	}

	private static async Task<IResult> CreateTenant(
		CreateTenantRequest request,
		ITenantRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("TenantEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Creating tenant with slug: {Slug}", request.Slug);
>>>>>>> origin/develop

		try
		{
			var tenant = new Tenant
			{
				Slug = request.Slug,
				Name = request.Name,
				FrappeCompanyId = request.FrappeCompanyId,
				FrappeSiteUrl = request.FrappeSiteUrl,
				Status = request.Status ?? "active"
			};

			var created = await repository.CreateAsync(tenant, cancellationToken);
			var response = MapToResponse(created);

			return Results.Created($"/api/v1/tenants/{created.Id}", response);
		}
		catch (InvalidOperationException ex)
		{
			logger.LogWarning("Duplicate slug: {Slug}", request.Slug);
			return Results.Conflict(new { error = ex.Message });
		}
	}

	private static async Task<IResult> GetTenant(
		Guid tenantId,
		ITenantRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("TenantEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Fetching tenant: {TenantId}", tenantId);
>>>>>>> origin/develop

		var tenant = await repository.GetByIdAsync(tenantId, cancellationToken);
		if (tenant == null)
		{
			logger.LogWarning("Tenant not found: {TenantId}", tenantId);
			return Results.NotFound();
		}

		return Results.Ok(MapToResponse(tenant));
	}

	private static async Task<IResult> ListTenants(
		[FromQuery] int page = 1,
		[FromQuery] int pageSize = 20,
		ITenantRepository repository = default!,
		ILoggerFactory loggerFactory = default!,
		CancellationToken cancellationToken = default)
	{
		var logger = loggerFactory.CreateLogger("TenantEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Listing tenants: page={Page}, pageSize={PageSize}", page, pageSize);
>>>>>>> origin/develop

		if (page < 1 || pageSize < 1 || pageSize > 100)
		{
			return Results.BadRequest(new { error = "Invalid pagination parameters" });
		}

		var tenants = await repository.ListAsync(page, pageSize, cancellationToken);
		var total = await repository.GetTotalCountAsync(cancellationToken);

		var response = new ListTenantsResponse(
			Items: tenants.Select(MapToResponse).ToList(),
			Total: total,
			Page: page,
			PageSize: pageSize,
			TotalPages: (total + pageSize - 1) / pageSize
		);

		return Results.Ok(response);
	}

	private static async Task<IResult> UpdateTenant(
		Guid tenantId,
		UpdateTenantRequest request,
		ITenantRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("TenantEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Updating tenant: {TenantId}", tenantId);
>>>>>>> origin/develop

		try
		{
			var tenant = await repository.GetByIdAsync(tenantId, cancellationToken);
			if (tenant == null)
			{
				logger.LogWarning("Tenant not found: {TenantId}", tenantId);
				return Results.NotFound();
			}

			// Only update provided fields
			if (!string.IsNullOrEmpty(request.Name))
				tenant.Name = request.Name;

			if (!string.IsNullOrEmpty(request.Status))
				tenant.Status = request.Status;

			if (!string.IsNullOrEmpty(request.FrappeCompanyId))
				tenant.FrappeCompanyId = request.FrappeCompanyId;

			if (!string.IsNullOrEmpty(request.FrappeSiteUrl))
				tenant.FrappeSiteUrl = request.FrappeSiteUrl;

			var updated = await repository.UpdateAsync(tenant, cancellationToken);
			return Results.Ok(MapToResponse(updated));
		}
		catch (KeyNotFoundException ex)
		{
			logger.LogWarning("Tenant not found during update: {Error}", ex.Message);
			return Results.NotFound();
		}
	}

	private static async Task<IResult> DeleteTenant(
		Guid tenantId,
		ITenantRepository repository,
		ILoggerFactory loggerFactory,
		CancellationToken cancellationToken)
	{
		var logger = loggerFactory.CreateLogger("TenantEndpoints");
<<<<<<< HEAD
=======
		logger.LogInformation("Deleting tenant: {TenantId}", tenantId);
>>>>>>> origin/develop

		try
		{
			await repository.DeleteAsync(tenantId, cancellationToken);
			return Results.NoContent();
		}
		catch (KeyNotFoundException ex)
		{
			logger.LogWarning("Tenant not found during deletion: {Error}", ex.Message);
			return Results.NotFound();
		}
	}

	private static TenantResponse MapToResponse(Tenant tenant) =>
		new(
			Id: tenant.Id,
			Slug: tenant.Slug,
			Name: tenant.Name,
			Status: tenant.Status,
			FrappeCompanyId: tenant.FrappeCompanyId,
			FrappeSiteUrl: tenant.FrappeSiteUrl,
			CreatedAt: tenant.CreatedAt,
			UpdatedAt: tenant.UpdatedAt,
			DeletedAt: tenant.DeletedAt,
			Metadata: tenant.Metadata
		);
}

public record ListTenantsResponse(
	List<TenantResponse> Items,
	int Total,
	int Page,
	int PageSize,
	int TotalPages
);
