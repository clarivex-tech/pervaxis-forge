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
/// <summary>One Launch Starter Apps step (issue #409).</summary>
public sealed record StarterAppsStep
{
    /// <summary>Stable key: <c>infrastructure</c>, <c>print:&lt;key&gt;</c> or <c>deployment:&lt;key&gt;</c>.</summary>
    public required string Key { get; init; }
    /// <summary><c>infrastructure</c>, <c>print</c> or <c>deployment</c>.</summary>
    public required string Kind { get; init; }
    public required string Title { get; init; }
    /// <summary>One of the <see cref="StarterAppsState"/> values.</summary>
    public required string State { get; init; }
    public string? Message { get; init; }
    public IReadOnlyList<StarterAppsLink> Links { get; init; } = [];
}
