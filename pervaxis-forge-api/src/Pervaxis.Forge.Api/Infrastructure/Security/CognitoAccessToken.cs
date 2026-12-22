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

using System.Security.Claims;

namespace Pervaxis.Forge.Api.Infrastructure.Security;

/// <summary>
/// Checks a Cognito access token that already passed signature, issuer and lifetime validation, and maps the
/// user's Cognito groups to Forge permissions (#441). Cognito access tokens carry <c>client_id</c> instead of
/// <c>aud</c>, so the client is checked here.
/// </summary>
public static class CognitoAccessToken
{
    public const string GroupsClaim = "cognito:groups";
    public const string AdminRole = "forge-admin";
    private const string ScopeClaim = "forge:scope";

    /// <summary>Returns why the token is not a Forge access token, or null when it is.</summary>
    public static string? Problem(ClaimsPrincipal principal, string clientId)
    {
        if (!string.Equals(principal.FindFirst("token_use")?.Value, "access", StringComparison.Ordinal))
            return "Only Cognito access tokens are accepted.";
        if (!string.Equals(principal.FindFirst("client_id")?.Value, clientId, StringComparison.Ordinal))
            return "The token was issued to another client.";
        return null;
    }

    /// <summary>
    /// Admins (members of <paramref name="adminGroup"/>) get the forge-admin role; every other signed-in user may only
    /// read. Role and scope claims that arrive inside the token are removed first: only groups grant access.
    /// </summary>
    public static void ApplyPermissions(ClaimsIdentity identity, string adminGroup)
    {
        foreach (var claim in identity.Claims
                     .Where(claim => claim.Type is ScopeClaim || claim.Type == identity.RoleClaimType || claim.Type == ClaimTypes.Role)
                     .ToList())
        {
            identity.RemoveClaim(claim);
        }

        var isAdmin = identity.FindAll(GroupsClaim).Any(claim => string.Equals(claim.Value, adminGroup, StringComparison.Ordinal));
        identity.AddClaim(isAdmin
            ? new Claim(ClaimTypes.Role, AdminRole)
            : new Claim(ScopeClaim, ForgeScopes.Read));
    }
}
