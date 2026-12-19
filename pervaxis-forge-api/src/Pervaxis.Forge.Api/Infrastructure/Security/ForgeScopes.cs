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

namespace Pervaxis.Forge.Api.Infrastructure.Security;

/// <summary>
/// The authoritative scope vocabulary for per-agent Forge credentials.
/// Each constant is the string stored in <c>AgentCredential.Scopes</c> and emitted as a
/// <c>forge:scope</c> claim by <c>ForgeApiKeyAuthenticationHandler</c>.
/// The shared admin key (forge-admin role) bypasses all scope checks.
/// </summary>
public static class ForgeScopes
{
    /// <summary>
    /// Read-only access: list and get verticals, capabilities, audit logs, GitHub settings,
    /// Press Infra status and run results, generated services list, manifest validation preview.
    /// </summary>
    public const string Read = "read";

    /// <summary>
    /// Generate service ZIPs for local download (batch or single /zip endpoint).
    /// Does not push to GitHub. Also covers regenerating a service from its stored manifest.
    /// </summary>
    public const string Generate = "generate";

    /// <summary>
    /// Generate a service and push the result to a GitHub print repository.
    /// Gates the main generate endpoint (which can optionally push) and quick-start
    /// (which always pushes both BFF and UI prints).
    /// </summary>
    public const string Push = "push";

    /// <summary>
    /// Trigger Press Infra deploy (or plan) runs in GitHub Actions for a vertical's AWS account.
    /// </summary>
    public const string Deploy = "deploy";

    /// <summary>
    /// Manage the Forge system: enroll, update or unenroll verticals.
    /// Credential management (create/revoke) always requires the forge-admin role (shared key only).
    /// </summary>
    public const string Admin = "admin";

    /// <summary>All valid scope strings. Used to validate credential creation requests.</summary>
    public static readonly IReadOnlySet<string> All =
        new HashSet<string>(StringComparer.Ordinal) { Read, Generate, Push, Deploy, Admin };
}
