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
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;

namespace Pervaxis.Forge.Api.Endpoints;

internal static class VerticalEndpoints
{
    internal static IEndpointRouteBuilder MapVerticalEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/verticals")
            .WithTags("Verticals")
            .RequireAuthorization();

        group.MapPost("/", EnrollVertical)
            .WithName("EnrollVertical")
            .WithSummary("Enroll a new vertical")
            .Produces<VerticalResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization("forge.admin");

        group.MapGet("/", ListVerticals)
            .WithName("ListVerticals")
            .WithSummary("List all enrolled verticals")
            .Produces<IEnumerable<VerticalSummaryResponse>>()
            .RequireAuthorization("forge.read");

        group.MapGet("/{slug}", GetVertical)
            .WithName("GetVertical")
            .WithSummary("Get vertical details by slug")
            .Produces<VerticalResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.read");

        group.MapPut("/{slug}", UpdateVertical)
            .WithName("UpdateVertical")
            .WithSummary("Update mutable vertical fields")
            .Produces<VerticalResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.admin");

        group.MapDelete("/{slug}", UnenrollVertical)
            .WithName("UnenrollVertical")
            .WithSummary("Unenroll (soft-delete) a vertical")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.admin");

        group.MapPost("/{slug}/validate", ValidateConnectivity)
            .WithName("ValidateVerticalConnectivity")
            .WithSummary("Validate cloud and source control connectivity without enrolling")
            .Produces<ConnectivityValidationResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.read");

        group.MapGet("/{slug}/press-infra", GetPressInfraStatus)
            .WithName("GetPressInfraStatus")
            .WithSummary("Read the Press Infra values published in the vertical's AWS account for an environment (read-only)")
            .Produces<PressInfraStatusResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("forge.read");

        group.MapPost("/{slug}/press-infra/runs", StartPressInfraRun)
            .WithName("StartPressInfraRun")
            .WithSummary("Start a Press Infra preview (plan) or deploy run in GitHub Actions for the vertical's AWS account")
            .Produces<PressInfraRunStartedResponse>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireAuthorization("forge.deploy");

        group.MapGet("/{slug}/press-infra/runs/{runId:long}", GetPressInfraRun)
            .WithName("GetPressInfraRun")
            .WithSummary("Read a Press Infra run: its state, GitHub link and, once finished, its result")
            .Produces<PressInfraRunResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireAuthorization("forge.read");

        group.MapPost("/{slug}/quick-start", QuickStart)
            .WithName("QuickStart")
            .WithSummary("Generate the default BFF and UI prints and push both to clarivex-studio (idempotent)")
            .Produces<QuickStartResult>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization("forge.push");

