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
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Amazon.Runtime;
using Microsoft.Extensions.Logging;

namespace Pervaxis.Forge.Api.Services;

/// <summary>
/// Implementation of IFrappeCloudClient that communicates with Frappe Cloud REST API.
/// Credentials are retrieved from AWS Secrets Manager at initialization.
/// </summary>
public sealed class FrappeCloudClient : IFrappeCloudClient
{
    private const string FrappeCloudApiBaseUrl = "https://frappecloud.com/api/method/";
    private readonly HttpClient _httpClient;
    private readonly ILogger<FrappeCloudClient> _logger;
    private string? _apiKey;
    private string? _apiSecret;

    public FrappeCloudClient(HttpClient httpClient, ILogger<FrappeCloudClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Initializes the client with credentials from AWS Secrets Manager.
    /// Must be called before any API operations.
    /// </summary>
    /// <param name="secretArn">ARN of the Secrets Manager secret containing apiKey and apiSecret.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="FrappeCloudException">Thrown when credentials cannot be retrieved.</exception>
    public async Task InitializeAsync(string secretArn, CancellationToken cancellationToken = default)
    {
        try
        {
            var secretsManager = new AmazonSecretsManagerClient();
            var request = new GetSecretValueRequest { SecretId = secretArn };
            var response = await secretsManager.GetSecretValueAsync(request, cancellationToken);

            var secretString = response.SecretString;
            var secretJson = JsonSerializer.Deserialize<FrappeCloudCredentials>(secretString);

            if (secretJson?.ApiKey is null || secretJson.ApiSecret is null)
            {
                throw new FrappeCloudException(
                    "Frappe Cloud secret does not contain required apiKey and apiSecret fields.");
            }

            _apiKey = secretJson.ApiKey;
            _apiSecret = secretJson.ApiSecret;
            _logger.LogInformation("Frappe Cloud client initialized successfully.");
        }
        catch (AmazonSecretsManagerException ex) when (ex.ErrorCode == "ResourceNotFoundException")
        {
            throw new FrappeCloudException($"Frappe Cloud secret not found: {secretArn}", ex);
        }
        catch (JsonException ex)
        {
            throw new FrappeCloudException(
                "Invalid JSON format in Frappe Cloud secret. Expected apiKey and apiSecret fields.", ex);
        }
        catch (Exception ex)
        {
            throw new FrappeCloudException("Failed to initialize Frappe Cloud client with credentials.", ex);
        }
    }

    public async Task<FrappeCloudSite> CreateSiteAsync(
        string siteName,
        string product = "Frappe Cloud",
        string language = "en",
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var url = $"{FrappeCloudApiBaseUrl}frappe.client.insert";
        var payload = new
        {
            doctype = "Site",
            site = siteName,
            product,
            language,
        };

        var request = CreateAuthenticatedRequest(HttpMethod.Post, url, JsonSerializer.Serialize(payload));

        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            return await ProcessSiteResponse(response, $"create site '{siteName}'", cancellationToken);
        }
        catch (FrappeCloudException)
        {
            throw; // ProcessSiteResponse already wrapped the error
        }
        catch (HttpRequestException ex)
        {
            throw new FrappeCloudException($"HTTP request failed when creating Frappe site '{siteName}'.", ex);
        }
        catch (JsonException ex)
        {
            throw new FrappeCloudException($"Invalid JSON format when creating site '{siteName}'.", ex);
        }
    }

