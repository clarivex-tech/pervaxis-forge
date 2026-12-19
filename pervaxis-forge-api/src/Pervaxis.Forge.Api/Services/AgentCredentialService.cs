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
using Microsoft.EntityFrameworkCore;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities;

namespace Pervaxis.Forge.Api.Services;

public sealed class AgentCredentialService(ForgeDbContext db) : IAgentCredentialService
{
    // Key format: fk_{credentialIdN}_{secretHex}
    // credentialIdN = Guid.ToString("N") = 32 lowercase hex chars
    // secretHex     = 32 random bytes as 64 lowercase hex chars
    // Total length  = 100 chars
    private const string KeyPrefix = "fk_";
    private const int IdHexLength = 32;
    private const int SeparatorOffset = 3 + IdHexLength; // 35

    public async Task<(AgentCredential Credential, string PlaintextKey)> CreateAsync(
        string agentId,
        string[] scopes,
        CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        var secretBytes = RandomNumberGenerator.GetBytes(32);
        var secretHex = Convert.ToHexString(secretBytes).ToLowerInvariant();
        var plaintextKey = $"{KeyPrefix}{id:N}_{secretHex}";
        var hashedKey = ComputeSha256Hex(plaintextKey);

        var credential = new AgentCredential
        {
            Id = id,
            AgentId = agentId,
            HashedKey = hashedKey,
            Scopes = scopes,
            CreatedAt = DateTime.UtcNow,
        };

        db.AgentCredentials.Add(credential);
        await db.SaveChangesAsync(cancellationToken);

        return (credential, plaintextKey);
    }

    public async Task<bool> RevokeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var credential = await db.AgentCredentials
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (credential is null)
            return false;

        credential.RevokedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<AgentCredential?> FindActiveByKeyAsync(
        string plaintextKey,
        CancellationToken cancellationToken = default)
    {
        if (!TryParseCredentialId(plaintextKey, out var credentialId))
            return null;

        var credential = await db.AgentCredentials
            .FirstOrDefaultAsync(c => c.Id == credentialId && c.RevokedAt == null, cancellationToken);

        if (credential is null)
            return null;

        var expectedHash = ComputeSha256Hex(plaintextKey);
        return string.Equals(credential.HashedKey, expectedHash, StringComparison.Ordinal)
            ? credential
            : null;
    }

    internal static bool TryParseCredentialId(string key, out Guid credentialId)
    {
        credentialId = Guid.Empty;

        // fk_{32-hex-guid}_{64-hex-secret} → total length is 100
        if (key.Length != 100 ||
            !key.StartsWith(KeyPrefix, StringComparison.Ordinal) ||
            key[SeparatorOffset] != '_')
        {
            return false;
        }

        return Guid.TryParseExact(key.Substring(3, IdHexLength), "N", out credentialId);
    }

    private static string ComputeSha256Hex(string input)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
