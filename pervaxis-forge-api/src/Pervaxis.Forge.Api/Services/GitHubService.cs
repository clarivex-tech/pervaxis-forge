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

using System.IO.Compression;
using System.Net;
using LibGit2Sharp;
using Octokit;
using LibGit2SharpRepository = LibGit2Sharp.Repository;
using LibGit2SharpSignature = LibGit2Sharp.Signature;

namespace Pervaxis.Forge.Api.Services;

public sealed class GitHubService : IGitHubService
{
    private static readonly TimeSpan PushTimeout = TimeSpan.FromSeconds(30);
    private readonly Func<string, IGitHubClient> gitHubClientFactory;

    public GitHubService(Func<string, IGitHubClient> gitHubClientFactory)
    {
        this.gitHubClientFactory = gitHubClientFactory;
    }

    public async Task<WorkflowRunSummary?> GetLatestWorkflowRunAsync(string accessToken, string orgName, string repoName, string workflowFile, string branch, CancellationToken ct = default)
    {
        try
        {
            var client = gitHubClientFactory(accessToken);
            var runs = await client.Actions.Workflows.Runs.ListByWorkflow(
                orgName, repoName, workflowFile,
                new WorkflowRunsRequest { Branch = branch },
                new ApiOptions { PageSize = 1, PageCount = 1, StartPage = 1 });
            var run = runs.WorkflowRuns.FirstOrDefault();
            if (run is null)
                return null;
            var completed = run.Status.StringValue == "completed";
            var skipped = false;
            if (completed)
            {
                var jobs = await client.Actions.Workflows.Jobs.List(orgName, repoName, run.Id);
                skipped = jobs.Jobs.Any(job => job.Conclusion?.StringValue == "skipped");
            }
            return new WorkflowRunSummary(run.Name, run.Status.StringValue, run.Conclusion?.StringValue, run.HtmlUrl, skipped);
        }
        catch (Octokit.NotFoundException)
        {
            return null;
        }
    }

    public async Task DispatchWorkflowAsync(string accessToken, string orgName, string repoName, string workflowFile, string branch, CancellationToken ct = default) =>
        await gitHubClientFactory(accessToken).Actions.Workflows.CreateDispatch(orgName, repoName, workflowFile, new CreateWorkflowDispatch(branch));

    public async Task<bool> RepositoryExistsAsync(string accessToken, string orgName, string repoName, CancellationToken ct = default)
    {
        try
        {
            await gitHubClientFactory(accessToken).Repository.Get(orgName, repoName);
            return true;
        }
        catch (Octokit.NotFoundException)
        {
            return false;
        }
    }

    public async Task<string> CreateRepositoryAsync(string accessToken, string orgName, string repoName, string description, bool isPrivate, CancellationToken ct = default)
    {
        var client = gitHubClientFactory(accessToken);
        var newRepo = new NewRepository(repoName)
        {
            Description = description,
            Private = isPrivate,
            AutoInit = false
        };

        var repo = await client.Repository.Create(orgName, newRepo);
        return repo.HtmlUrl;
    }

    public async Task SetDefaultBranchAsync(string accessToken, string orgName, string repoName, string branch, CancellationToken ct = default)
    {
        await gitHubClientFactory(accessToken).Repository.Edit(orgName, repoName, new RepositoryUpdate { DefaultBranch = branch });
    }

