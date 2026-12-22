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
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Pervaxis.Forge.Api.Models.Configuration;

namespace Pervaxis.Forge.Api.Services;

/// <summary>A print repository could not be checked or created. The message is safe to show to the user.</summary>
public sealed class PrintRepositoryException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Whether a repository name can be used.</summary>
public sealed record RepositoryAvailability(string Name, bool Valid, bool Available, string? Reason, string Url);

/// <summary>Where a print was pushed.</summary>
public sealed record PrintRepository(
    string Name,
    string Url,
    string DefaultBranch,
    IReadOnlyList<string> Branches,
    string BranchProtection,
    IReadOnlyList<string> Warnings);

public interface IPrintRepositoryService
{
    string Organization { get; }

    Task<RepositoryAvailability> CheckAvailabilityAsync(string name, CancellationToken ct = default);

    /// <summary>
    /// Creates a private repository, pushes the print to <c>main</c> and <c>develop</c>, makes <c>develop</c> the
    /// default branch and tries to protect both. Deletes the repository again if the push or branch setup fails.
    /// </summary>
    /// <exception cref="PrintRepositoryException">The name is invalid or taken, or GitHub failed.</exception>
    Task<PrintRepository> PublishAsync(string name, string description, byte[] printZip, CancellationToken ct = default);

    /// <summary>
    /// The latest run of the print's deploy workflow (<see cref="PrintRepositoryService.DeployWorkflowFile"/> on main),
    /// or null when there is none. <see cref="WorkflowRunSummary.SkippedJobs"/> tells whether it really deployed.
    /// </summary>
    /// <exception cref="PrintRepositoryException">GitHub failed.</exception>
    Task<WorkflowRunSummary?> GetLatestDeploymentAsync(string name, CancellationToken ct = default);

    /// <summary>Starts the print's deploy workflow on main. Only for repositories Forge created.</summary>
    /// <exception cref="PrintRepositoryException">The name is invalid, or GitHub refused.</exception>
    Task StartDeploymentAsync(string name, CancellationToken ct = default);
}

