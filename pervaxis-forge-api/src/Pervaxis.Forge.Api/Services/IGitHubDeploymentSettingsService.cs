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

public interface IGitHubDeploymentSettingsService
{
    /// <summary>
    /// Sets the print repository's deployment settings. With <paramref name="deployFromMain"/> it also confirms
    /// deploy-from-main (<c>DEPLOY_FROM_MAIN=true</c>), so merges to main deploy without a manual setting.
    /// </summary>
    Task ConfigureAsync(string repository, string environment, string accountId, string region, bool deployFromMain, CancellationToken ct = default);

    /// <summary>Sets <c>DEPLOY_FROM_MAIN=true</c> on an existing print repository (creates or updates the variable).</summary>
    /// <exception cref="PrintRepositoryException">GitHub refused.</exception>
    Task EnableDeployFromMainAsync(string repository, CancellationToken ct = default);
}
