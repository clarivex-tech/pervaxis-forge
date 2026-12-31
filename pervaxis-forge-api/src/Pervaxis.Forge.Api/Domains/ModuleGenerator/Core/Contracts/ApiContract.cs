// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System.Collections.Generic;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;

/// <summary>
/// API contract for a generated module.
/// Defines the interface between BFF and UI layers.
/// </summary>
public sealed class ApiContract
{
    /// <summary>
    /// Module name.
    /// </summary>
    public required string Module { get; set; }

    /// <summary>
    /// Contract version.
    /// </summary>
    public required string Version { get; set; }

    /// <summary>
    /// List of API endpoints.
    /// </summary>
    public required IReadOnlyList<ApiEndpoint> Endpoints { get; set; }

    /// <summary>
    /// DTO definitions.
    /// </summary>
    public required Dictionary<string, DtoDefinition> Dtos { get; set; }

    /// <summary>
    /// Pagination configuration.
    /// </summary>
    public required Pagination Pagination { get; set; }

    /// <summary>
    /// Error codes and descriptions.
    /// </summary>
    public required Dictionary<string, string> Errors { get; set; }
}

/// <summary>
/// API endpoint definition.
/// </summary>
public sealed class ApiEndpoint
{
    /// <summary>
    /// Endpoint path.
    /// </summary>
    public required string Path { get; set; }

    /// <summary>
    /// HTTP method.
    /// </summary>
    public required string Method { get; set; }

    /// <summary>
    /// Query parameters.
    /// </summary>
    public IReadOnlyList<string>? QueryParameters { get; set; }

    /// <summary>
    /// Request schema.
    /// </summary>
    public Schema? Request { get; set; }

    /// <summary>
    /// Response schema.
    /// </summary>
    public Schema? Response { get; set; }

    /// <summary>
    /// Possible HTTP error codes.
    /// </summary>
    public IReadOnlyList<int>? ErrorCodes { get; set; }
}

/// <summary>
/// Schema for request/response body.
/// </summary>
public sealed class Schema
{
    /// <summary>
    /// Type name.
    /// </summary>
    public required string Type { get; set; }

    /// <summary>
    /// Shape of the schema.
    /// </summary>
    public required Dictionary<string, string> Shape { get; set; }
}

/// <summary>
/// DTO definition.
/// </summary>
public sealed class DtoDefinition
{
    /// <summary>
    /// Properties of the DTO.
    /// </summary>
    public required Dictionary<string, DtoProperty> Properties { get; set; }
}

/// <summary>
/// DTO property definition.
/// </summary>
public sealed class DtoProperty
{
    /// <summary>
    /// Property type.
    /// </summary>
    public required string Type { get; set; }

    /// <summary>
    /// Whether property is required.
    /// </summary>
    public bool Required { get; set; }

    /// <summary>
    /// Maximum length for string.
    /// </summary>
    public int? MaxLength { get; set; }

    /// <summary>
    /// Minimum value for number.
    /// </summary>
    public decimal? Min { get; set; }

    /// <summary>
    /// Maximum value for number.
    /// </summary>
    public decimal? Max { get; set; }

    /// <summary>
    /// Enum values.
    /// </summary>
    public IReadOnlyList<string>? EnumValues { get; set; }
}

/// <summary>
/// Pagination configuration.
/// </summary>
public sealed class Pagination
{
    /// <summary>
    /// Query parameter name for page.
    /// </summary>
    public required string PageParam { get; set; }

    /// <summary>
    /// Query parameter name for page size.
    /// </summary>
    public required string PageSizeParam { get; set; }

    /// <summary>
    /// Default page size.
    /// </summary>
    public int DefaultPageSize { get; set; } = 20;

    /// <summary>
    /// Maximum page size.
    /// </summary>
    public int MaxPageSize { get; set; } = 100;

    /// <summary>
    /// Response shape for paginated results.
    /// </summary>
    public required Dictionary<string, string> ResponseShape { get; set; }
}
