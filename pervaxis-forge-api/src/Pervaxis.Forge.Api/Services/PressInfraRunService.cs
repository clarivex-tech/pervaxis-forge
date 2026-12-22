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
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;

namespace Pervaxis.Forge.Api.Services;

/// <summary>
/// Starts Press Infra preview and deploy runs in GitHub Actions and reads their results (spec 3.8, decision D4).
/// Forge never runs CDK itself: it runs on AWS Lambda with a short request limit.
/// </summary>
public interface IPressInfraRunService
{
    /// <summary>Starts a run for a vertical. Returns null when the vertical does not exist.</summary>
    /// <exception cref="PressInfraRunValidationException">The request or the vertical's AWS settings are not valid.</exception>
    /// <exception cref="PressInfraRunUnavailableException">GitHub is not configured or did not accept the run.</exception>
    Task<PressInfraRunStartedResponse?> StartAsync(string verticalSlug, StartPressInfraRunRequest request, string startedBy, CancellationToken ct = default);

    /// <summary>Reads a run started for this vertical. Returns null when the vertical or the run does not exist, or the run belongs to another vertical.</summary>
    /// <exception cref="PressInfraRunUnavailableException">GitHub is not configured or could not be read.</exception>
    Task<PressInfraRunResponse?> GetAsync(string verticalSlug, long runId, CancellationToken ct = default);

    /// <summary>The most recent Press Infra run (plan or deploy) for the vertical and environment, or null when there is none recently.</summary>
    /// <exception cref="PressInfraRunUnavailableException">GitHub is not configured or could not be read.</exception>
    Task<PressInfraRunResponse?> FindLatestAsync(string verticalSlug, string environment, CancellationToken ct = default);

    /// <summary>
    /// Starts the account-bootstrap workflow for an account Forge created (issue #395). The caller has already checked
    /// that the account belongs to the vertical and is in the forge-verticals OU.
    /// </summary>
    /// <exception cref="PressInfraRunValidationException">An input is not valid.</exception>
    /// <exception cref="PressInfraRunUnavailableException">GitHub is not configured or did not accept the run.</exception>
    Task<PressInfraRunStartedResponse> StartBootstrapAsync(StartAccountBootstrapRequest request, string accountId, string startedBy, CancellationToken ct = default);

    /// <summary>Reads an account-bootstrap run. Returns null when it does not exist or is not an account-bootstrap run.</summary>
    /// <exception cref="PressInfraRunUnavailableException">GitHub is not configured or could not be read.</exception>
    Task<PressInfraRunResponse?> GetBootstrapAsync(long runId, CancellationToken ct = default);
}

