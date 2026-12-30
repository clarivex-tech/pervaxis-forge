// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

namespace Perpaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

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
    ///   ├── MANIFEST.json (audit trail, generated timestamp)
    ///   ├── README.md (merge instructions)
    ///   ├── bff/domains/{moduleName}/ (21 C# files)
    ///   └── ui/domains/{moduleName}/ (20 Angular files)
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

/// <summary>
/// API contract describing BFF module endpoints and data shapes.
/// Generated during BFF generation, consumed by UI generator.
/// Ensures API/UI alignment.
/// </summary>
public record ApiContract
{
    /// <summary>
    /// Module name.
    /// </summary>
    public required string Module { get; init; }

    /// <summary>
    /// Contract version.
    /// </summary>
    public required string Version { get; init; }

    /// <summary>
    /// REST API endpoints (GET, POST, PUT, DELETE).
    /// </summary>
    public required IEnumerable<ApiEndpoint> Endpoints { get; init; }

    /// <summary>
    /// DTO definitions (request/response shapes).
    /// </summary>
    public required Dictionary<string, DtoDefinition> Dtos { get; init; }

    /// <summary>
    /// Pagination configuration.
    /// </summary>
    public required PaginationConfig Pagination { get; init; }

    /// <summary>
    /// HTTP error codes and meanings.
    /// </summary>
    public required Dictionary<string, string> Errors { get; init; }
}

/// <summary>
/// REST API endpoint definition.
/// </summary>
public record ApiEndpoint
{
    public required string Path { get; init; }
    public required string Method { get; init; }
    public string[]? QueryParameters { get; init; }
    public ApiResponse? Response { get; init; }
    public int[]? ErrorCodes { get; init; }
}

/// <summary>
/// API endpoint response definition.
/// </summary>
public record ApiResponse
{
    public required string Type { get; init; }
    public required Dictionary<string, string> Shape { get; init; }
}

/// <summary>
/// DTO (Data Transfer Object) definition.
/// </summary>
public record DtoDefinition
{
    public required Dictionary<string, DtoProperty> Properties { get; init; }
}

/// <summary>
/// Individual DTO property.
/// </summary>
public record DtoProperty
{
    public required string Type { get; init; }
    public bool Required { get; init; }
    public int? MaxLength { get; init; }
    public decimal? Min { get; init; }
    public decimal? Max { get; init; }
    public string[]? EnumValues { get; init; }
}

/// <summary>
/// Pagination configuration.
/// </summary>
public record PaginationConfig
{
    public required string PageParam { get; init; }
    public required string PageSizeParam { get; init; }
    public int DefaultPageSize { get; init; }
    public int MaxPageSize { get; init; }
    public required Dictionary<string, string> ResponseShape { get; init; }
}
