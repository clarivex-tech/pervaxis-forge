// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

/// <summary>
/// Request to generate a new module (BFF + UI combined generation).
/// Sent from Launchpad after developer submits module form.
/// </summary>
public record GenerateModuleRequest
{
    /// <summary>
    /// Module name (singular, PascalCase). Used for class/component naming.
    /// Example: "Invoice", "Customer", "WorkspaceTask"
    /// </summary>
    public required string ModuleName { get; init; }

    /// <summary>
    /// Vertical identifier (e.g., "fiat-punto", "fit-vertical").
    /// Used to locate correct repo paths and BFF/UI target folders.
    /// </summary>
    public required string Vertical { get; init; }

    /// <summary>
    /// Module entity fields (definitions for entity properties).
    /// Minimum 1 field. Excludes ID/timestamps (auto-generated).
    /// </summary>
    public required IEnumerable<ModuleField> Fields { get; init; }

    /// <summary>
    /// Optional: Module description (included in README and config).
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Optional: Default pagination size (default: 20, max: 100).
    /// </summary>
    public int PageSize { get; init; } = 20;

    /// <summary>
    /// Whether to include status enum field (Active/Inactive/Pending).
    /// If true, adds 'status' field automatically.
    /// </summary>
    public bool IncludeStatus { get; init; } = true;

    /// <summary>
    /// Optional: Custom API version prefix (default: "v1").
    /// Results in /api/v1/{modulePlural} endpoints.
    /// </summary>
    public string ApiVersion { get; init; } = "v1";
}