public sealed partial class PrintRepositoryService(
    IGitHubService gitHub,
    IGitHubStudioTokenProvider tokenProvider,
    IOptions<ForgeGitHubOptions> options,
    ILogger<PrintRepositoryService> logger) : IPrintRepositoryService
{
    public const string ProtectionApplied = "applied";
    public const string ProtectionNotAvailable = "not-available";
    public const string ProtectionFailed = "failed";

    /// <summary>The workflow every print uses to deploy (pushes and merges to main, and manual starts).</summary>
    public const string DeployWorkflowFile = "deploy.yml";

    private readonly ForgeGitHubOptions _options = options.Value;

    public string Organization => _options.Organization;

    /// <summary>The suggested name for a print: <c>&lt;vertical&gt;-bff</c>, <c>-ui</c> or <c>-token-enrichment</c> (spec G6).</summary>
    public static string DefaultName(string verticalSlug, string serviceType) => $"{verticalSlug}-{PartFor(serviceType)}";

    public static string PartFor(string serviceType) => serviceType switch
    {
        "AngularShell" or "AngularMfe" or "AngularMfeRemote" or "Monolithic" or "Ionic" => "ui",
        "IdentityTokenEnrichment" => "token-enrichment",
        _ => "bff",
    };

    /// <summary>GitHub's repository name rules. Returns null when the name is valid.</summary>
    public static string? NameProblem(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Enter a repository name.";
        if (name.Length > 100)
            return "Use at most 100 characters.";
        if (!NamePattern().IsMatch(name))
            return "Use only letters, digits, hyphens (-), underscores (_) and dots (.).";
        if (name is "." or ".." || name.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            return "This name is reserved by GitHub.";
        return null;
    }

    public async Task<RepositoryAvailability> CheckAvailabilityAsync(string name, CancellationToken ct = default)
    {
        name = (name ?? string.Empty).Trim();
        var url = UrlFor(name);
        var problem = NameProblem(name);
        if (problem is not null)
            return new RepositoryAvailability(name, false, false, problem, url);

        var token = await tokenProvider.GetTokenAsync(ct);
        var exists = await CallGitHubAsync(() => gitHub.RepositoryExistsAsync(token, _options.Organization, name, ct), "check the repository name");
        return exists
            ? new RepositoryAvailability(name, true, false, $"{_options.Organization}/{name} already exists.", url)
            : new RepositoryAvailability(name, true, true, null, url);
    }

    public async Task<PrintRepository> PublishAsync(string name, string description, byte[] printZip, CancellationToken ct = default)
    {
        name = (name ?? string.Empty).Trim();
        var problem = NameProblem(name);
        if (problem is not null)
            throw new PrintRepositoryException($"Repository name '{name}': {problem}");

        var org = _options.Organization;
        var token = await tokenProvider.GetTokenAsync(ct);

        // 1. Fail early and clearly when the name is taken (spec G7: no pushing into existing repositories).
        if (await CallGitHubAsync(() => gitHub.RepositoryExistsAsync(token, org, name, ct), "check the repository name"))
            throw new PrintRepositoryException($"Repository {org}/{name} already exists. Choose another name, or download the ZIP instead.");

        // 2. Private repository, no auto-init (G3).
        var url = await CallGitHubAsync(
            () => gitHub.CreateRepositoryAsync(token, org, name, description ?? string.Empty, isPrivate: true, ct),
            "create the repository");

        var branches = new[] { _options.MainBranch, _options.DefaultBranch }.Distinct(StringComparer.Ordinal).ToArray();
        try
        {
            // 3–4. One commit on main and develop; develop becomes the default branch (G4).
            await gitHub.PushInitialCommitAsync(url, token, printZip, _options.CommitAuthorName, _options.CommitAuthorEmail, branches, ct);
            await gitHub.SetDefaultBranchAsync(token, org, name, _options.DefaultBranch, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Pushing the print to {Org}/{Repository} failed; deleting the new repository", org, name);
            await TryDeleteAsync(token, org, name);
            throw new PrintRepositoryException($"Could not push the print to {org}/{name}, so the new repository was removed. Try again, or download the ZIP.", ex);
        }

        // 5. Branch protection when the plan allows it (G5). Never fails the generation.
        var outcomes = new List<BranchProtectionOutcome>();
        foreach (var branch in branches)
            outcomes.Add(await gitHub.ConfigureBranchProtectionAsync(token, org, name, branch, ct));

        var warnings = new List<string>();
        string protection;
        if (outcomes.All(o => o == BranchProtectionOutcome.Applied))
        {
            protection = ProtectionApplied;
        }
        else if (outcomes.Any(o => o == BranchProtectionOutcome.NotAvailable))
        {
            protection = ProtectionNotAvailable;
            warnings.Add($"Branch protection is not available for private repositories on {org}'s current GitHub plan. It is applied automatically after upgrading.");
        }
        else
        {
            protection = ProtectionFailed;
            warnings.Add($"The repository was created, but branch protection could not be set. Protect {string.Join(" and ", branches)} in the repository settings.");
        }

        logger.LogInformation("Print pushed to {Org}/{Repository} (default branch {Branch}, protection {Protection})", org, name, _options.DefaultBranch, protection);
        return new PrintRepository(name, url, _options.DefaultBranch, branches, protection, warnings);
    }

    public async Task<WorkflowRunSummary?> GetLatestDeploymentAsync(string name, CancellationToken ct = default)
    {
        name = (name ?? string.Empty).Trim();
        if (NameProblem(name) is not null)
            return null;
        var token = await tokenProvider.GetTokenAsync(ct);
        return await CallGitHubAsync(
            () => gitHub.GetLatestWorkflowRunAsync(token, _options.Organization, name, DeployWorkflowFile, _options.MainBranch, ct),
            "read the deployment runs");
    }

    public async Task StartDeploymentAsync(string name, CancellationToken ct = default)
    {
        name = (name ?? string.Empty).Trim();
        var problem = NameProblem(name);
        if (problem is not null)
            throw new PrintRepositoryException($"Repository name '{name}': {problem}");
        var token = await tokenProvider.GetTokenAsync(ct);
        await CallGitHubAsync(async () =>
        {
            await gitHub.DispatchWorkflowAsync(token, _options.Organization, name, DeployWorkflowFile, _options.MainBranch, ct);
            return true;
        }, "start the deployment");
        logger.LogInformation("Deployment of {Org}/{Repository} started from {Branch}", _options.Organization, name, _options.MainBranch);
    }

    private string UrlFor(string name) => $"https://github.com/{_options.Organization}/{name}";

    private async Task TryDeleteAsync(string token, string org, string name)
    {
        try
        {
            await gitHub.DeleteRepositoryAsync(token, org, name);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not delete the half-created repository {Org}/{Repository}; remove it by hand", org, name);
        }
    }

    private static async Task<T> CallGitHubAsync<T>(Func<Task<T>> call, string action)
    {
        try
        {
            return await call();
        }
        catch (Octokit.ApiException ex)
        {
            throw new PrintRepositoryException($"GitHub refused to {action} ({(int)ex.StatusCode}): {ex.Message}", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new PrintRepositoryException($"Could not reach GitHub to {action}.", ex);
        }
    }

    [GeneratedRegex(@"^[A-Za-z0-9._-]+$")]
    private static partial Regex NamePattern();
}
