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
internal static class AwsAccountEndpoints
{
    internal static IEndpointRouteBuilder MapAwsAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/aws-accounts")
            .WithTags("AWS accounts")
            .RequireAuthorization();
        group.MapPost("/", CreateAccount)
            .WithName("CreateAwsAccount")
            .WithSummary("Create a vertical's AWS account in the Organization from its account name")
            .Produces<AwsAccountRequestResponse>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireAuthorization("forge.admin");
        group.MapGet("/requests/{requestId}", GetRequest)
            .WithName("GetAwsAccountRequest")
            .WithSummary("Read an AWS account creation request: its state and, once it succeeds, the account ID")
            .Produces<AwsAccountRequestResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireAuthorization("forge.read");
        group.MapPost("/{accountId}/bootstrap", StartBootstrap)
            .WithName("StartAwsAccountBootstrap")
            .WithSummary("Move a Forge-created account into the forge-verticals OU and start its one-time Press Infra setup")
            .Produces<PressInfraRunStartedResponse>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireAuthorization("forge.admin");
        group.MapGet("/bootstrap-runs/{runId:long}", GetBootstrapRun)
            .WithName("GetAwsAccountBootstrapRun")
            .WithSummary("Read an account bootstrap run: its state and, once finished, GitHub's conclusion")
            .Produces<PressInfraRunResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireAuthorization("forge.read");
        return app;
    }

    private static async Task<IResult> StartBootstrap(
        string accountId,
        StartAccountBootstrapRequest request,
        IAwsAccountService accounts,
        IPressInfraRunService runs,
        IHumanApprovalService approvalService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        // The bootstrap gets admin in the account, so it is gated like creating the account.
        if (!httpContext.User.IsInRole("forge-admin"))
        {
            var agentId = httpContext.User.Identity?.Name ?? string.Empty;
            var slug = request.VerticalSlug?.Trim() ?? string.Empty;
            if (!await approvalService.HasActiveApprovalAsync(agentId, ForgeGatedActions.CreateAccount, slug, ct))
                return Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Approval required",
                    detail: $"A recorded human approval for action '{ForgeGatedActions.CreateAccount}' on vertical '{slug}' is required before setting up an AWS account.");
        }
        try
        {
            await accounts.PrepareForBootstrapAsync(accountId, request.VerticalSlug ?? string.Empty, ct);
            var started = await runs.StartBootstrapAsync(request, accountId, GenerationEndpoints.ResolveGeneratedBy(httpContext), ct);
            return Results.Accepted($"/api/v1/aws-accounts/bootstrap-runs/{started.RunId}", started);
        }
        catch (ValidationException ex)
        {
            return ValidationProblem(ex);
        }
        catch (PressInfraRunValidationException ex)
        {
            return Results.ValidationProblem(ex.Errors.ToDictionary(e => e.Key, e => e.Value));
        }
        catch (AwsAccountUnavailableException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Account setup unavailable", detail: ex.Message);
        }
        catch (PressInfraRunUnavailableException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Account setup unavailable", detail: ex.Message);
        }
    }

    private static async Task<IResult> GetBootstrapRun(long runId, IPressInfraRunService runs, CancellationToken ct)
    {
        try
        {
            var run = await runs.GetBootstrapAsync(runId, ct);
            return run is null
                ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Run not found", detail: "No account bootstrap run with that ID.")
                : Results.Ok(run);
        }
        catch (PressInfraRunUnavailableException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Account setup unavailable", detail: ex.Message);
        }
    }

    private static async Task<IResult> CreateAccount(
        CreateAwsAccountRequest request,
        IAwsAccountService service,
        IHumanApprovalService approvalService,
        HttpContext httpContext,
        CancellationToken ct)
    {
        // A new account cannot be removed for 7 days and costs money, so agents need a recorded human approval.
        if (!httpContext.User.IsInRole("forge-admin"))
        {
            var agentId = httpContext.User.Identity?.Name ?? string.Empty;
            var slug = request.VerticalSlug?.Trim() ?? string.Empty;
            if (!await approvalService.HasActiveApprovalAsync(agentId, ForgeGatedActions.CreateAccount, slug, ct))
                return Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Approval required",
                    detail: $"A recorded human approval for action '{ForgeGatedActions.CreateAccount}' on vertical '{slug}' is required before creating an AWS account.");
        }
        try
        {
            var created = await service.CreateAsync(request, ct);
            return Results.Accepted($"/api/v1/aws-accounts/requests/{created.RequestId}", created);
        }
        catch (ValidationException ex)
        {
            return ValidationProblem(ex);
        }
        catch (AwsAccountConflictException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Account name in use", detail: ex.Message);
        }
        catch (AwsAccountUnavailableException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Account creation unavailable", detail: ex.Message);
        }
    }

    private static async Task<IResult> GetRequest(string requestId, IAwsAccountService service, CancellationToken ct)
    {
        try
        {
            var status = await service.GetRequestAsync(requestId, ct);
            return status is null
                ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Request not found", detail: "AWS has no account creation request with that ID.")
                : Results.Ok(status);
        }
        catch (ValidationException ex)
        {
            return ValidationProblem(ex);
        }
        catch (AwsAccountUnavailableException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "Account creation unavailable", detail: ex.Message);
        }
    }

    private static IResult ValidationProblem(ValidationException ex) =>
        Results.ValidationProblem(ex.Failures
            .GroupBy(f => f.Field)
            .ToDictionary(g => g.Key, g => g.Select(f => f.Message).ToArray()));
}
