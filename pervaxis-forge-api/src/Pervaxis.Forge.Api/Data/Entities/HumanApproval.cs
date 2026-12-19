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

namespace Pervaxis.Forge.Api.Data.Entities;

/// <summary>
/// A human operator's pre-recorded approval for a specific agent to perform a gated action.
/// Stored in <c>human_approvals</c>. Required before any gated action executes when the
/// caller is a per-agent credential (ForgeAdmin shared-key callers bypass the gate).
/// </summary>
public class HumanApproval
{
    public Guid Id { get; set; }

    /// <summary>The agent credential's AgentId that this approval is scoped to.</summary>
    public required string AgentId { get; set; }

    /// <summary>The gated action type. Vocabulary enforced by <see cref="ForgeGatedActions"/>.</summary>
    public required string Action { get; set; }

    /// <summary>
    /// Optional vertical slug this approval is restricted to.
    /// <c>null</c> means the approval covers all verticals for the action.
    /// </summary>
    public string? TargetSlug { get; set; }

    /// <summary>Display name of the human operator who recorded this approval.</summary>
    public required string ApprovedBy { get; set; }

    public DateTime ApprovedAt { get; set; }

    /// <summary>When set, the approval stops being active after this instant (UTC).</summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>When set, the approval has been explicitly revoked.</summary>
    public DateTime? RevokedAt { get; set; }

    public bool IsActive(DateTime utcNow) =>
        !RevokedAt.HasValue && (!ExpiresAt.HasValue || ExpiresAt.Value > utcNow);
}
