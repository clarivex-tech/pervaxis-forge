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

/// <summary>
/// Client for interacting with the Frappe Cloud REST API.
/// Handles authentication, site creation, and other Frappe Cloud operations.
/// </summary>
public interface IFrappeCloudClient
{
    /// <summary>
    /// Creates a new Frappe site in Frappe Cloud.
    /// </summary>
    /// <param name="siteName">The name of the site to create (e.g., "example").</param>
    /// <param name="product">The Frappe Cloud product tier (e.g., "Frappe Cloud").</param>
    /// <param name="language">The language/region code (e.g., "en", "es", "fr").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created site information.</returns>
    /// <exception cref="FrappeCloudException">Thrown when the API call fails.</exception>
    Task<FrappeCloudSite> CreateSiteAsync(
        string siteName,
        string product = "Frappe Cloud",
        string language = "en",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the status of a Frappe site.
    /// </summary>
    /// <param name="siteName">The name of the site.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The site information.</returns>
    /// <exception cref="FrappeCloudException">Thrown when the API call fails.</exception>
    Task<FrappeCloudSite> GetSiteAsync(string siteName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists all sites owned by the authenticated account.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of site information.</returns>
    /// <exception cref="FrappeCloudException">Thrown when the API call fails.</exception>
    Task<List<FrappeCloudSite>> ListSitesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an integration user on a Frappe site for programmatic access.
    /// </summary>
    /// <param name="siteUrl">The full URL of the Frappe site (e.g., "https://example.frappe.cloud").</param>
    /// <param name="credentials">The user credentials to create.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created user with API key and secret.</returns>
    /// <exception cref="FrappeCloudException">Thrown when the API call fails.</exception>
    Task<FrappeIntegrationUser> CreateIntegrationUserAsync(
        string siteUrl,
        FrappeIntegrationUserRequest credentials,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a Frappe Cloud site returned by the API.
/// </summary>
public sealed record FrappeCloudSite(
    string Name,
    string? Status,
    string? Domain,
    DateTime CreatedAt,
    DateTime? ModifiedAt);

/// <summary>
/// Exception thrown when Frappe Cloud API operations fail.
/// </summary>
public sealed class FrappeCloudException : Exception
{
    public FrappeCloudException(string message) : base(message) { }
    public FrappeCloudException(string message, Exception innerException) : base(message, innerException) { }

    public int? StatusCode { get; init; }
    public string? ResponseContent { get; init; }
}

/// <summary>
/// Request to create an integration user on a Frappe site.
/// </summary>
public sealed record FrappeIntegrationUserRequest(
    string Email,
    string FirstName,
    string LastName);

/// <summary>
/// Response from creating an integration user, containing API credentials.
/// </summary>
public sealed record FrappeIntegrationUser(
    string Email,
    string ApiKey,
    string ApiSecret);
