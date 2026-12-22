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
/// <summary>What one Launch Starter Apps call did (issue #410).</summary>
public static class StarterAppsAction
{
    /// <summary>A Press Infra preview (plan) was started.</summary>
    public const string StartedPlan = "startedPlan";
    /// <summary>A Press Infra deploy was started after a preview with no data at risk.</summary>
    public const string StartedDeploy = "startedDeploy";
    /// <summary>A starter print was generated and pushed to a new repository.</summary>
    public const string Generated = "generated";
    /// <summary>A starter print's deploy workflow was started (it had not deployed yet).</summary>
    public const string StartedDeployment = "startedDeployment";
    /// <summary>A step is running (Press Infra or a deployment); nothing new was started.</summary>
    public const string Waiting = "waiting";
    /// <summary>A step needs a person (data at risk, or a repository Forge did not create); nothing was started.</summary>
    public const string Blocked = "blocked";
    /// <summary>The step could not be started or failed; Try again repeats it.</summary>
    public const string Failed = "failed";
    /// <summary>Every step is done.</summary>
    public const string Complete = "complete";
}
