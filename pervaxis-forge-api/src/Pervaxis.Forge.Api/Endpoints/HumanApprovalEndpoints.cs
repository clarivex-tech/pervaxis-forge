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

internal static class HumanApprovalEndpoints
{
    internal static IEndpointRouteBuilder MapHumanApprovalEndpoints(this IEndpointRouteBuilder app)
    {
        // All approval management requires the shared admin key (ForgeAdmin policy).
        var group = app.MapGroup("/api/v1/approvals")
            .WithTags("Approvals")
            .RequireAuthorization("ForgeAdmin");

        group.MapPost("/", RecordApproval)
            .WithName("RecordHumanApproval")
            .WithSummary("Record a human approval for a gated action")
            .Produces<HumanApprovalResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", ListApprovals)
            .WithName("ListHumanApprovals")
            .WithSummary("List all recorded approvals, newest first")
            .Produces<IReadOnlyList<HumanApprovalResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete("/{id:guid}", RevokeApproval)
            .WithName("RevokeHumanApproval")
            .WithSummary("Revoke a recorded approval")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }

    private static async Task<IResult> RecordApproval(
        RecordApprovalRequest request,
        IHumanApprovalService service,
        CancellationToken cancellationToken)
    {
        if (!ForgeGatedActions.All.Contains(request.Action))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(RecordApprovalRequest.Action)] =
                [
                    $"Unknown action '{request.Action}'. " +
                    $"Allowed values: {string.Join(", ", ForgeGatedActions.All)}."
                ]
            });

        var approval = await service.RecordAsync(
            request.AgentId,
            request.Action,
            request.TargetSlug,
            request.ApprovedBy,
            request.ExpiresAt,
            cancellationToken);

        return Results.Created(
            $"/api/v1/approvals/{approval.Id}",
            ToResponse(approval));
    }

    private static async Task<IResult> ListApprovals(
        IHumanApprovalService service,
        CancellationToken cancellationToken)
    {
        var approvals = await service.ListAsync(cancellationToken);
        return Results.Ok(approvals.Select(ToResponse).ToList());
    }

    private static async Task<IResult> RevokeApproval(
        Guid id,
        IHumanApprovalService service,
        CancellationToken cancellationToken)
    {
        var revoked = await service.RevokeAsync(id, cancellationToken);
        return revoked
            ? Results.NoContent()
            : Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: $"Approval '{id}' not found.");
    }

    private static HumanApprovalResponse ToResponse(Data.Entities.HumanApproval a) =>
        new()
        {
            Id = a.Id,
            AgentId = a.AgentId,
            Action = a.Action,
            TargetSlug = a.TargetSlug,
            ApprovedBy = a.ApprovedBy,
            ApprovedAt = a.ApprovedAt,
            ExpiresAt = a.ExpiresAt,
            RevokedAt = a.RevokedAt,
        };
}
