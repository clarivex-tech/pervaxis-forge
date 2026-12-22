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
using Microsoft.EntityFrameworkCore;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Models.Responses;
namespace Pervaxis.Forge.Api.Services;
/// <inheritdoc />
public sealed class StarterAppsService(
    ForgeDbContext db,
    StarterCatalog catalog,
    IPressInfraStatusService pressInfraStatus,
    IPressInfraRunService pressInfraRuns,
    IPrintRepositoryService repositories,
    TimeProvider? timeProvider = null) : IStarterAppsService
{
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;

    public const string InfrastructureKey = "infrastructure";

    /// <summary>The Press Infra values the starter prints need (Identity and Hosting stacks).</summary>
    public static readonly IReadOnlyList<string> RequiredParameters =
    [
        "cognito/user-pool-id", "cognito/ui-client-id", "cognito/domain", "cognito/admin-group",
        "tenancy/platform-tenant-id", "hosting/ui-url", "hosting/bff-url",
    ];

    /// <summary>How long after a push Forge waits for the repository's first CI run before calling it missing.</summary>
    private static readonly TimeSpan FirstRunGrace = TimeSpan.FromMinutes(15);

    public async Task<StarterAppsStatusResponse?> GetStatusAsync(string verticalSlug, CancellationToken ct = default)
    {
        var vertical = await db.Verticals.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Slug == verticalSlug && v.IsActive, ct);
        if (vertical is null)
            return null;

        var environment = StarterCatalog.Environment;
        var status = await pressInfraStatus.GetStatusAsync(vertical.Slug, environment, ct);
        var prefix = $"/pervaxis/{vertical.Slug}/{environment}/";
        var steps = new List<StarterAppsStep> { await InfrastructureStepAsync(vertical.Slug, environment, prefix, status, ct) };
        foreach (var print in catalog.Prints)
        {
            var (printStep, record) = await PrintStepAsync(vertical, print, ct);
            steps.Add(printStep);
            steps.Add(await DeploymentStepAsync(print, vertical.Slug, record, ct));
        }

        return new StarterAppsStatusResponse
        {
            VerticalSlug = vertical.Slug,
            Environment = environment,
            State = Overall(steps),
            Steps = steps,
            UiUrl = Value(status, prefix + "hosting/ui-url"),
            BffUrl = Value(status, prefix + "hosting/bff-url"),
        };
    }

    private async Task<StarterAppsStep> InfrastructureStepAsync(
        string slug, string environment, string prefix, PressInfraStatusResponse? status, CancellationToken ct)
    {
        var step = new StarterAppsStep
        {
            Key = InfrastructureKey,
            Kind = "infrastructure",
            Title = $"Infrastructure (Press Infra, {environment})",
            State = StarterAppsState.NotStarted,
        };
        if (status is null || status.Status is PressInfraStatus.NotConfigured or PressInfraStatus.Unreachable)
            return step with { State = StarterAppsState.Blocked, Message = status?.Message ?? "Press Infra status is not available." };

        PressInfraRunResponse? latest = null;
        string? runProblem = null;
        try
        {
            latest = await pressInfraRuns.FindLatestAsync(slug, environment, ct);
        }
        catch (PressInfraRunUnavailableException ex)
        {
            runProblem = ex.Message;
        }
        if (latest is not null)
            step = step with { Links = [new StarterAppsLink($"Press Infra {latest.Mode} run", latest.RunUrl)] };

        var missing = RequiredParameters.Where(p => Value(status, prefix + p) is null).ToList();
        if (latest is not null && latest.State != PressInfraRunState.Completed)
            return step with { State = StarterAppsState.InProgress, Message = $"Press Infra {latest.Mode} is running." };
        if (status.Status == PressInfraStatus.Onboarded && missing.Count == 0)
            return step with { State = StarterAppsState.Done, Message = "Press Infra is deployed." };
        if (latest is not null)
        {
            if (latest.Result?.Plan?.DataRisk == true)
            {
                return step with
                {
                    State = StarterAppsState.Blocked,
                    Message = "The preview reports data at risk. Review and confirm it on the Press Infra screen.",
                };
            }
            if (latest.Conclusion != "success")
                return step with { State = StarterAppsState.Failed, Message = $"The last Press Infra {latest.Mode} ended with \"{latest.Conclusion ?? "unknown"}\"." };
            if (latest.Mode == PressInfraRunService.ModePlan)
                return step with { Message = "The preview has no data at risk. The deploy is next." };
            return step with { State = StarterAppsState.Failed, Message = $"Press Infra was deployed, but these values are missing: {string.Join(", ", missing)}." };
        }
        return step with { Message = runProblem ?? "Press Infra is not deployed yet." };
    }

    private async Task<(StarterAppsStep Step, GeneratedService? Record)> PrintStepAsync(
        Vertical vertical, StarterPrintDefinition print, CancellationToken ct)
    {
        var repositoryName = print.RepositoryName(vertical.Slug);
        var step = new StarterAppsStep { Key = $"print:{print.Key}", Kind = "print", Title = print.Title, State = StarterAppsState.NotStarted };

        // Forge's own record: this print was generated and pushed for the vertical.
        var record = await db.GeneratedServices.AsNoTracking()
            .Where(s => s.VerticalId == vertical.Id && s.RepositoryName == repositoryName && s.RepositoryUrl != null)
            .OrderByDescending(s => s.PushedAt)
            .FirstOrDefaultAsync(ct);
        if (record is not null)
            return (step with { State = StarterAppsState.Done, Message = $"Pushed to {repositoryName}.", Links = [new("Repository", record.RepositoryUrl!)] }, record);

        try
        {
            var availability = await repositories.CheckAvailabilityAsync(repositoryName, ct);
            if (availability.Valid && !availability.Available)
            {
                return (step with
                {
                    State = StarterAppsState.Blocked,
                    Message = $"{repositories.Organization}/{repositoryName} already exists, but Forge did not create it for this vertical. Forge never pushes into an existing repository: rename or remove it, then try again.",
                    Links = [new("Repository", availability.Url)],
                }, null);
            }
            return (step with { Message = $"Will be pushed to a new repository, {repositoryName}." }, null);
        }
        catch (PrintRepositoryException ex)
        {
            return (step with { State = StarterAppsState.Failed, Message = ex.Message }, null);
        }
    }

    private async Task<StarterAppsStep> DeploymentStepAsync(
        StarterPrintDefinition print, string slug, GeneratedService? record, CancellationToken ct)
    {
        var step = new StarterAppsStep
        {
            Key = $"deployment:{print.Key}",
            Kind = "deployment",
            Title = $"Deploy {print.Title}",
            State = StarterAppsState.NotStarted,
        };
        if (record is null)
            return step with { Message = $"Starts when the {print.Title} print is pushed." };

        WorkflowRunSummary? run;
        try
        {
            run = await repositories.GetLatestDeploymentAsync(print.RepositoryName(slug), ct);
        }
        catch (PrintRepositoryException ex)
        {
            return step with { State = StarterAppsState.Failed, Message = ex.Message };
        }

        if (run is null)
        {
            var recent = record.PushedAt is { } pushed && clock.GetUtcNow() - pushed < FirstRunGrace;
            return recent
                ? step with { State = StarterAppsState.InProgress, Message = "Waiting for the deployment run to start." }
                : step with { Message = "Not deployed yet. Launch starts the deployment." };
        }

        step = step with { Links = [new StarterAppsLink("Deployment run", run.HtmlUrl)] };
        if (run.Status != "completed")
            return step with { State = StarterAppsState.InProgress, Message = $"{run.Name} is running." };
        if (run.Conclusion == "success" && run.SkippedJobs)
        {
            // A deploy run with its deploy job skipped still succeeds, but nothing reached AWS.
            return step with { State = StarterAppsState.NotStarted, Message = $"{run.Name} skipped the deploy. Launch starts the deployment." };
        }
        return run.Conclusion == "success"
            ? step with { State = StarterAppsState.Done, Message = $"{run.Name} succeeded." }
            : step with { State = StarterAppsState.Failed, Message = $"{run.Name} ended with \"{run.Conclusion ?? "unknown"}\". Fix it in the repository and push again." };
    }

    private static string Overall(IReadOnlyList<StarterAppsStep> steps)
    {
        if (steps.Any(s => s.State == StarterAppsState.Blocked)) return StarterAppsState.Blocked;
        if (steps.Any(s => s.State == StarterAppsState.Failed)) return StarterAppsState.Failed;
        if (steps.All(s => s.State == StarterAppsState.Done)) return StarterAppsState.Done;
        if (steps.Any(s => s.State is StarterAppsState.InProgress or StarterAppsState.Done)) return StarterAppsState.InProgress;
        return StarterAppsState.NotStarted;
    }

    private static string? Value(PressInfraStatusResponse? status, string name) =>
        status?.Parameters.FirstOrDefault(p => p.Name == name)?.Value is { Length: > 0 } value ? value : null;
}
