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
/// Action identifiers for approval-gated operations.
/// Per-agent credentials must have a recorded <c>HumanApproval</c> for the matching action
/// before the gated endpoint proceeds. ForgeAdmin (shared key) bypasses this gate.
/// </summary>
public static class ForgeGatedActions
{
    /// <summary>Live AWS CDK deploy triggered via Press Infra (mode = "deploy", not "plan").</summary>
    public const string Deploy = "deploy";

    /// <summary>Soft-deletion (unenrollment) of a vertical.</summary>
    public const string Unenroll = "unenroll";
    /// <summary>Creating a vertical's AWS account in the Organization (issue #394).</summary>
    public const string CreateAccount = "create-account";

    /// <summary>All gated action identifiers.</summary>
    public static readonly IReadOnlySet<string> All =
        new HashSet<string>(StringComparer.Ordinal) { Deploy, Unenroll, CreateAccount };
}
