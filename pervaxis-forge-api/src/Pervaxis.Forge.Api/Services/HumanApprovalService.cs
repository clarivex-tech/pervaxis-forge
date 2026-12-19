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

using Microsoft.EntityFrameworkCore;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities;

namespace Pervaxis.Forge.Api.Services;

public sealed class HumanApprovalService(ForgeDbContext db) : IHumanApprovalService
{
    public async Task<bool> HasActiveApprovalAsync(
        string agentId,
        string action,
        string? targetSlug,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        return await db.HumanApprovals
            .AnyAsync(a =>
                a.AgentId == agentId &&
                a.Action == action &&
                a.RevokedAt == null &&
                (a.ExpiresAt == null || a.ExpiresAt > now) &&
                // Approval matches when it covers all verticals (TargetSlug == null)
                // or is specifically for the requested target.
                (a.TargetSlug == null || a.TargetSlug == targetSlug),
            cancellationToken);
    }

    public async Task<HumanApproval> RecordAsync(
        string agentId,
        string action,
        string? targetSlug,
        string approvedBy,
        DateTime? expiresAt = null,
        CancellationToken cancellationToken = default)
    {
        var approval = new HumanApproval
        {
            AgentId = agentId,
            Action = action,
            TargetSlug = targetSlug,
            ApprovedBy = approvedBy,
            ApprovedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt,
        };

        db.HumanApprovals.Add(approval);
        await db.SaveChangesAsync(cancellationToken);

        return approval;
    }

    public async Task<IReadOnlyList<HumanApproval>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.HumanApprovals
            .OrderByDescending(a => a.ApprovedAt)
            .ToListAsync(cancellationToken);

    public async Task<bool> RevokeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var approval = await db.HumanApprovals.FindAsync([id], cancellationToken);
        if (approval is null)
            return false;

        approval.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
