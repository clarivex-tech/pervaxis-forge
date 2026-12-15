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

public record GenerationResult
{
    public required string ServiceName { get; init; }
    public required string VerticalSlug { get; init; }
    public string? GitHubRepoUrl { get; init; }
    /// <summary>The branch developers clone (<c>develop</c>), when the print was pushed.</summary>
    public string? DefaultBranch { get; init; }
    /// <summary>Things that did not block the generation, for example branch protection not available on the plan.</summary>
    public IReadOnlyList<string> Warnings { get; init; } = [];
    public bool InfrastructureDeployed { get; init; }
    public IReadOnlyList<string> DeployedResources { get; init; } = [];
    public IReadOnlyList<GenerationArtifactResponse> Artifacts { get; init; } = [];
    public required DateTimeOffset GeneratedAt { get; init; }
}
