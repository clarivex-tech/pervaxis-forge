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

using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using Pervaxis.Forge.Api.Infrastructure.Http;
using Pervaxis.Forge.Api.Models.Configuration;
using Polly.Timeout;

namespace Pervaxis.Forge.Api.Services;

public sealed class GitHubDeploymentSettingsService(
    IGitHubHttpClient httpClient,
    IGitHubStudioTokenProvider tokenProvider,
    IOptions<ForgeGitHubOptions> options) : IGitHubDeploymentSettingsService
{
    public async Task ConfigureAsync(string repository, string environment, string accountId, string region, bool deployFromMain, CancellationToken ct = default)
    {
        var org = options.Value.Organization;
        var root = $"/repos/{Uri.EscapeDataString(org)}/{Uri.EscapeDataString(repository)}";
        var environmentPath = $"{root}/environments/{Uri.EscapeDataString(environment)}";

        try
        {
            var token = await tokenProvider.GetTokenAsync(ct);
            await SendAsync(HttpMethod.Put, environmentPath, new { }, token, ct);
            await SendAsync(HttpMethod.Post, $"{environmentPath}/variables", new { name = "AWS_ACCOUNT_ID", value = accountId }, token, ct);
            await SendAsync(HttpMethod.Post, $"{environmentPath}/variables", new { name = "AWS_REGION", value = region }, token, ct);
            await SendAsync(HttpMethod.Post, $"{root}/actions/variables", new { name = "MAIN_ENVIRONMENT", value = environment }, token, ct);
            // Last, so a print is never confirmed for deployment before its other settings exist.
            if (deployFromMain)
                await SendAsync(HttpMethod.Post, $"{root}/actions/variables", new { name = "DEPLOY_FROM_MAIN", value = "true" }, token, ct);
        }
        catch (Exception ex) when (ex is PrintRepositoryException or HttpRequestException or TimeoutRejectedException
            || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            throw new PrintRepositoryException(
                $"Repository {org}/{repository} was created, but its deployment settings could not be configured. Check GitHub permissions and configure the settings or remove the repository before retrying.", ex);
        }
    }

    public async Task EnableDeployFromMainAsync(string repository, CancellationToken ct = default)
    {
        var org = options.Value.Organization;
        var variables = $"/repos/{Uri.EscapeDataString(org)}/{Uri.EscapeDataString(repository)}/actions/variables";
        try
        {
            var token = await tokenProvider.GetTokenAsync(ct);
            using var create = new HttpRequestMessage(HttpMethod.Post, variables);
            create.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            create.Headers.UserAgent.ParseAdd("pervaxis-forge");
            create.Content = JsonContent.Create(new { name = "DEPLOY_FROM_MAIN", value = "true" });
            using var created = await httpClient.Client.SendAsync(create, ct);
            // 409: the variable exists (for example set to false); update it instead.
            if (created.StatusCode == System.Net.HttpStatusCode.Conflict)
                await SendAsync(HttpMethod.Patch, $"{variables}/DEPLOY_FROM_MAIN", new { name = "DEPLOY_FROM_MAIN", value = "true" }, token, ct);
            else
                created.EnsureSuccessStatusCode();
        }
        catch (Exception ex) when (ex is PrintRepositoryException or HttpRequestException or TimeoutRejectedException
            || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            throw new PrintRepositoryException($"Could not confirm deploy-from-main on {org}/{repository}. Check GitHub permissions.", ex);
        }
    }

    private async Task SendAsync(HttpMethod method, string path, object payload, string token, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.UserAgent.ParseAdd("pervaxis-forge");
        request.Content = JsonContent.Create(payload);
        using var response = await httpClient.Client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
}
