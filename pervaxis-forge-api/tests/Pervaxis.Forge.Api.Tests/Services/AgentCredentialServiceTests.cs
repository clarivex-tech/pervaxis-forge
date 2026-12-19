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

using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Services;

public sealed class AgentCredentialServiceTests
{
    private static ForgeDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<ForgeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task CreateAsync_ReturnsCredential_WithExpectedKeyFormat()
    {
        await using var db = CreateDb();
        var service = new AgentCredentialService(db);

        var (credential, plaintextKey) = await service.CreateAsync("apex-agent", ["read", "generate"]);

        plaintextKey.Should().HaveLength(100);
        plaintextKey.Should().StartWith("fk_");
        plaintextKey[35].Should().Be('_');
        credential.AgentId.Should().Be("apex-agent");
        credential.Scopes.Should().BeEquivalentTo(["read", "generate"]);
        credential.RevokedAt.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_StoredHashMatchesPlaintextKey()
    {
        await using var db = CreateDb();
        var service = new AgentCredentialService(db);

        var (credential, plaintextKey) = await service.CreateAsync("test-agent", []);

        var expectedHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(plaintextKey))).ToLowerInvariant();

        credential.HashedKey.Should().Be(expectedHash);
    }

    [Fact]
    public async Task FindActiveByKeyAsync_WithValidKey_ReturnsCredential()
    {
        await using var db = CreateDb();
        var service = new AgentCredentialService(db);
        var (_, plaintextKey) = await service.CreateAsync("apex-agent", ["read"]);

        var found = await service.FindActiveByKeyAsync(plaintextKey);

        found.Should().NotBeNull();
        found!.AgentId.Should().Be("apex-agent");
    }

    [Fact]
    public async Task FindActiveByKeyAsync_WithRevokedCredential_ReturnsNull()
    {
        await using var db = CreateDb();
        var service = new AgentCredentialService(db);
        var (credential, plaintextKey) = await service.CreateAsync("apex-agent", []);
        await service.RevokeAsync(credential.Id);

        var found = await service.FindActiveByKeyAsync(plaintextKey);

        found.Should().BeNull();
    }

    [Fact]
    public async Task FindActiveByKeyAsync_WithWrongSecret_ReturnsNull()
    {
        await using var db = CreateDb();
        var service = new AgentCredentialService(db);
        var (credential, plaintextKey) = await service.CreateAsync("apex-agent", []);

        // Replace the last 4 chars of the secret with 'xxxx'
        var tamperedKey = plaintextKey[..^4] + "xxxx";

        var found = await service.FindActiveByKeyAsync(tamperedKey);

        found.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-key")]
    [InlineData("fk_tooshort")]
    [InlineData("sk_this_is_not_a_forge_key_at_all_and_certainly_not_100_chars_padded")]
    public async Task FindActiveByKeyAsync_WithInvalidFormat_ReturnsNull(string invalidKey)
    {
        await using var db = CreateDb();
        var service = new AgentCredentialService(db);

        var found = await service.FindActiveByKeyAsync(invalidKey);

        found.Should().BeNull();
    }

    [Fact]
    public async Task RevokeAsync_ExistingCredential_SetsRevokedAt()
    {
        await using var db = CreateDb();
        var service = new AgentCredentialService(db);
        var (credential, _) = await service.CreateAsync("apex-agent", []);

        var before = DateTime.UtcNow;
        var result = await service.RevokeAsync(credential.Id);
        var after = DateTime.UtcNow;

        result.Should().BeTrue();
        var stored = await db.AgentCredentials.FindAsync(credential.Id);
        stored!.RevokedAt.Should().NotBeNull()
            .And.BeOnOrAfter(before)
            .And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task RevokeAsync_NonExistentId_ReturnsFalse()
    {
        await using var db = CreateDb();
        var service = new AgentCredentialService(db);

        var result = await service.RevokeAsync(Guid.NewGuid());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task TwoCredentials_RevokingOneDoesNotAffectOther()
    {
        await using var db = CreateDb();
        var service = new AgentCredentialService(db);
        var (c1, key1) = await service.CreateAsync("agent-a", []);
        var (_, key2) = await service.CreateAsync("agent-b", []);

        await service.RevokeAsync(c1.Id);

        (await service.FindActiveByKeyAsync(key1)).Should().BeNull();
        (await service.FindActiveByKeyAsync(key2)).Should().NotBeNull();
    }

}
