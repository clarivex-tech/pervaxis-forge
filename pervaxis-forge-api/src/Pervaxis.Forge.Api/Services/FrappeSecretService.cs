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

using System.Text.Json;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.Extensions.Logging;

namespace Pervaxis.Forge.Api.Services;

/// <summary>
/// Service for securely storing and retrieving Frappe site credentials in AWS Secrets Manager.
/// Never logs credential values.
/// </summary>
public sealed class FrappeSecretService(IAmazonSecretsManager secretsManager, ILogger<FrappeSecretService> logger) : IFrappeSecretService
{
    private const string SecretNamePattern = "{0}/vertical/{1}/frappe";

    public async Task<string> StoreAsync(
        string verticalId,
        string siteUrl,
        string apiKey,
        string apiSecret,
        CancellationToken cancellationToken = default)
    {
        var secretName = GetSecretName(verticalId);
        var secretValue = JsonSerializer.Serialize(new FrappeCredentials
        {
            SiteUrl = siteUrl,
            ApiKey = apiKey,
            ApiSecret = apiSecret
        });

        try
        {
            var request = new PutSecretValueRequest
            {
                SecretId = secretName,
                SecretString = secretValue
            };

            var response = await secretsManager.PutSecretValueAsync(request, cancellationToken);
            logger.LogInformation("Frappe credentials stored for vertical {VerticalId}", verticalId);
            return response.ARN;
        }
        catch (ResourceNotFoundException)
        {
            // Secret does not exist, create it
            var createRequest = new CreateSecretRequest
            {
                Name = secretName,
                SecretString = secretValue
            };

            var createResponse = await secretsManager.CreateSecretAsync(createRequest, cancellationToken);
            logger.LogInformation("Frappe secret created for vertical {VerticalId}", verticalId);
            return createResponse.ARN;
        }
    }

    public async Task<(string SiteUrl, string ApiKey, string ApiSecret)?> RetrieveAsync(
        string verticalId,
        CancellationToken cancellationToken = default)
    {
        var secretName = GetSecretName(verticalId);

        try
        {
            var request = new GetSecretValueRequest
            {
                SecretId = secretName
            };

            var response = await secretsManager.GetSecretValueAsync(request, cancellationToken);

            if (string.IsNullOrWhiteSpace(response.SecretString))
            {
                logger.LogWarning("Frappe secret for vertical {VerticalId} is empty", verticalId);
                return null;
            }

            var credentials = JsonSerializer.Deserialize<FrappeCredentials>(response.SecretString);

            if (credentials is null)
            {
                logger.LogWarning("Failed to deserialize Frappe credentials for vertical {VerticalId}", verticalId);
                return null;
            }

            return (credentials.SiteUrl, credentials.ApiKey, credentials.ApiSecret);
        }
        catch (ResourceNotFoundException)
        {
            logger.LogDebug("Frappe secret not found for vertical {VerticalId}", verticalId);
            return null;
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Invalid JSON in Frappe secret for vertical {VerticalId}", verticalId);
            return null;
        }
    }

    public async Task<bool> ValidateAsync(
        string verticalId,
        CancellationToken cancellationToken = default)
    {
        var secretName = GetSecretName(verticalId);

        try
        {
            var request = new DescribeSecretRequest
            {
                SecretId = secretName
            };

            await secretsManager.DescribeSecretAsync(request, cancellationToken);
            logger.LogDebug("Frappe secret is valid for vertical {VerticalId}", verticalId);
            return true;
        }
        catch (ResourceNotFoundException)
        {
            logger.LogDebug("Frappe secret does not exist for vertical {VerticalId}", verticalId);
            return false;
        }
    }

    private static string GetSecretName(string verticalId)
    {
        // The workspace name is typically derived from configuration or environment.
        // For now, use "forge" as the workspace identifier. This can be injected via configuration if needed.
        var workspace = "forge";
        return string.Format(SecretNamePattern, workspace, verticalId);
    }

    /// <summary>
    /// Internal DTO for Frappe credentials serialization. Never logged.
    /// </summary>
    private record FrappeCredentials
    {
        [System.Text.Json.Serialization.JsonPropertyName("siteUrl")]
        public required string SiteUrl { get; init; }

        [System.Text.Json.Serialization.JsonPropertyName("apiKey")]
        public required string ApiKey { get; init; }

        [System.Text.Json.Serialization.JsonPropertyName("apiSecret")]
        public required string ApiSecret { get; init; }
    }
}
