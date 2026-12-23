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
/// Service for securely storing and retrieving Frappe site credentials in AWS Secrets Manager.
/// </summary>
public interface IFrappeSecretService
{
    /// <summary>
    /// Stores Frappe site credentials securely in Secrets Manager.
    /// Secret naming pattern: {workspace}/vertical/{verticalId}/frappe
    /// </summary>
    /// <param name="verticalId">The vertical ID</param>
    /// <param name="siteUrl">The Frappe site URL</param>
    /// <param name="apiKey">The Frappe API key</param>
    /// <param name="apiSecret">The Frappe API secret</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>The secret ARN</returns>
    Task<string> StoreAsync(
        string verticalId,
        string siteUrl,
        string apiKey,
        string apiSecret,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves and deserializes Frappe site credentials from Secrets Manager.
    /// </summary>
    /// <param name="verticalId">The vertical ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>A tuple of (siteUrl, apiKey, apiSecret), or null if secret does not exist</returns>
    Task<(string SiteUrl, string ApiKey, string ApiSecret)?> RetrieveAsync(
        string verticalId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates that a Frappe secret exists and is valid for the given vertical.
    /// </summary>
    /// <param name="verticalId">The vertical ID</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if the secret exists and is valid; false otherwise</returns>
    Task<bool> ValidateAsync(
        string verticalId,
        CancellationToken cancellationToken = default);
}
