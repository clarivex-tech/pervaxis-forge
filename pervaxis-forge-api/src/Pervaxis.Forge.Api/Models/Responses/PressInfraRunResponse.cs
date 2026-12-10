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

/// <summary>A Press Infra run that was just started.</summary>
public sealed record PressInfraRunStartedResponse
{
    /// <summary>The GitHub Actions run ID. Use it to read the run status.</summary>
    public required long RunId { get; init; }
    public required string RequestId { get; init; }
    public required string Mode { get; init; }
    public required string Environment { get; init; }
    /// <summary>Link to the run on GitHub.</summary>
    public required string RunUrl { get; init; }
}

/// <summary>States of a Press Infra run, as reported by GitHub Actions.</summary>
public static class PressInfraRunState
{
    public const string Queued = "queued";
    public const string InProgress = "in_progress";
    public const string Completed = "completed";
}

/// <summary>A Press Infra run and, once it has finished, its result.</summary>
public sealed record PressInfraRunResponse
{
    public required long RunId { get; init; }
    public string? RequestId { get; init; }
    public required string Mode { get; init; }
    public required string Environment { get; init; }
    /// <summary>One of the <see cref="PressInfraRunState"/> values.</summary>
    public required string State { get; init; }
    /// <summary>GitHub's conclusion once completed, for example <c>success</c>, <c>failure</c> or <c>cancelled</c>.</summary>
    public string? Conclusion { get; init; }
    public required string RunUrl { get; init; }
    /// <summary>The run's <c>result.json</c>, once the run has completed and uploaded it.</summary>
    public PressInfraRunResult? Result { get; init; }
}

/// <summary>The <c>result.json</c> written by the press-infra-deploy workflow.</summary>
public sealed record PressInfraRunResult
{
    /// <summary><c>planned</c>, <c>deployed</c>, <c>no-changes</c>, <c>blocked</c> or <c>failed</c>.</summary>
    public required string Status { get; init; }
    /// <summary>The step that failed: <c>inputs</c>, <c>test</c>, <c>account</c>, <c>plan</c> or <c>deploy</c>.</summary>
    public string? FailedStage { get; init; }
    /// <summary>One line with counts only, for example "2 to add, 0 to modify, 0 to replace, 0 to remove; no data at risk."</summary>
    public string? Summary { get; init; }
    public PressInfraPlan? Plan { get; init; }
    /// <summary>Names of the parameters published under <c>/pervaxis/&lt;domain&gt;/&lt;environment&gt;/</c> after a deploy.</summary>
    public IReadOnlyList<string> Parameters { get; init; } = [];
}

public sealed record PressInfraPlan
{
    public bool HasChanges { get; init; }
    /// <summary>A data resource would be replaced or removed. Deploying then needs <c>REPLACE &lt;domain&gt;-&lt;environment&gt;</c>.</summary>
    public bool DataRisk { get; init; }
    public IReadOnlyList<PressInfraPlanResource> Resources { get; init; } = [];
    public PressInfraPlanSummary Summary { get; init; } = new();
}

public sealed record PressInfraPlanResource
{
    /// <summary><c>add</c>, <c>modify</c> or <c>remove</c>.</summary>
    public required string Change { get; init; }
    public required string Type { get; init; }
    public required string LogicalId { get; init; }
    public bool Replacement { get; init; }
    public bool DataResource { get; init; }
}

public sealed record PressInfraPlanSummary
{
    public int Add { get; init; }
    public int Modify { get; init; }
    public int Remove { get; init; }
    public int Replace { get; init; }
}
