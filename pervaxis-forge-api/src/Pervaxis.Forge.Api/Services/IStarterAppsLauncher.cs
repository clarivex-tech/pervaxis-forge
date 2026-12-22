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
public interface IStarterAppsLauncher
{
    /// <summary>
    /// Starts the first Launch Starter Apps step that is not done, and nothing else (issue #410). Safe to repeat:
    /// a running step is waited for, a blocked step is never started, a done step is never redone, and prints only
    /// go to new repositories. Null when the vertical does not exist.
    /// </summary>
    Task<StarterAppsNextResponse?> RunNextAsync(string verticalSlug, string startedBy, CancellationToken ct = default);
}
