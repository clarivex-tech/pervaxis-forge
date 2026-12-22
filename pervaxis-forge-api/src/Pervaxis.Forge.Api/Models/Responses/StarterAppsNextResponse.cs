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
/// <summary>What <c>POST .../starter-apps/next</c> did, and the status afterwards (issue #410).</summary>
public sealed record StarterAppsNextResponse
{
    /// <summary>One of the <see cref="StarterAppsAction"/> values.</summary>
    public required string Action { get; init; }
    /// <summary>The step the action concerns, or null when the flow is complete.</summary>
    public string? StepKey { get; init; }
    public string? Message { get; init; }
    /// <summary>Link for the user, for example the Press Infra run or the Press Infra screen.</summary>
    public string? Url { get; init; }
    public required StarterAppsStatusResponse Status { get; init; }
}