    public async Task<BranchProtectionOutcome> ConfigureBranchProtectionAsync(string accessToken, string orgName, string repoName, string branch, CancellationToken ct = default)
    {
        var client = gitHubClientFactory(accessToken);
        var requiredReviews = new BranchProtectionRequiredReviewsUpdate(
            new BranchProtectionRequiredReviewsDismissalRestrictionsUpdate(false),
            dismissStaleReviews: false,
            requireCodeOwnerReviews: false,
            requiredApprovingReviewCount: 1
        );

        var settings = new BranchProtectionSettingsUpdate(
            requiredStatusChecks: null,
            requiredPullRequestReviews: requiredReviews,
            requiredSignatures: false,
            enforceAdmins: false,
            restrictions: null,
            requiredLinearHistory: false,
            allowForcePushes: false,
            allowDeletions: false,
            blockCreations: false,
            requiredConversationResolution: false
        );

        try
        {
            await client.Repository.Branch.UpdateBranchProtection(orgName, repoName, branch, settings);
            return BranchProtectionOutcome.Applied;
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Forbidden
            && (ex.Message.Contains("Upgrade", StringComparison.OrdinalIgnoreCase)
                || ex.Message.Contains("not available", StringComparison.OrdinalIgnoreCase)))
        {
            // GitHub Free: private repositories cannot have protected branches.
            return BranchProtectionOutcome.NotAvailable;
        }
        catch (ApiException)
        {
            return BranchProtectionOutcome.Failed;
        }
    }

    public async Task DeleteRepositoryAsync(string accessToken, string orgName, string repoName, CancellationToken ct = default)
    {
        await gitHubClientFactory(accessToken).Repository.Delete(orgName, repoName);
    }

    public async Task PushInitialCommitAsync(string cloneUrl, string accessToken, byte[] scaffoldZip, string authorName, string authorEmail, IReadOnlyList<string> branches, CancellationToken ct = default)
    {
        if (branches.Count == 0)
            throw new ArgumentException("At least one branch is required.", nameof(branches));

        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        try
        {
            Directory.CreateDirectory(tempDir);
            ZipFile.ExtractToDirectory(new MemoryStream(scaffoldZip), tempDir);

            LibGit2SharpRepository.Init(tempDir);

            using var repo = new LibGit2SharpRepository(tempDir);
            Commands.Stage(repo, "*");

            var signature = new LibGit2SharpSignature(authorName, authorEmail, DateTimeOffset.UtcNow);
            var commit = repo.Commit("feat: initial scaffold generated by Pervaxis Forge", signature, signature);

            // The local default branch name depends on git settings (master or main), so name every branch explicitly.
            foreach (var branch in branches)
            {
                if (repo.Branches[branch] is null)
                    repo.CreateBranch(branch, commit);
            }

            var remoteUri = cloneUrl.EndsWith(".git") ? cloneUrl : $"{cloneUrl}.git";
            var remote = repo.Network.Remotes.Add("origin", remoteUri);
            var refSpecs = PushRefSpecs(branches);

            var options = new PushOptions
            {
                CredentialsProvider = (url, usernameFromUrl, types) =>
                    new UsernamePasswordCredentials
                    {
                        Username = "x-access-token",
                        Password = accessToken
                    }
            };

            // LibGit2Sharp push is synchronous — run on the thread pool and enforce a hard timeout
            // so a stalled push does not block the Lambda until its function timeout.
            // One branch per push, in the given order (main first). GitHub never runs push-triggered workflows in a
            // repository whose first push creates several branches that already contain workflow files (issue #385).
            await Task.Run(() =>
            {
                foreach (var refSpec in refSpecs)
                    repo.Network.Push(remote, refSpec, options);
            }, ct).WaitAsync(PushTimeout, ct);
        }
        finally
        {
            TryDeleteDirectory(tempDir);
        }
    }

    /// <summary>The refspec of each branch, in push order. Each one is pushed on its own (issue #385).</summary>
    public static IReadOnlyList<string> PushRefSpecs(IReadOnlyList<string> branches) =>
        branches.Select(b => $"refs/heads/{b}:refs/heads/{b}").ToArray();

    /// <summary>Git marks its object files read-only, which blocks deletion on Windows. Cleanup never fails a push.</summary>
    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (!Directory.Exists(path))
                return;
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(path, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A leftover temp folder is harmless; Lambda clears /tmp with the execution environment.
        }
    }
}
