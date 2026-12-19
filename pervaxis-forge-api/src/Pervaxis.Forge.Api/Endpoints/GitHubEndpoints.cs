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
using Microsoft.Extensions.Options;
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Services;

namespace Pervaxis.Forge.Api.Endpoints;

/// <summary>The Forge GitHub organization and repository name checks (docs/FORGE_GITHUB_STUDIO_SPEC.md).</summary>
internal static class GitHubEndpoints
{
    internal sealed record GitHubSettingsResponse(string Organization, string MainBranch, string DefaultBranch, string Visibility);

    internal static IEndpointRouteBuilder MapGitHubEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/github")
            .WithTags("GitHub")
            .RequireAuthorization();

        group.MapGet("/", (IOptions<ForgeGitHubOptions> options) =>
            {
                var o = options.Value;
                return Results.Ok(new GitHubSettingsResponse(o.Organization, o.MainBranch, o.DefaultBranch, "private"));
            })
            .WithName("GetGitHubSettings")
            .WithSummary("The organization, branches and visibility every print repository uses")
            .Produces<GitHubSettingsResponse>()
            .RequireAuthorization("forge.read");

        group.MapGet("/repositories/{name}/availability", CheckAvailability)
            .WithName("CheckRepositoryAvailability")
            .WithSummary("Whether a repository name is valid and free in the Forge GitHub organization")
            .Produces<RepositoryAvailability>()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireAuthorization("forge.read");

        return app;
    }

    private static async Task<IResult> CheckAvailability(string name, IPrintRepositoryService service, CancellationToken ct)
    {
        try
        {
            return Results.Ok(await service.CheckAvailabilityAsync(name, ct));
        }
        catch (PrintRepositoryException ex)
        {
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "GitHub unavailable", detail: ex.Message);
        }
    }
}