    public async Task<FrappeCloudSite> GetSiteAsync(string siteName, CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var url = $"{FrappeCloudApiBaseUrl}frappe.client.get?doctype=Site&name={Uri.EscapeDataString(siteName)}";
        var request = CreateAuthenticatedRequest(HttpMethod.Get, url, null);

        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            return await ProcessSiteResponse(response, $"get site '{siteName}'", cancellationToken);
        }
        catch (FrappeCloudException)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            throw new FrappeCloudException($"HTTP request failed when getting Frappe site '{siteName}'.", ex);
        }
        catch (JsonException ex)
        {
            throw new FrappeCloudException($"Invalid JSON format when getting site '{siteName}'.", ex);
        }
    }

    public async Task<List<FrappeCloudSite>> ListSitesAsync(CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        var url = $"{FrappeCloudApiBaseUrl}frappe.client.get_list?doctype=Site&fields=[\"name\",\"status\",\"domain\",\"creation\",\"modified\"]";
        var request = CreateAuthenticatedRequest(HttpMethod.Get, url, null);

        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new FrappeCloudException($"Frappe Cloud API error: {response.StatusCode}")
                {
                    StatusCode = (int)response.StatusCode,
                    ResponseContent = content,
                };
            }

            var content2 = await response.Content.ReadAsStringAsync(cancellationToken);
            try
            {
                var apiResponse = JsonSerializer.Deserialize<FrappeApiListResponse>(content2);

                if (apiResponse?.Message is null)
                {
                    throw new FrappeCloudException("Unexpected response format from Frappe Cloud API.");
                }

                return apiResponse.Message
                    .Select(site => new FrappeCloudSite(
                        Name: site.Name,
                        Status: site.Status,
                        Domain: site.Domain,
                        CreatedAt: site.Creation,
                        ModifiedAt: site.Modified))
                    .ToList();
            }
            catch (JsonException ex)
            {
                throw new FrappeCloudException("Invalid JSON format in Frappe Cloud API response.", ex);
            }
        }
        catch (HttpRequestException ex)
        {
            throw new FrappeCloudException("HTTP request failed when listing Frappe sites.", ex);
        }
    }

    private async Task<FrappeCloudSite> ProcessSiteResponse(
        HttpResponseMessage response,
        string operation,
        CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new FrappeCloudException($"Frappe Cloud API error during {operation}: {response.StatusCode}")
            {
                StatusCode = (int)response.StatusCode,
                ResponseContent = content,
            };
        }

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
        try
        {
            var apiResponse = JsonSerializer.Deserialize<FrappeApiSiteResponse>(responseContent);

            if (apiResponse?.Message is null)
            {
                throw new FrappeCloudException($"Unexpected response format from Frappe Cloud API during {operation}.");
            }

            var site = apiResponse.Message;
            return new FrappeCloudSite(
                Name: site.Name,
                Status: site.Status,
                Domain: site.Domain,
                CreatedAt: site.Creation,
                ModifiedAt: site.Modified);
        }
        catch (JsonException ex)
        {
            throw new FrappeCloudException(
                $"Invalid JSON format in Frappe Cloud API response during {operation}.", ex);
        }
    }

    private HttpRequestMessage CreateAuthenticatedRequest(HttpMethod method, string url, string? content)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new BasicAuthenticationHeaderValue(_apiKey, _apiSecret);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        if (content is not null)
        {
            request.Content = new StringContent(content, Encoding.UTF8, "application/json");
        }

        return request;
    }

    private void EnsureInitialized()
    {
        if (_apiKey is null || _apiSecret is null)
        {
            throw new FrappeCloudException(
                "Frappe Cloud client is not initialized. Call InitializeAsync with the secret ARN first.");
        }
    }

    /// <summary>
    /// Creates an integration user on a Frappe site for programmatic access.
    /// </summary>
    public async Task<FrappeIntegrationUser> CreateIntegrationUserAsync(
        string siteUrl,
        FrappeIntegrationUserRequest credentials,
        CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        // Normalize site URL and construct API endpoint
        var normalizedUrl = siteUrl.TrimEnd('/');
        var url = $"{normalizedUrl}/api/resource/User";

        // Prepare user creation payload
        var payload = new
        {
            email = credentials.Email,
            first_name = credentials.FirstName,
            last_name = credentials.LastName,
            user_type = "System User",
            roles = new[] { new { role = "System Manager" } }
        };

        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new BasicAuthenticationHeaderValue(_apiKey, _apiSecret);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("X-Frappe-CSRF-Token", "");
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json");

        try
        {
            var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new FrappeCloudException(
                    $"Frappe Cloud API error when creating integration user: {response.StatusCode}")
                {
                    StatusCode = (int)response.StatusCode,
                    ResponseContent = content,
                };
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            try
            {
                var apiResponse = JsonSerializer.Deserialize<FrappeApiUserResponse>(responseContent);

                if (apiResponse?.Data is null)
                {
                    throw new FrappeCloudException(
                        "Unexpected response format from Frappe Cloud API when creating integration user.");
                }

                // Retrieve the generated API key and secret
                var user = apiResponse.Data;
                if (string.IsNullOrWhiteSpace(user.ApiKey) || string.IsNullOrWhiteSpace(user.ApiSecret))
                {
                    throw new FrappeCloudException(
                        "Frappe Cloud API did not return API key and secret for the created user.");
                }

                _logger.LogInformation("Successfully created integration user {Email} on site {SiteUrl}",
                    credentials.Email, normalizedUrl);

                return new FrappeIntegrationUser(user.Email, user.ApiKey, user.ApiSecret);
            }
            catch (JsonException ex)
            {
                throw new FrappeCloudException(
                    "Invalid JSON format in Frappe Cloud API response when creating integration user.", ex);
            }
        }
        catch (HttpRequestException ex)
        {
            throw new FrappeCloudException(
                $"HTTP request failed when creating integration user on site '{normalizedUrl}'.", ex);
        }
    }

    private sealed record FrappeCloudCredentials(
        [property: JsonPropertyName("apiKey")] string? ApiKey,
        [property: JsonPropertyName("apiSecret")] string? ApiSecret);

    private sealed record FrappeCloudSiteDto(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("status")] string? Status,
        [property: JsonPropertyName("domain")] string? Domain,
        [property: JsonPropertyName("creation")] DateTime Creation,
        [property: JsonPropertyName("modified")] DateTime? Modified);

    private sealed record FrappeApiSiteResponse(
        [property: JsonPropertyName("message")] FrappeCloudSiteDto? Message);

    private sealed record FrappeApiListResponse(
        [property: JsonPropertyName("message")] List<FrappeCloudSiteDto>? Message);

    private sealed record FrappeCloudUserDto(
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("api_key")] string? ApiKey,
        [property: JsonPropertyName("api_secret")] string? ApiSecret);

    private sealed record FrappeApiUserResponse(
        [property: JsonPropertyName("data")] FrappeCloudUserDto? Data);
}

/// <summary>
/// Custom BasicAuthenticationHeaderValue for Frappe Cloud API authentication.
/// Frappe Cloud uses Basic authentication with apiKey as username and apiSecret as password.
/// </summary>
internal sealed class BasicAuthenticationHeaderValue : AuthenticationHeaderValue
{
    public BasicAuthenticationHeaderValue(string? apiKey, string? apiSecret)
        : base("Basic", EncodeCredentials(apiKey, apiSecret))
    {
    }

    private static string EncodeCredentials(string? apiKey, string? apiSecret)
    {
        var credentials = $"{apiKey}:{apiSecret}";
        var credentialsBytes = Encoding.UTF8.GetBytes(credentials);
        return Convert.ToBase64String(credentialsBytes);
    }
}
