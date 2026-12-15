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
namespace Pervaxis.Forge.Api.Models.Configuration;

/// <summary>
/// Where Forge puts print repositories (docs/FORGE_GITHUB_STUDIO_SPEC.md). One organization and one Forge-owned token
/// for every vertical; verticals do not provide their own.
/// </summary>
public sealed class ForgeGitHubOptions
{
    public const string SectionName = "Forge:GitHub";

    /// <summary>The organization that holds every print repository (G1).</summary>
    public string Organization { get; set; } = "clarivex-studio";

    /// <summary>The token itself, for local runs only (user secrets). Never put it in appsettings files.</summary>
    public string? Token { get; set; }

    /// <summary>Secrets Manager secret ID or ARN holding the token, used when <see cref="Token"/> is empty.</summary>
    public string? TokenSecretId { get; set; }

    /// <summary>The first commit is pushed here.</summary>
    public string MainBranch { get; set; } = "main";

    /// <summary>Created from the first commit and made the default branch (G4).</summary>
    public string DefaultBranch { get; set; } = "develop";

    /// <summary>Commit author for the first commit.</summary>
    public string CommitAuthorName { get; set; } = "Pervaxis Forge";

    public string CommitAuthorEmail { get; set; } = "forge@clarivex.tech";
}
