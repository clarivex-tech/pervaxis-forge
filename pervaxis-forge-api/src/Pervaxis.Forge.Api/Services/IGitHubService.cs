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
namespace Pervaxis.Forge.Api.Services;

/// <summary>Result of trying to protect a branch.</summary>
public enum BranchProtectionOutcome
{
    Applied,
    /// <summary>The organization's plan does not allow protecting branches of private repositories (GitHub Free).</summary>
    NotAvailable,
    Failed,
}

/// <summary>Low-level GitHub calls. <see cref="PrintRepositoryService"/> decides the order and handles failures.</summary>
public interface IGitHubService
{
    Task<bool> RepositoryExistsAsync(string accessToken, string orgName, string repoName, CancellationToken ct = default);

    /// <returns>The repository's web address.</returns>
    Task<string> CreateRepositoryAsync(string accessToken, string orgName, string repoName, string description, bool isPrivate, CancellationToken ct = default);

    /// <summary>Commits the print once and pushes that commit to every branch in <paramref name="branches"/>.</summary>
    Task PushInitialCommitAsync(string cloneUrl, string accessToken, byte[] scaffoldZip, string authorName, string authorEmail, IReadOnlyList<string> branches, CancellationToken ct = default);

    Task SetDefaultBranchAsync(string accessToken, string orgName, string repoName, string branch, CancellationToken ct = default);

    Task<BranchProtectionOutcome> ConfigureBranchProtectionAsync(string accessToken, string orgName, string repoName, string branch, CancellationToken ct = default);

    Task DeleteRepositoryAsync(string accessToken, string orgName, string repoName, CancellationToken ct = default);
    /// <summary>
    /// The latest run of <paramref name="workflowFile"/> on <paramref name="branch"/>, with whether a job was skipped,
    /// or null when there is none, or no such repository or workflow.
    /// </summary>
    Task<WorkflowRunSummary?> GetLatestWorkflowRunAsync(string accessToken, string orgName, string repoName, string workflowFile, string branch, CancellationToken ct = default);
    /// <summary>Starts <paramref name="workflowFile"/> on <paramref name="branch"/> (its <c>workflow_dispatch</c> trigger).</summary>
    Task DispatchWorkflowAsync(string accessToken, string orgName, string repoName, string workflowFile, string branch, CancellationToken ct = default);
}
