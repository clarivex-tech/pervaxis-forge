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

/// <summary>Press Infra onboarding states for a vertical and environment.</summary>
public static class PressInfraStatus
{
    /// <summary>The Press Infra values a print needs were found.</summary>
    public const string Onboarded = "Onboarded";

    /// <summary>The account is reachable but Press Infra has not been deployed for this environment.</summary>
    public const string NotOnboarded = "NotOnboarded";

    /// <summary>The vertical has no AWS account and role, or its slug cannot be used as a Press Infra domain.</summary>
    public const string NotConfigured = "NotConfigured";

    /// <summary>The vertical's role could not be assumed, or SSM could not be read.</summary>
    public const string Unreachable = "Unreachable";
}

/// <summary>Press Infra resources found for a vertical (the Press Infra domain) and environment.</summary>
public sealed record PressInfraStatusResponse
{
    public required string Domain { get; init; }
    public required string Environment { get; init; }
    public string? AccountId { get; init; }
    public string? Region { get; init; }

    /// <summary>One of the <see cref="PressInfraStatus"/> values.</summary>
    public required string Status { get; init; }

    /// <summary>Why the status is not <see cref="PressInfraStatus.Onboarded"/>, in plain words.</summary>
    public string? Message { get; init; }

    /// <summary>Published values under <c>/pervaxis/&lt;domain&gt;/&lt;environment&gt;/</c>. IDs and names only, never secrets.</summary>
    public IReadOnlyList<PressInfraParameter> Parameters { get; init; } = [];

    /// <summary>The chat usage table, from <c>/pervaxis/&lt;domain&gt;/&lt;environment&gt;/chat/usage-table</c>.</summary>
    public string? UsageTableName { get; init; }

    /// <summary>The Press Infra deploy command for this vertical and environment, with placeholders for local values.</summary>
    public string? DeployCommand { get; init; }
}

public sealed record PressInfraParameter(string Name, string Value);
