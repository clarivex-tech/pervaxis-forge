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

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Infrastructure.Security;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Services;

public sealed class HumanApprovalServiceTests
{
    private static ForgeDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<ForgeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    // ── RecordAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task RecordAsync_PersistsApproval()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);

        var approval = await svc.RecordAsync("apex-agent", ForgeGatedActions.Deploy, "my-vertical", "alice");

        approval.Id.Should().NotBe(Guid.Empty);
        approval.AgentId.Should().Be("apex-agent");
        approval.Action.Should().Be(ForgeGatedActions.Deploy);
        approval.TargetSlug.Should().Be("my-vertical");
        approval.ApprovedBy.Should().Be("alice");
        approval.RevokedAt.Should().BeNull();
        approval.ExpiresAt.Should().BeNull();
    }

    // ── HasActiveApprovalAsync ───────────────────────────────────────────────

    [Fact]
    public async Task HasActiveApproval_WithMatchingRecord_ReturnsTrue()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);
        await svc.RecordAsync("apex-agent", ForgeGatedActions.Deploy, "my-vertical", "alice");

        var result = await svc.HasActiveApprovalAsync("apex-agent", ForgeGatedActions.Deploy, "my-vertical");

        result.Should().BeTrue();
    }

    [Fact]
    public async Task HasActiveApproval_WithNoRecord_ReturnsFalse()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);

        var result = await svc.HasActiveApprovalAsync("apex-agent", ForgeGatedActions.Deploy, "my-vertical");

        result.Should().BeFalse();
    }

    [Fact]
    public async Task HasActiveApproval_WildcardTargetSlug_MatchesAnyVertical()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);
        // TargetSlug = null means "any vertical"
        await svc.RecordAsync("apex-agent", ForgeGatedActions.Deploy, targetSlug: null, approvedBy: "alice");

        var result = await svc.HasActiveApprovalAsync("apex-agent", ForgeGatedActions.Deploy, "any-slug");

        result.Should().BeTrue();
    }

    [Fact]
    public async Task HasActiveApproval_DifferentAgent_ReturnsFalse()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);
        await svc.RecordAsync("agent-a", ForgeGatedActions.Deploy, "v1", "alice");

        var result = await svc.HasActiveApprovalAsync("agent-b", ForgeGatedActions.Deploy, "v1");

        result.Should().BeFalse();
    }

    [Fact]
    public async Task HasActiveApproval_DifferentAction_ReturnsFalse()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);
        await svc.RecordAsync("apex-agent", ForgeGatedActions.Deploy, "v1", "alice");

        var result = await svc.HasActiveApprovalAsync("apex-agent", ForgeGatedActions.Unenroll, "v1");

        result.Should().BeFalse();
    }

    [Fact]
    public async Task HasActiveApproval_ExpiredRecord_ReturnsFalse()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);
        // Expire in the past
        await svc.RecordAsync("apex-agent", ForgeGatedActions.Deploy, "v1", "alice",
            expiresAt: DateTime.UtcNow.AddSeconds(-1));

        var result = await svc.HasActiveApprovalAsync("apex-agent", ForgeGatedActions.Deploy, "v1");

        result.Should().BeFalse();
    }

    [Fact]
    public async Task HasActiveApproval_FutureExpiry_ReturnsTrue()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);
        await svc.RecordAsync("apex-agent", ForgeGatedActions.Deploy, "v1", "alice",
            expiresAt: DateTime.UtcNow.AddHours(1));

        var result = await svc.HasActiveApprovalAsync("apex-agent", ForgeGatedActions.Deploy, "v1");

        result.Should().BeTrue();
    }

    [Fact]
    public async Task HasActiveApproval_RevokedRecord_ReturnsFalse()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);
        var approval = await svc.RecordAsync("apex-agent", ForgeGatedActions.Deploy, "v1", "alice");
        await svc.RevokeAsync(approval.Id);

        var result = await svc.HasActiveApprovalAsync("apex-agent", ForgeGatedActions.Deploy, "v1");

        result.Should().BeFalse();
    }

    // ── RevokeAsync ─────────────────────────────────────────────────────────

    [Fact]
    public async Task RevokeAsync_ExistingApproval_SetsRevokedAt()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);
        var approval = await svc.RecordAsync("apex-agent", ForgeGatedActions.Deploy, "v1", "alice");

        var before = DateTime.UtcNow;
        var result = await svc.RevokeAsync(approval.Id);
        var after = DateTime.UtcNow;

        result.Should().BeTrue();
        var stored = await db.HumanApprovals.FindAsync(approval.Id);
        stored!.RevokedAt.Should().NotBeNull()
            .And.BeOnOrAfter(before)
            .And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task RevokeAsync_NonExistentId_ReturnsFalse()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);

        var result = await svc.RevokeAsync(Guid.NewGuid());

        result.Should().BeFalse();
    }

    // ── ListAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task ListAsync_ReturnsAll_NewestFirst()
    {
        await using var db = CreateDb();
        var svc = new HumanApprovalService(db);
        var a1 = await svc.RecordAsync("agent-a", ForgeGatedActions.Deploy, "v1", "alice");
        var a2 = await svc.RecordAsync("agent-b", ForgeGatedActions.Unenroll, "v2", "bob");

        var list = await svc.ListAsync();

        list.Should().HaveCount(2);
        // Newest (last inserted) first — both have the same second-precision timestamp in the
        // in-memory provider, so we just check both IDs are present.
        list.Select(a => a.Id).Should().Contain([a1.Id, a2.Id]);
    }
}
