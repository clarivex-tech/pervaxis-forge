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
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
namespace Pervaxis.Forge.Api.Services;
/// <inheritdoc />
/// <remarks>
/// Reuses the existing workflows: Press Infra runs through <see cref="IPressInfraRunService"/> and prints through
/// <see cref="IGenerationService.GenerateAsync"/>, the same path and Press Infra settings as the Generate Services
/// wizard. What is done is always read again from <see cref="IStarterAppsService"/>, never remembered.
/// </remarks>
public sealed class StarterAppsLauncher(
    ForgeDbContext db,
    StarterCatalog catalog,
    IStarterAppsService statusService,
    IPressInfraRunService pressInfraRuns,
    IGenerationService generation,
    IPrintRepositoryService repositories,
    IGitHubDeploymentSettingsService deploymentSettings,
    ILogger<StarterAppsLauncher> logger) : IStarterAppsLauncher
{
    /// <summary>The Launchpad screen with Press Infra preview and deploy, for steps that need a person.</summary>
    public static string PressInfraScreen(string slug) => $"/verticals/{slug}/generate";

    public async Task<StarterAppsNextResponse?> RunNextAsync(string verticalSlug, string startedBy, CancellationToken ct = default)
    {
        var status = await statusService.GetStatusAsync(verticalSlug, ct);
        if (status is null)
            return null;
        var vertical = await db.Verticals.AsNoTracking().FirstAsync(v => v.Slug == status.VerticalSlug && v.IsActive, ct);

        // 1. Infrastructure first: the prints read their identity and URLs from it.
        var infrastructure = Step(status, StarterAppsService.InfrastructureKey);
        switch (infrastructure.State)
        {
            case StarterAppsState.InProgress:
                return Respond(StarterAppsAction.Waiting, infrastructure, status, infrastructure.Message, FirstLink(infrastructure));
            case StarterAppsState.Blocked:
                return Respond(StarterAppsAction.Blocked, infrastructure, status, infrastructure.Message, PressInfraScreen(vertical.Slug));
            case StarterAppsState.NotStarted or StarterAppsState.Failed:
                return await StartInfrastructureAsync(vertical, status, startedBy, ct);
        }

        // 2. Each starter print, in catalog order.
        foreach (var print in catalog.Prints)
        {
            var step = Step(status, $"print:{print.Key}");
            if (step.State == StarterAppsState.Done)
                continue;
            if (step.State == StarterAppsState.Blocked)
                return Respond(StarterAppsAction.Blocked, step, status, step.Message, FirstLink(step));
            return await GenerateAsync(vertical, print, status, startedBy, ct);
        }

        // 3. Deployments: CI usually deploys on push; start the deploy workflow when it has not deployed.
        foreach (var print in catalog.Prints)
        {
            var step = Step(status, $"deployment:{print.Key}");
            switch (step.State)
            {
                case StarterAppsState.Done:
                    continue;
                case StarterAppsState.NotStarted:
                    return await StartDeploymentAsync(vertical, print, step, status, ct);
                case StarterAppsState.Failed:
                    return Respond(StarterAppsAction.Failed, step, status, step.Message, FirstLink(step));
                default:
                    return Respond(StarterAppsAction.Waiting, step, status, step.Message ?? "Waiting for the deployment.", FirstLink(step));
            }
        }
        return Respond(StarterAppsAction.Complete, null, status, "The starter apps are deployed.", status.UiUrl);
    }

    private async Task<StarterAppsNextResponse> StartDeploymentAsync(
        Vertical vertical, StarterPrintDefinition print, StarterAppsStep step, StarterAppsStatusResponse status, CancellationToken ct)
    {
        // Only reached once Forge's own record says it pushed this repository, so it is Forge's to deploy.
        var repository = print.RepositoryName(vertical.Slug);
        try
        {
            if (print.BuildRequest(vertical).DeployFromMain)
                await deploymentSettings.EnableDeployFromMainAsync(repository, ct);
            await repositories.StartDeploymentAsync(repository, ct);
        }
        catch (PrintRepositoryException ex)
        {
            return Respond(StarterAppsAction.Failed, step, status, ex.Message, FirstLink(step));
        }

        logger.LogInformation("Launch Starter Apps for {Slug}: deployment of {Repository} started", vertical.Slug, repository);
        var running = step with { State = StarterAppsState.InProgress, Message = "The deployment is starting." };
        return Respond(StarterAppsAction.StartedDeployment, running, Replace(status, running), running.Message, FirstLink(step));
    }

    private async Task<StarterAppsNextResponse> StartInfrastructureAsync(
        Vertical vertical, StarterAppsStatusResponse status, string startedBy, CancellationToken ct)
    {
        var environment = StarterCatalog.Environment;
        var infrastructure = Step(status, StarterAppsService.InfrastructureKey);
        try
        {
            // Deploy only straight after a successful preview without data at risk; otherwise preview first.
            // The deploy run checks the plan again and refuses data at risk on its own as well.
            var latest = await pressInfraRuns.FindLatestAsync(vertical.Slug, environment, ct);
            var deploy = latest is { State: PressInfraRunState.Completed, Mode: PressInfraRunService.ModePlan, Conclusion: "success" }
                && latest.Result is { Status: "planned", Plan.DataRisk: false };
            var request = new StartPressInfraRunRequest
            {
                Mode = deploy ? PressInfraRunService.ModeDeploy : PressInfraRunService.ModePlan,
                Environment = environment,
                CostCenter = CostCenterFor(vertical.ComponentPrefix),
                Confirmation = deploy ? PressInfraRunService.DeployConfirmation : null,
                IncludeDatabase = true,
            };
            var started = await pressInfraRuns.StartAsync(vertical.Slug, request, startedBy, ct);
            if (started is null)
                return Respond(StarterAppsAction.Failed, infrastructure, status, "The vertical was not found.", null);

            logger.LogInformation("Launch Starter Apps for {Slug}: Press Infra {Mode} run {RunId} started by {StartedBy}",
                vertical.Slug, request.Mode, started.RunId, startedBy);
            var running = infrastructure with
            {
                State = StarterAppsState.InProgress,
                Message = $"Press Infra {request.Mode} is running.",
                Links = [new StarterAppsLink($"Press Infra {request.Mode} run", started.RunUrl)],
            };
            return Respond(deploy ? StarterAppsAction.StartedDeploy : StarterAppsAction.StartedPlan, running,
                Replace(status, running), running.Message, started.RunUrl);
        }
        catch (PressInfraRunValidationException ex)
        {
            return Respond(StarterAppsAction.Failed, infrastructure, status,
                string.Join(" ", ex.Errors.SelectMany(e => e.Value)), PressInfraScreen(vertical.Slug));
        }
        catch (PressInfraRunUnavailableException ex)
        {
            return Respond(StarterAppsAction.Failed, infrastructure, status, ex.Message, null);
        }
    }

    private async Task<StarterAppsNextResponse> GenerateAsync(
        Vertical vertical, StarterPrintDefinition print, StarterAppsStatusResponse status, string startedBy, CancellationToken ct)
    {
        var key = $"print:{print.Key}";
        string? problem;
        try
        {
            var result = await generation.GenerateAsync(print.BuildRequest(vertical), startedBy, ct);
            logger.LogInformation("Launch Starter Apps for {Slug}: {Print} pushed to {Repository}", vertical.Slug, print.Key, result.GitHubRepoUrl);
            var after = await statusService.GetStatusAsync(vertical.Slug, ct) ?? status;
            return Respond(StarterAppsAction.Generated, Step(after, key), after, $"{print.Title} was pushed to a new repository.", result.GitHubRepoUrl);
        }
        catch (PrintRepositoryException ex)
        {
            problem = ex.Message;
        }
        catch (InvalidOperationException ex)
        {
            problem = ex.Message;
        }
        catch (KeyNotFoundException ex)
        {
            problem = ex.Message;
        }

        // Read again: a parallel call may have pushed it meanwhile, and Forge never pushes into that repository.
        logger.LogWarning("Launch Starter Apps for {Slug}: {Print} was not generated: {Problem}", vertical.Slug, print.Key, problem);
        var current = await statusService.GetStatusAsync(vertical.Slug, ct) ?? status;
        var step = Step(current, key);
        return step.State switch
        {
            StarterAppsState.Done => Respond(StarterAppsAction.Generated, step, current, step.Message, FirstLink(step)),
            StarterAppsState.Blocked => Respond(StarterAppsAction.Blocked, step, current, step.Message, FirstLink(step)),
            _ => Respond(StarterAppsAction.Failed, step, current, problem, null),
        };
    }

    /// <summary>The cost center tag, from the vertical's component prefix (as the account setup does).</summary>
    public static string CostCenterFor(string? componentPrefix)
    {
        var prefix = new string((componentPrefix ?? string.Empty).ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());
        return $"CLV-{(prefix.Length > 0 ? prefix : "FORGE")}";
    }

    private static StarterAppsStep Step(StarterAppsStatusResponse status, string key) => status.Steps.Single(s => s.Key == key);

    private static string? FirstLink(StarterAppsStep step) => step.Links.FirstOrDefault()?.Url;

    private static StarterAppsStatusResponse Replace(StarterAppsStatusResponse status, StarterAppsStep step) => status with
    {
        State = status.State == StarterAppsState.NotStarted || status.State == StarterAppsState.Failed ? StarterAppsState.InProgress : status.State,
        Steps = status.Steps.Select(s => s.Key == step.Key ? step : s).ToList(),
    };

    private static StarterAppsNextResponse Respond(
        string action, StarterAppsStep? step, StarterAppsStatusResponse status, string? message, string? url) => new()
        {
            Action = action,
            StepKey = step?.Key,
            Message = message,
            Url = url,
            Status = status,
        };
}
