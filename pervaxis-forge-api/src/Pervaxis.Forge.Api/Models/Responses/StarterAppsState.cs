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
/// <summary>States of a Launch Starter Apps step and of the whole flow (issue #409).</summary>
public static class StarterAppsState
{
    public const string NotStarted = "notStarted";
    public const string InProgress = "inProgress";
    public const string Done = "done";
    /// <summary>The step ran and failed; Try again can repeat it.</summary>
    public const string Failed = "failed";
    /// <summary>The step needs a person first (data at risk, or a repository Forge did not create).</summary>
    public const string Blocked = "blocked";
}
