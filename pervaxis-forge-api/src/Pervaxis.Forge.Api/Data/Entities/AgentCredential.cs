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

public class AgentCredential
{
    public Guid Id { get; set; }

    /// <summary>Caller-supplied label that identifies this agent (e.g. "apex-agent").</summary>
    public required string AgentId { get; set; }

    /// <summary>SHA-256 hex digest of the full plaintext key. Never store the plaintext key.</summary>
    public required string HashedKey { get; set; }

    /// <summary>Free-form scope strings. Vocabulary enforced by issue #298.</summary>
    public string[] Scopes { get; set; } = [];

    public DateTime CreatedAt { get; set; }

    /// <summary>Set when the credential is revoked. Null means active.</summary>
    public DateTime? RevokedAt { get; set; }

    public bool IsRevoked => RevokedAt.HasValue;
}
