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
using Pervaxis.Forge.Api.Infrastructure.Security;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;
namespace Pervaxis.Forge.Api.Endpoints;
internal static class StarterAppsEndpoints
{
    internal static IEndpointRouteBuilder MapStarterAppsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/verticals/{slug}/starter-apps")
            .WithTags("Starter apps")
            .RequireAuthorization();
        group.MapGet("/", GetStatus)
            .WithName("GetStarterAppsStatus")
            .WithSummary("Where Launch Starter Apps stands: infrastructure, each starter print, its deployment and the URLs")
            .Produces<StarterAppsStatusResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.read");
        // Provisions infrastructure and pushes prints, so it needs both scopes.
        group.MapPost("/next", RunNext)
            .WithName("RunNextStarterAppsStep")
            .WithSummary("Start the first Launch Starter Apps step that is not done (provision, generate and push); safe to repeat")
            .Produces<StarterAppsNextResponse>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.deploy", "forge.push");
        return app;
    }

    private static async Task<IResult> RunNext(
        string slug,
        IStarterAppsLauncher launcher,
        IHumanApprovalService approvalService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        // It can start a live Press Infra deploy, so agents need the same approval as a deploy run.
        if (!httpContext.User.IsInRole("forge-admin"))
        {
            var agentId = httpContext.User.Identity?.Name ?? string.Empty;
            if (!await approvalService.HasActiveApprovalAsync(agentId, ForgeGatedActions.Deploy, slug, ct))
                return Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Approval required",
                    detail: $"A recorded human approval for action '{ForgeGatedActions.Deploy}' on vertical '{slug}' is required before launching the starter apps.");
        }
        var result = await launcher.RunNextAsync(slug, GenerationEndpoints.ResolveGeneratedBy(httpContext), ct);
        return result is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Vertical not found", detail: $"No vertical with slug '{slug}'.")
            : Results.Ok(result);
    }

    private static async Task<IResult> GetStatus(string slug, IStarterAppsService service, CancellationToken ct)
    {
        var status = await service.GetStatusAsync(slug, ct);
        return status is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Vertical not found", detail: $"No vertical with slug '{slug}'.")
            : Results.Ok(status);
    }
}
