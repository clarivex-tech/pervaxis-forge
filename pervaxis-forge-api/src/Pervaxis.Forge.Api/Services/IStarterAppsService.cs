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
using Pervaxis.Forge.Api.Models.Responses;
namespace Pervaxis.Forge.Api.Services;
public interface IStarterAppsService
{
    /// <summary>
    /// Where Launch Starter Apps stands for a vertical (issue #409). Read-only: every step is derived from what
    /// already exists, so it is the same in any browser and after any failure. Null when the vertical does not exist.
    /// </summary>
    Task<StarterAppsStatusResponse?> GetStatusAsync(string verticalSlug, CancellationToken ct = default);
}
