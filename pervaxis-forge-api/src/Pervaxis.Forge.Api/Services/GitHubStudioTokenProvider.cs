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
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Pervaxis.Forge.Api.Models.Configuration;

namespace Pervaxis.Forge.Api.Services;

/// <summary>Supplies the Forge-owned token for the print organization (spec G2).</summary>
public interface IGitHubStudioTokenProvider
{
    /// <exception cref="PrintRepositoryException">The token is not configured or cannot be read.</exception>
    Task<string> GetTokenAsync(CancellationToken ct = default);
}

public sealed class GitHubStudioTokenProvider(
    IOptions<ForgeGitHubOptions> options,
    IMemoryCache cache,
    IAmazonSecretsManager? secretsManager = null) : IGitHubStudioTokenProvider
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
    private readonly ForgeGitHubOptions _options = options.Value;

    public async Task<string> GetTokenAsync(CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(_options.Token))
            return _options.Token.Trim();

        if (string.IsNullOrWhiteSpace(_options.TokenSecretId) || secretsManager is null)
        {
            throw new PrintRepositoryException(
                $"GitHub is not configured: set {ForgeGitHubOptions.SectionName}:TokenSecretId (or :Token in user secrets).");
        }

        var cacheKey = "forge-github-studio-token:" + _options.TokenSecretId;
        if (cache.TryGetValue(cacheKey, out string? cached) && !string.IsNullOrEmpty(cached))
            return cached;

        try
        {
            var secret = await secretsManager.GetSecretValueAsync(new GetSecretValueRequest { SecretId = _options.TokenSecretId }, ct);
            var token = secret.SecretString?.Trim();
            if (string.IsNullOrEmpty(token))
                throw new PrintRepositoryException("The GitHub token secret is empty.");
            cache.Set(cacheKey, token, CacheDuration);
            return token;
        }
        catch (AmazonSecretsManagerException ex)
        {
            throw new PrintRepositoryException("Could not read the GitHub token from Secrets Manager.", ex);
        }
    }
}
