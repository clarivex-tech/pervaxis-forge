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
namespace Pervaxis.Forge.Api.Models.Responses;
/// <summary>Where Launch Starter Apps stands for a vertical, derived from what already exists (issue #409).</summary>
public sealed record StarterAppsStatusResponse
{
    public required string VerticalSlug { get; init; }
    public required string Environment { get; init; }
    /// <summary>The whole flow: <c>blocked</c> or <c>failed</c> when a step is, <c>done</c> when all are, otherwise <c>inProgress</c> or <c>notStarted</c>.</summary>
    public required string State { get; init; }
    public required IReadOnlyList<StarterAppsStep> Steps { get; init; }
    public string? UiUrl { get; init; }
    public string? BffUrl { get; init; }
}
