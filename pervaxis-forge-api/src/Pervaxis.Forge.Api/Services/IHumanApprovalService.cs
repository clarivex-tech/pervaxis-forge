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

using Pervaxis.Forge.Api.Data.Entities;

namespace Pervaxis.Forge.Api.Services;

public interface IHumanApprovalService
{
    /// <summary>
    /// Returns <c>true</c> when an active (non-expired, non-revoked) approval exists for
    /// <paramref name="agentId"/> to perform <paramref name="action"/> on
    /// <paramref name="targetSlug"/> (or on any vertical when <paramref name="targetSlug"/>
    /// is <c>null</c>).
    /// </summary>
    Task<bool> HasActiveApprovalAsync(
        string agentId,
        string action,
        string? targetSlug,
        CancellationToken cancellationToken = default);

    /// <summary>Records a new human approval and returns the stored entity.</summary>
    Task<HumanApproval> RecordAsync(
        string agentId,
        string action,
        string? targetSlug,
        string approvedBy,
        DateTime? expiresAt = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns all approvals, newest first.</summary>
    Task<IReadOnlyList<HumanApproval>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes an approval by ID.
    /// Returns <c>true</c> if found, <c>false</c> if not found.
    /// </summary>
    Task<bool> RevokeAsync(Guid id, CancellationToken cancellationToken = default);
}
