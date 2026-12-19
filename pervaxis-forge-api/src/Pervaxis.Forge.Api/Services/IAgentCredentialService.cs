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

public interface IAgentCredentialService
{
    /// <summary>
    /// Creates a credential for the given agent.
    /// Returns the credential record and the plaintext key (returned once; never stored).
    /// </summary>
    Task<(AgentCredential Credential, string PlaintextKey)> CreateAsync(
        string agentId,
        string[] scopes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Soft-revokes the credential. Returns false when the id does not exist.
    /// </summary>
    Task<bool> RevokeAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks up an active credential by the plaintext key.
    /// Returns null when the key is invalid, not found, or revoked.
    /// </summary>
    Task<AgentCredential?> FindActiveByKeyAsync(string plaintextKey, CancellationToken cancellationToken = default);
}
