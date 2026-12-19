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

using System.ComponentModel.DataAnnotations;

namespace Pervaxis.Forge.Api.Models.Requests;

public sealed record CreateAgentCredentialRequest
{
    /// <summary>Caller-supplied label that identifies this agent (e.g. "apex-agent").</summary>
    [Required]
    [MaxLength(255)]
    public required string AgentId { get; init; }

    /// <summary>
    /// Scopes to grant this credential. Must be a subset of the vocabulary defined in
    /// <c>ForgeScopes</c>: read, generate, push, deploy, admin.
    /// Unknown scope values are rejected with a 400 response.
    /// </summary>
    public string[] Scopes { get; init; } = [];
}