/// <summary>The request or the vertical's settings are not valid. <see cref="Errors"/> is keyed by field.</summary>
public sealed class PressInfraRunValidationException(IReadOnlyDictionary<string, string[]> errors)
    : Exception("The Press Infra run request is not valid.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

/// <summary>GitHub is not configured, or it did not accept or return the run.</summary>
public sealed class PressInfraRunUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

public sealed partial class PressInfraRunService(
    ForgeDbContext db,
    IHttpClientFactory httpClientFactory,
    IOptions<PressInfraGitHubOptions> options,
    IMemoryCache cache,
    ILogger<PressInfraRunService> logger,
    IAmazonSecretsManager? secretsManager = null) : IPressInfraRunService
{
    /// <summary>Name of the HTTP client registered for the GitHub API. Automatic redirects must be off.</summary>
    public const string HttpClientName = "PressInfraGitHub";

    public const string ModePlan = "plan";
    public const string ModeDeploy = "deploy";
    public const string DeployConfirmation = "DEPLOY";
    /// <summary>The mode reported for account-bootstrap runs.</summary>
    public const string BootstrapMode = "bootstrap";

    /// <summary>The environment Press Infra provisions the BFF database in (pervaxis-forge-infra Database stack).</summary>
    public const string DatabaseEnvironment = "dev";

    private const string ApiVersion = "2022-11-28";
    private const long MaxArtifactBytes = 1024 * 1024;
    private const int RecentRunsPage = 50;
    private static readonly TimeSpan TokenCacheDuration = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly PressInfraGitHubOptions _options = options.Value;

    public static string ReplaceConfirmation(string domain, string environment) => $"REPLACE {domain}-{environment}";

    public async Task<PressInfraRunStartedResponse?> StartAsync(
        string verticalSlug, StartPressInfraRunRequest request, string startedBy, CancellationToken ct = default)
    {
        var vertical = await db.Verticals
            .AsNoTracking()
            .Include(v => v.CloudConfig)
            .FirstOrDefaultAsync(v => v.Slug == verticalSlug && v.IsActive, ct);
        if (vertical is null)
            return null;

        var domain = vertical.Slug;
        var mode = (request.Mode ?? string.Empty).Trim().ToLowerInvariant();
        var environment = (request.Environment ?? string.Empty).Trim().ToLowerInvariant();
        var costCenter = (request.CostCenter ?? string.Empty).Trim();
        var owner = string.IsNullOrWhiteSpace(request.Owner) ? vertical.OwnerEmail?.Trim() ?? string.Empty : request.Owner.Trim();
        var confirmation = request.Confirmation?.Trim() ?? string.Empty;
        var accountId = vertical.CloudConfig?.AwsAccountId?.Trim() ?? string.Empty;
        var region = vertical.CloudConfig?.DefaultRegion?.Trim() ?? string.Empty;
        var localPort = vertical.LocalPort;

        // Same rules as pervaxis-forge-infra/lib/config/inputs.ts and the workflow's input check (spec R1).
        var errors = new Dictionary<string, string[]>();
        if (mode is not (ModePlan or ModeDeploy))
            errors["mode"] = ["Mode must be plan or deploy."];
        if (!PressInfraStatusService.Environments.Contains(environment))
            errors["environment"] = [$"Environment must be one of {string.Join(", ", PressInfraStatusService.Environments)}."];
        if (!CostCenterPattern().IsMatch(costCenter))
            errors["costCenter"] = ["Cost center must be 1–32 letters, digits, hyphens or underscores, starting with a letter or digit."];
        if (owner.Length > 254 || !EmailPattern().IsMatch(owner))
            errors["owner"] = ["Owner must be an email address."];
        if (!DomainPattern().IsMatch(domain))
            errors["domain"] = [$"The vertical slug '{domain}' cannot be used as a Press Infra domain: it must be 3–30 lowercase letters, digits or single hyphens, starting with a letter."];
        if (!string.Equals(vertical.CloudConfig?.Provider, "AWS", StringComparison.OrdinalIgnoreCase) || !AccountPattern().IsMatch(accountId))
            errors["accountId"] = ["The vertical has no 12-digit AWS account ID. Add it to the vertical first."];
        if (!RegionPattern().IsMatch(region))
            errors["region"] = ["The vertical has no valid AWS region. Add it to the vertical first."];
        if (localPort is < 1024 or > 65535)
            errors["localPort"] = ["The vertical has no valid local development port. Re-enroll or repair the vertical first."];
        if (mode == ModeDeploy && errors.Count == 0
            && confirmation != DeployConfirmation && confirmation != ReplaceConfirmation(domain, environment))
        {
            errors["confirmation"] = [$"Type {DeployConfirmation}, or {ReplaceConfirmation(domain, environment)} when the preview reported data at risk."];
        }
        if (mode == ModePlan)
            confirmation = string.Empty;
        // The hosted BFF needs its database; Press Infra provisions one in dev only.
        var includeDatabase = request.IncludeDatabase ?? environment == DatabaseEnvironment;
        if (includeDatabase && environment != DatabaseEnvironment)
            errors["includeDatabase"] = [$"The database is currently available only in {DatabaseEnvironment}."];
        if (errors.Count > 0)
            throw new PressInfraRunValidationException(errors);

        var requestId = Guid.NewGuid().ToString();
        var body = new
        {
            @ref = _options.Ref,
            return_run_details = true,
            inputs = new Dictionary<string, string>
            {
                ["mode"] = mode,
                ["account"] = accountId,
                ["region"] = region,
                ["domain"] = domain,
                ["environment"] = environment,
                ["owner"] = owner,
                ["costCenter"] = costCenter,
                ["localPort"] = localPort.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["confirmation"] = confirmation,
                ["requestId"] = requestId,
                ["database"] = includeDatabase ? "true" : "false",
            },
        };

        var client = await CreateClientAsync(ct);
        DispatchResponse? dispatched;
        try
        {
            using var response = await client.PostAsJsonAsync(
                $"repos/{_options.Owner}/{_options.Repository}/actions/workflows/{_options.WorkflowFile}/dispatches", body, Json, ct);
            if (!response.IsSuccessStatusCode)
                throw new PressInfraRunUnavailableException($"GitHub did not start the run (HTTP {(int)response.StatusCode}). {await ErrorMessageAsync(response, ct)}");
            dispatched = await response.Content.ReadFromJsonAsync<DispatchResponse>(Json, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new PressInfraRunUnavailableException("Could not reach GitHub to start the run.", ex);
        }

        if (dispatched is null || dispatched.WorkflowRunId <= 0)
            throw new PressInfraRunUnavailableException("GitHub started the run but did not return its ID.");

        // Audit (spec R9.1). The owner email and account ID are not logged.
        logger.LogInformation(
            "Press Infra {Mode} run {RunId} (request {RequestId}) started for {Domain}-{Environment} by {StartedBy}",
            mode, dispatched.WorkflowRunId, requestId, domain, environment, startedBy);

        return new PressInfraRunStartedResponse
        {
            RunId = dispatched.WorkflowRunId,
            RequestId = requestId,
            Mode = mode,
            Environment = environment,
            RunUrl = dispatched.HtmlUrl ?? $"https://github.com/{_options.Owner}/{_options.Repository}/actions/runs/{dispatched.WorkflowRunId}",
        };
    }

    public async Task<PressInfraRunResponse?> GetAsync(string verticalSlug, long runId, CancellationToken ct = default)
    {
        if (runId <= 0)
            return null;

        var exists = await db.Verticals.AsNoTracking().AnyAsync(v => v.Slug == verticalSlug && v.IsActive, ct);
        if (!exists)
            return null;

        var client = await CreateClientAsync(ct);
        WorkflowRun? run;
        try
        {
            using var response = await client.GetAsync($"repos/{_options.Owner}/{_options.Repository}/actions/runs/{runId}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;
            if (!response.IsSuccessStatusCode)
                throw new PressInfraRunUnavailableException($"Could not read the run from GitHub (HTTP {(int)response.StatusCode}).");
            run = await response.Content.ReadFromJsonAsync<WorkflowRun>(Json, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new PressInfraRunUnavailableException("Could not reach GitHub to read the run.", ex);
        }

        // Only runs of the Press Infra workflow for this vertical: the run name is
        // "Press Infra <mode> <domain>-<environment> [<requestId>]" (see press-infra-deploy.yml).
        if (run is null || run.Path is null
            || !run.Path.EndsWith("/" + _options.WorkflowFile, StringComparison.Ordinal)
            || RunNamePattern().Match(run.DisplayTitle ?? string.Empty) is not { Success: true } name
            || name.Groups["domain"].Value != verticalSlug)
        {
            return null;
        }

        var state = run.Status switch
        {
            "completed" => PressInfraRunState.Completed,
            "in_progress" => PressInfraRunState.InProgress,
            _ => PressInfraRunState.Queued,
        };
        var requestId = name.Groups["requestId"].Value;
        var result = state == PressInfraRunState.Completed ? await ReadResultAsync(client, runId, requestId, ct) : null;

        return new PressInfraRunResponse
        {
            RunId = runId,
            RequestId = requestId,
            Mode = name.Groups["mode"].Value,
            Environment = name.Groups["environment"].Value,
            State = state,
            Conclusion = state == PressInfraRunState.Completed ? run.Conclusion : null,
            RunUrl = run.HtmlUrl ?? $"https://github.com/{_options.Owner}/{_options.Repository}/actions/runs/{runId}",
            Result = result,
        };
    }

    public async Task<PressInfraRunResponse?> FindLatestAsync(string verticalSlug, string environment, CancellationToken ct = default)
    {
        var client = await CreateClientAsync(ct);
        RunList? list;
        try
        {
            // Newest first. Runs of all verticals share the workflow, so read a page and match the run name.
            using var response = await client.GetAsync(
                $"repos/{_options.Owner}/{_options.Repository}/actions/workflows/{_options.WorkflowFile}/runs?per_page={RecentRunsPage}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;
            if (!response.IsSuccessStatusCode)
                throw new PressInfraRunUnavailableException($"Could not list the Press Infra runs (HTTP {(int)response.StatusCode}).");
            list = await response.Content.ReadFromJsonAsync<RunList>(Json, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new PressInfraRunUnavailableException("Could not reach GitHub to list the Press Infra runs.", ex);
        }

        var latest = (list?.WorkflowRuns ?? []).FirstOrDefault(run =>
            RunNamePattern().Match(run.DisplayTitle ?? string.Empty) is { Success: true } name
            && name.Groups["domain"].Value == verticalSlug
            && name.Groups["environment"].Value == environment);
        return latest is null ? null : await GetAsync(verticalSlug, latest.Id, ct);
    }

    public async Task<PressInfraRunStartedResponse> StartBootstrapAsync(
        StartAccountBootstrapRequest request, string accountId, string startedBy, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var domain = (request.VerticalSlug ?? string.Empty).Trim();
        var environment = (request.Environment ?? string.Empty).Trim().ToLowerInvariant();
        var owner = (request.Owner ?? string.Empty).Trim();
        var costCenter = (request.CostCenter ?? string.Empty).Trim();
        var region = string.IsNullOrWhiteSpace(request.Region) ? "us-east-1" : request.Region.Trim();
        accountId = (accountId ?? string.Empty).Trim();

        var errors = new Dictionary<string, string[]>();
        if (!AccountPattern().IsMatch(accountId))
            errors["accountId"] = ["Account ID must be 12 digits."];
        if (!DomainPattern().IsMatch(domain))
            errors["verticalSlug"] = ["Vertical slug must be 3–30 lowercase letters, digits or single hyphens, starting with a letter."];
        if (!PressInfraStatusService.Environments.Contains(environment))
            errors["environment"] = [$"Environment must be one of {string.Join(", ", PressInfraStatusService.Environments)}."];
        if (owner.Length > 254 || !EmailPattern().IsMatch(owner))
            errors["owner"] = ["Owner must be an email address."];
        if (!CostCenterPattern().IsMatch(costCenter))
            errors["costCenter"] = ["Cost center must be 1–32 letters, digits, hyphens or underscores, starting with a letter or digit."];
        if (!RegionPattern().IsMatch(region))
            errors["region"] = ["Region must be an AWS region such as us-east-1."];
        if (errors.Count > 0)
            throw new PressInfraRunValidationException(errors);

        var requestId = Guid.NewGuid().ToString();
        var body = new
        {
            @ref = _options.Ref,
            return_run_details = true,
            inputs = new Dictionary<string, string>
            {
                ["account"] = accountId,
                ["region"] = region,
                ["domain"] = domain,
                ["environment"] = environment,
                ["owner"] = owner,
                ["costCenter"] = costCenter,
                ["requestId"] = requestId,
            },
        };

        var client = await CreateClientAsync(ct);
        DispatchResponse? dispatched;
        try
        {
            using var response = await client.PostAsJsonAsync(
                $"repos/{_options.Owner}/{_options.Repository}/actions/workflows/{_options.BootstrapWorkflowFile}/dispatches", body, Json, ct);
            if (!response.IsSuccessStatusCode)
                throw new PressInfraRunUnavailableException($"GitHub did not start the bootstrap run (HTTP {(int)response.StatusCode}). {await ErrorMessageAsync(response, ct)}");
            dispatched = await response.Content.ReadFromJsonAsync<DispatchResponse>(Json, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new PressInfraRunUnavailableException("Could not reach GitHub to start the bootstrap run.", ex);
        }

        if (dispatched is null || dispatched.WorkflowRunId <= 0)
            throw new PressInfraRunUnavailableException("GitHub started the bootstrap run but did not return its ID.");

        // The owner email and account ID are not logged.
        logger.LogInformation("Account bootstrap run {RunId} (request {RequestId}) started for {Domain}-{Environment} by {StartedBy}",
            dispatched.WorkflowRunId, requestId, domain, environment, startedBy);

        return new PressInfraRunStartedResponse
        {
            RunId = dispatched.WorkflowRunId,
            RequestId = requestId,
            Mode = BootstrapMode,
            Environment = environment,
            RunUrl = dispatched.HtmlUrl ?? $"https://github.com/{_options.Owner}/{_options.Repository}/actions/runs/{dispatched.WorkflowRunId}",
        };
    }

    public async Task<PressInfraRunResponse?> GetBootstrapAsync(long runId, CancellationToken ct = default)
    {
        if (runId <= 0)
            return null;

        var client = await CreateClientAsync(ct);
        WorkflowRun? run;
        try
        {
            using var response = await client.GetAsync($"repos/{_options.Owner}/{_options.Repository}/actions/runs/{runId}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;
            if (!response.IsSuccessStatusCode)
                throw new PressInfraRunUnavailableException($"Could not read the run from GitHub (HTTP {(int)response.StatusCode}).");
            run = await response.Content.ReadFromJsonAsync<WorkflowRun>(Json, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw new PressInfraRunUnavailableException("Could not reach GitHub to read the run.", ex);
        }

        // "Account bootstrap <domain>-<environment> [<requestId>]" (see account-bootstrap.yml).
        if (run is null || run.Path is null
            || !run.Path.EndsWith("/" + _options.BootstrapWorkflowFile, StringComparison.Ordinal)
            || BootstrapRunNamePattern().Match(run.DisplayTitle ?? string.Empty) is not { Success: true } name)
        {
            return null;
        }

        var state = run.Status switch
        {
            "completed" => PressInfraRunState.Completed,
            "in_progress" => PressInfraRunState.InProgress,
            _ => PressInfraRunState.Queued,
        };
        return new PressInfraRunResponse
        {
            RunId = runId,
            RequestId = name.Groups["requestId"].Value,
            Mode = BootstrapMode,
            Environment = name.Groups["environment"].Value,
            State = state,
            Conclusion = state == PressInfraRunState.Completed ? run.Conclusion : null,
            RunUrl = run.HtmlUrl ?? $"https://github.com/{_options.Owner}/{_options.Repository}/actions/runs/{runId}",
        };
    }

    /// <summary>Downloads the run's artifact and reads <c>result.json</c>. Returns null when there is none.</summary>
    private async Task<PressInfraRunResult?> ReadResultAsync(HttpClient client, long runId, string requestId, CancellationToken ct)
    {
        try
        {
            var list = await client.GetFromJsonAsync<ArtifactList>(
                $"repos/{_options.Owner}/{_options.Repository}/actions/runs/{runId}/artifacts?name=press-infra-{requestId}", Json, ct);
            var artifact = list?.Artifacts?.FirstOrDefault(a => !a.Expired && a.ArchiveDownloadUrl is not null);
            if (artifact is null || artifact.SizeInBytes > MaxArtifactBytes)
                return null;

            // GitHub answers with a redirect to short-lived storage. Follow it without the GitHub token.
            using var first = await client.GetAsync(artifact.ArchiveDownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            if (first.StatusCode is HttpStatusCode.Found or HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect
                && first.Headers.Location is { } location)
            {
                var storage = httpClientFactory.CreateClient(HttpClientName + ".Storage");
                using var download = await storage.GetAsync(location, HttpCompletionOption.ResponseHeadersRead, ct);
                return await ReadResultZipAsync(download, ct);
            }

            return await ReadResultZipAsync(first, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidDataException
                                      or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Press Infra run {RunId}: could not read its result artifact", runId);
            return null;
        }
    }

    private static async Task<PressInfraRunResult?> ReadResultZipAsync(HttpResponseMessage download, CancellationToken ct)
    {
        if (!download.IsSuccessStatusCode || download.Content.Headers.ContentLength > MaxArtifactBytes)
            return null;

        await using var stream = await download.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        if (buffer.Length > MaxArtifactBytes)
            return null;

        buffer.Position = 0;
        using var zip = new ZipArchive(buffer, ZipArchiveMode.Read);
        var entry = zip.GetEntry("result.json");
        if (entry is null || entry.Length > MaxArtifactBytes)
            return null;

        await using var json = entry.Open();
        return await JsonSerializer.DeserializeAsync<PressInfraRunResult>(json, Json, ct);
    }

    private async Task<HttpClient> CreateClientAsync(CancellationToken ct)
    {
        var token = await GetTokenAsync(ct);
        var client = httpClientFactory.CreateClient(HttpClientName);
        client.BaseAddress ??= new Uri("https://api.github.com/");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("pervaxis-forge", "1.0"));
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", ApiVersion);
        return client;
    }

    private async Task<string> GetTokenAsync(CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(_options.Token))
            return _options.Token.Trim();

        if (string.IsNullOrWhiteSpace(_options.TokenSecretId) || secretsManager is null)
        {
            throw new PressInfraRunUnavailableException(
                $"Press Infra runs are not configured: set {PressInfraGitHubOptions.SectionName}:Token (user secrets) or {PressInfraGitHubOptions.SectionName}:TokenSecretId.");
        }

        var cacheKey = "press-infra-github-token:" + _options.TokenSecretId;
        if (cache.TryGetValue(cacheKey, out string? cached) && !string.IsNullOrEmpty(cached))
            return cached;

        try
        {
            var secret = await secretsManager.GetSecretValueAsync(new GetSecretValueRequest { SecretId = _options.TokenSecretId }, ct);
            var token = secret.SecretString?.Trim();
            if (string.IsNullOrEmpty(token))
                throw new PressInfraRunUnavailableException("The Press Infra GitHub token secret is empty.");
            cache.Set(cacheKey, token, TokenCacheDuration);
            return token;
        }
        catch (AmazonSecretsManagerException ex)
        {
            throw new PressInfraRunUnavailableException("Could not read the Press Infra GitHub token from Secrets Manager.", ex);
        }
    }

    private static async Task<string> ErrorMessageAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<GitHubError>(Json, ct);
            return error?.Message ?? string.Empty;
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    [GeneratedRegex(@"^\d{12}$")]
    private static partial Regex AccountPattern();

    [GeneratedRegex(@"^[a-z]{2}(-[a-z]+)+-\d$")]
    private static partial Regex RegionPattern();

    [GeneratedRegex(@"^[a-z](?!.*--)[a-z0-9-]{1,28}[a-z0-9]$")]
    private static partial Regex DomainPattern();

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9_-]{0,31}$")]
    private static partial Regex CostCenterPattern();

    [GeneratedRegex(@"^Press Infra (?<mode>plan|deploy) (?<domain>[a-z0-9-]+)-(?<environment>dev|stage|prod) \[(?<requestId>[A-Za-z0-9-]{8,64})\]$")]
    private static partial Regex RunNamePattern();

    [GeneratedRegex(@"^Account bootstrap (?<domain>[a-z0-9-]+)-(?<environment>dev|stage|prod) \[(?<requestId>[A-Za-z0-9-]{8,64})\]$")]
    private static partial Regex BootstrapRunNamePattern();

    private sealed record DispatchResponse(
        [property: JsonPropertyName("workflow_run_id")] long WorkflowRunId,
        [property: JsonPropertyName("html_url")] string? HtmlUrl);

    private sealed record WorkflowRun(
        [property: JsonPropertyName("display_title")] string? DisplayTitle,
        [property: JsonPropertyName("path")] string? Path,
        [property: JsonPropertyName("status")] string? Status,
        [property: JsonPropertyName("conclusion")] string? Conclusion,
        [property: JsonPropertyName("html_url")] string? HtmlUrl);

    private sealed record RunList([property: JsonPropertyName("workflow_runs")] IReadOnlyList<ListedRun>? WorkflowRuns);

    private sealed record ListedRun(
        [property: JsonPropertyName("id")] long Id,
        [property: JsonPropertyName("display_title")] string? DisplayTitle);

    private sealed record ArtifactList([property: JsonPropertyName("artifacts")] IReadOnlyList<Artifact>? Artifacts);

    private sealed record Artifact(
        [property: JsonPropertyName("archive_download_url")] string? ArchiveDownloadUrl,
        [property: JsonPropertyName("size_in_bytes")] long SizeInBytes,
        [property: JsonPropertyName("expired")] bool Expired);

    private sealed record GitHubError([property: JsonPropertyName("message")] string? Message);
}
