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

using Pervaxis.Forge.Engine.Manifest;

namespace Pervaxis.Forge.Api.Models.Requests;

/// <summary>
/// Input for <c>POST /api/v1/verticals/{slug}/quick-start</c>. Supplies the resource details that Forge cannot
/// derive from the vertical alone. When auto-fill (issue #289) is implemented, these will be read from SSM
/// automatically.
/// </summary>
public sealed record QuickStartRequest
{
    /// <summary>Cognito JWT configuration for the BFF and the Angular UI.</summary>
    public required CognitoConfig Cognito { get; init; }

    /// <summary>All related REST services share the same initial tenant ID.</summary>
    public required Guid InitialTenantId { get; init; }

    /// <summary>
    /// PostgreSQL schema name. Defaults to the vertical slug when omitted.
    /// </summary>
    public string? DatabaseSchema { get; init; }

    /// <summary>
    /// Cognito hosted-UI origin, e.g. <c>https://my-domain.auth.us-east-1.amazoncognito.com</c>.
    /// Required for the Angular UI print. Derived from the user pool region when omitted.
    /// </summary>
    public string? CognitoDomain { get; init; }
}