        return app;
    }

    private static async Task<IResult> StartPressInfraRun(
        string slug,
        StartPressInfraRunRequest request,
        IPressInfraRunService service,
        IHumanApprovalService approvalService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        // Live deploys are gated; plan runs (dry-run) are not.
        if (string.Equals(request.Mode, "deploy", StringComparison.OrdinalIgnoreCase) &&
            !httpContext.User.IsInRole("forge-admin"))
        {
            var agentId = httpContext.User.Identity?.Name ?? string.Empty;
            if (!await approvalService.HasActiveApprovalAsync(agentId, ForgeGatedActions.Deploy, slug, ct))
                return Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Approval required",
                    detail: $"A recorded human approval for action '{ForgeGatedActions.Deploy}' on vertical '{slug}' is required before triggering a live deploy.");
        }

        try
        {
            var started = await service.StartAsync(slug, request, GenerationEndpoints.ResolveGeneratedBy(httpContext), ct);
            return started is null
                ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Vertical not found", detail: $"No vertical with slug '{slug}'.")
                : Results.Accepted($"/api/v1/verticals/{slug}/press-infra/runs/{started.RunId}", started);
        }
        catch (PressInfraRunValidationException ex)
        {
            return Results.ValidationProblem(ex.Errors.ToDictionary(e => e.Key, e => e.Value));
        }
        catch (PressInfraRunUnavailableException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Press Infra runs unavailable", detail: ex.Message);
        }
    }

    private static async Task<IResult> GetPressInfraRun(
        string slug,
        long runId,
        IPressInfraRunService service,
        CancellationToken ct)
    {
        try
        {
            var run = await service.GetAsync(slug, runId, ct);
            return run is null
                ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Run not found", detail: $"No Press Infra run {runId} for vertical '{slug}'.")
                : Results.Ok(run);
        }
        catch (PressInfraRunUnavailableException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Press Infra runs unavailable", detail: ex.Message);
        }
    }

    private static async Task<IResult> GetPressInfraStatus(
        string slug,
        string? environment,
        IPressInfraStatusService service,
        CancellationToken ct)
    {
        try
        {
            var status = await service.GetStatusAsync(slug, environment ?? "dev", ct);
            return status is null
                ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Vertical not found", detail: $"No vertical with slug '{slug}'.")
                : Results.Ok(status);
        }
        catch (ArgumentException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid environment", detail: ex.Message);
        }
    }

    private static async Task<IResult> EnrollVertical(
        VerticalEnrollmentRequest request,
        IVerticalService service,
        CancellationToken ct)
    {
        try
        {
            var vertical = await service.EnrollAsync(request, ct);
            return Results.Created($"/api/v1/verticals/{vertical.Slug}", vertical);
        }
        catch (ValidationException ex)
        {
            var errors = ex.Failures
                .GroupBy(f => f.Field)
                .ToDictionary(g => g.Key, g => g.Select(f => f.Message).ToArray());

            return Results.ValidationProblem(errors);
        }
        catch (SlugConflictException ex)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Slug already exists",
                detail: ex.Message);
        }
    }

    private static async Task<IResult> ListVerticals(
        IVerticalService service,
        CancellationToken ct)
    {
        var verticals = await service.ListAsync(ct);
        return Results.Ok(verticals);
    }

    private static async Task<IResult> GetVertical(
        string slug,
        IVerticalService service,
        CancellationToken ct)
    {
        var vertical = await service.GetAsync(slug, ct);
        return vertical is null
            ? Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Vertical not found",
                detail: $"No vertical with slug '{slug}'.")
            : Results.Ok(vertical);
    }

    private static async Task<IResult> UpdateVertical(
        string slug,
        UpdateVerticalRequest request,
        IVerticalService service,
        CancellationToken ct)
    {
        var vertical = await service.UpdateAsync(slug, request, ct);
        return vertical is null
            ? Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Vertical not found",
                detail: $"No vertical with slug '{slug}'.")
            : Results.Ok(vertical);
    }

    private static async Task<IResult> UnenrollVertical(
        string slug,
        IVerticalService service,
        IHumanApprovalService approvalService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        if (!httpContext.User.IsInRole("forge-admin"))
        {
            var agentId = httpContext.User.Identity?.Name ?? string.Empty;
            if (!await approvalService.HasActiveApprovalAsync(agentId, ForgeGatedActions.Unenroll, slug, ct))
                return Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Approval required",
                    detail: $"A recorded human approval for action '{ForgeGatedActions.Unenroll}' on vertical '{slug}' is required before unenrolling.");
        }

        var unenrolled = await service.UnenrollAsync(slug, ct);
        return unenrolled
            ? Results.NoContent()
            : Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Vertical not found",
                detail: $"No vertical with slug '{slug}'.");
    }

    private static async Task<IResult> ValidateConnectivity(
        string slug,
        IVerticalConnectivityValidator validator,
        CancellationToken ct)
    {
        var result = await validator.ValidateAsync(slug, ct);
        return result is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Vertical not found.")
            : Results.Ok(result);
    }

    private static async Task<IResult> QuickStart(
        string slug,
        QuickStartRequest request,
        IGenerationService generationService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        try
        {
            var generatedBy = GenerationEndpoints.ResolveGeneratedBy(httpContext);
            var result = await generationService.QuickStartAsync(slug, request, generatedBy, ct);
            return Results.Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Vertical not found", detail: ex.Message);
        }
        catch (PrintRepositoryException ex)
        {
            return ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                ? Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Repository already exists", detail: ex.Message)
                : Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "Could not push to GitHub", detail: ex.Message);
        }
    }
}
