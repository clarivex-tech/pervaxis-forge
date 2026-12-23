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

using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;

namespace Pervaxis.Forge.Api.Endpoints;

internal static class FrappeEndpoints
{
	internal static IEndpointRouteBuilder MapFrappeEndpoints(this IEndpointRouteBuilder app)
	{
		var group = app.MapGroup("/api/v1/verticals/{verticalId}/frappe-site")
			.WithTags("Frappe")
			.RequireAuthorization();

		group.MapPost("/", CreateFrappeSite)
			.WithName("CreateFrappeSite")
			.WithSummary("Create and register a new Frappe site for a vertical")
			.Produces<FrappeSiteResponse>(StatusCodes.Status201Created)
			.ProducesValidationProblem()
			.ProducesProblem(StatusCodes.Status401Unauthorized)
			.ProducesProblem(StatusCodes.Status404NotFound)
			.ProducesProblem(StatusCodes.Status500InternalServerError)
			.RequireAuthorization("forge.admin");

		return app;
	}

	private static async Task<IResult> CreateFrappeSite(
		string verticalId,
		CreateFrappeSiteRequest request,
		IVerticalService verticalService,
		IFrappeCloudClient frappeCloudClient,
		IFrappeSecretService frappeSecretService,
		CancellationToken ct)
	{
		try
		{
			// Verify vertical exists
			var vertical = await verticalService.GetAsync(verticalId, ct);
			if (vertical is null)
			{
				return Results.Problem(
					statusCode: StatusCodes.Status404NotFound,
					title: "Vertical not found",
					detail: $"No vertical with slug '{verticalId}'.");
			}

			// Validate request
			if (string.IsNullOrWhiteSpace(request.SiteName))
			{
				return Results.ValidationProblem(
					new Dictionary<string, string[]>
					{
						{ "siteName", new[] { "Site name is required and cannot be empty." } }
					});
			}

			// Use provided plan or default to "Frappe Cloud"
			var plan = string.IsNullOrWhiteSpace(request.Plan) ? "Frappe Cloud" : request.Plan;

			// Create the Frappe site
			var site = await frappeCloudClient.CreateSiteAsync(request.SiteName, plan, cancellationToken: ct);

			// Create integration user for the site
			var siteUrl = site.Domain ?? $"https://{request.SiteName}.frappe.cloud";
			var integrationEmail = $"integration-{verticalId}@forge.local";

			var integrationUser = await frappeCloudClient.CreateIntegrationUserAsync(
				siteUrl,
				new FrappeIntegrationUserRequest(
					Email: integrationEmail,
					FirstName: "Integration",
					LastName: "User"),
				ct);

			// Store credentials securely in Secrets Manager
			var secretArn = await frappeSecretService.StoreAsync(
				verticalId,
				siteUrl,
				integrationUser.ApiKey,
				integrationUser.ApiSecret,
				ct);

			// Return success response
			var response = new FrappeSiteResponse
			{
				SiteUrl = siteUrl,
				Status = site.Status ?? "Active",
				IntegrationUserId = integrationUser.Email,
				CreatedAt = site.CreatedAt
			};

			return Results.Created($"/api/v1/verticals/{verticalId}/frappe-site", response);
		}
		catch (FrappeCloudException ex)
		{
			return Results.Problem(
				statusCode: StatusCodes.Status500InternalServerError,
				title: "Frappe Cloud API error",
				detail: ex.Message);
		}
		catch (Exception)
		{
			return Results.Problem(
				statusCode: StatusCodes.Status500InternalServerError,
				title: "Internal server error",
				detail: "An unexpected error occurred while creating the Frappe site.");
		}
	}
}
