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

namespace Pervaxis.Forge.Engine.Capabilities;

public static class RestPrintCapabilities
{
    public const string WorkspaceTaskOwnership = "per-user-private";
    public const string AdminOnlyPolicy = "AdminOnly";
    public const string AdminGroup = "Admin";
    public const string PlatformAdminPolicy = "PlatformAdmin";
    public const string PlatformAdminGroup = "PlatformAdmin";

    public static IReadOnlyList<PolicyGroup> DefaultGroups { get; } = Array.AsReadOnly<PolicyGroup>(
    [
        new PolicyGroup(AdminOnlyPolicy, AdminGroup),
        new PolicyGroup(PlatformAdminPolicy, PlatformAdminGroup)
    ]);

    public sealed record PolicyGroup(string Policy, string Group);
}
