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

/// <summary>Outcome for one print (BFF or UI) produced by the Quick Start action.</summary>
public sealed record QuickStartPrintResult
{
    public required string ServiceName { get; init; }
    public required string RepositoryUrl { get; init; }
    public required string DefaultBranch { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = [];
    /// <summary>True when the service was already in the database and no new generation occurred.</summary>
    public bool WasAlreadyGenerated { get; init; }
}

/// <summary>
/// Result of <c>POST /api/v1/verticals/{slug}/quick-start</c>. Contains one entry per generated print.
/// Any entry with <see cref="QuickStartPrintResult.WasAlreadyGenerated"/> = true was not re-created.
/// </summary>
public sealed record QuickStartResult
{
    public required string VerticalSlug { get; init; }
    public required QuickStartPrintResult Bff { get; init; }
    public required QuickStartPrintResult Ui { get; init; }
    public required DateTimeOffset GeneratedAt { get; init; }
}
