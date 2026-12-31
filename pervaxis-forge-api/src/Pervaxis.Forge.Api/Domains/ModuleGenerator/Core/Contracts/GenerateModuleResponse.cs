// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

/// <summary>
/// Response after successful module generation.
/// Contains ZIP file bytes (BFF + UI combined) and metadata.
/// </summary>
public record GenerateModuleResponse
{
    /// <summary>
    /// ZIP file content (BFF + UI combined, with manifest).
    /// Format:
    ///   module-{moduleName}.zip
    ///   â”œâ”€â”€ MANIFEST.json (audit trail, generated timestamp)
    ///   â”œâ”€â”€ README.md (merge instructions)
    ///   â”œâ”€â”€ bff/domains/{moduleName}/ (21 C# files)
    ///   â””â”€â”€ ui/domains/{moduleName}/ (20 Angular files)
    /// </summary>
    public required byte[] ZipContent { get; init; }

    /// <summary>
    /// ZIP file name (e.g., "module-invoices.zip").
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// Total files generated (21 BFF + 20 UI = 41 files minimum).
    /// </summary>
    public int TotalFilesGenerated { get; init; }

    /// <summary>
    /// ISO 8601 timestamp when generation completed.
    /// </summary>
    public DateTime GeneratedAt { get; init; }

    /// <summary>
    /// Module name passed in request (for reference).
    /// </summary>
    public required string ModuleName { get; init; }

    /// <summary>
    /// API contract (endpoints, DTOs, pagination, error codes).
    /// Used by UI generator to match BFF contract exactly.
    /// </summary>
    public required ApiContract Contract { get; init; }
}
