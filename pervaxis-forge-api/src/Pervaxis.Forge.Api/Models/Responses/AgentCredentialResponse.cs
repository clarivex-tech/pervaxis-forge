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

/// <summary>Returned when a new credential is created. The key is included once and never repeated.</summary>
public sealed record AgentCredentialCreatedResponse
{
    public required Guid Id { get; init; }
    public required string AgentId { get; init; }
    public required string[] Scopes { get; init; }
    public required DateTime CreatedAt { get; init; }

    /// <summary>Plaintext key — store it now; it cannot be retrieved again.</summary>
    public required string Key { get; init; }
}

/// <summary>Returned after a successful revocation.</summary>
public sealed record AgentCredentialRevokedResponse
{
    public required Guid Id { get; init; }
    public required DateTime RevokedAt { get; init; }
}
