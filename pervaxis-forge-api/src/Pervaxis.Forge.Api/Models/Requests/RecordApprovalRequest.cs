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

namespace Pervaxis.Forge.Api.Models.Requests;

public record RecordApprovalRequest
{
    /// <summary>The agent credential's AgentId to approve.</summary>
    public required string AgentId { get; init; }

    /// <summary>Gated action identifier. Must be one of <c>deploy</c> or <c>unenroll</c>.</summary>
    public required string Action { get; init; }

    /// <summary>Restricts approval to a specific vertical slug. <c>null</c> covers all verticals.</summary>
    public string? TargetSlug { get; init; }

    /// <summary>Display name of the human operator recording this approval.</summary>
    public required string ApprovedBy { get; init; }

    /// <summary>When set, the approval expires at this UTC instant.</summary>
    public DateTime? ExpiresAt { get; init; }
}
