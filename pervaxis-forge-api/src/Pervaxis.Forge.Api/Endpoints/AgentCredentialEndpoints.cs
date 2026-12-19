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

internal static class AgentCredentialEndpoints
{
    internal static IEndpointRouteBuilder MapAgentCredentialEndpoints(this IEndpointRouteBuilder app)
    {
        // ForgeAdmin policy: only the shared admin key may manage credentials; per-agent keys are explicitly excluded.
        var group = app.MapGroup("/api/v1/agent-credentials")
            .WithTags("AgentCredentials")
            .RequireAuthorization("ForgeAdmin");

        group.MapPost("/", CreateCredential)
            .WithName("CreateAgentCredential")
            .WithSummary("Issue a new per-agent API key (returned once)")
            .Produces<AgentCredentialCreatedResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete("/{id:guid}", RevokeCredential)
            .WithName("RevokeAgentCredential")
            .WithSummary("Soft-revoke a per-agent credential")
            .Produces<AgentCredentialRevokedResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return app;
    }

    private static async Task<IResult> CreateCredential(
        CreateAgentCredentialRequest request,
        IAgentCredentialService service,
        CancellationToken cancellationToken)
    {
        var unknownScopes = request.Scopes.Where(s => !ForgeScopes.All.Contains(s)).ToArray();
        if (unknownScopes.Length > 0)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(CreateAgentCredentialRequest.Scopes)] =
                [
                    $"Unknown scopes: {string.Join(", ", unknownScopes)}. " +
                    $"Allowed values: {string.Join(", ", ForgeScopes.All)}."
                ]
            });

        var (credential, plaintextKey) = await service.CreateAsync(
            request.AgentId, request.Scopes, cancellationToken);

        // plaintextKey must not be logged — return it once in the response body only.
        var response = new AgentCredentialCreatedResponse
        {
            Id = credential.Id,
            AgentId = credential.AgentId,
            Scopes = credential.Scopes,
            CreatedAt = credential.CreatedAt,
            Key = plaintextKey,
        };

        return Results.Created($"/api/v1/agent-credentials/{credential.Id}", response);
    }

    private static async Task<IResult> RevokeCredential(
        Guid id,
        IAgentCredentialService service,
        CancellationToken cancellationToken)
    {
        var revoked = await service.RevokeAsync(id, cancellationToken);

        if (!revoked)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound,
                detail: $"Agent credential '{id}' not found.");

        return Results.Ok(new AgentCredentialRevokedResponse
        {
            Id = id,
            RevokedAt = DateTime.UtcNow,
        });
    }
}
