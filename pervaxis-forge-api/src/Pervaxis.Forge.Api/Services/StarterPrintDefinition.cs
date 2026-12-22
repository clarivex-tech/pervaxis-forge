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
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Models.Requests;
namespace Pervaxis.Forge.Api.Services;
/// <summary>One print in the starter set (issue #408).</summary>
/// <param name="Key">Stable step key, for example <c>bff</c>.</param>
/// <param name="Title">What the user sees, for example <c>BFF (REST API)</c>.</param>
/// <param name="ServiceType">The Engine service type, for example <c>RestApi</c>.</param>
/// <param name="BuildRequest">
/// The request for the standard generation path (the same one the Generate Services wizard sends), for a vertical.
/// </param>
public sealed record StarterPrintDefinition(
    string Key,
    string Title,
    string ServiceType,
    Func<Vertical, GenerationRequest> BuildRequest)
{
    /// <summary>The repository the print is pushed to: <c>&lt;vertical&gt;-bff</c>, <c>-ui</c>, ...</summary>
    public string RepositoryName(string verticalSlug) => PrintRepositoryService.DefaultName(verticalSlug, ServiceType);
}
