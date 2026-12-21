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
namespace Pervaxis.Forge.Api.Models.Requests;

/// <summary>
/// Starts a Press Infra preview (<c>plan</c>) or deployment (<c>deploy</c>). The account, region and domain always come
/// from the vertical, never from the request (spec 3.8).
/// </summary>
public sealed record StartPressInfraRunRequest
{
    /// <summary><c>plan</c> (preview changes only) or <c>deploy</c>.</summary>
    public required string Mode { get; init; }

    /// <summary><c>dev</c>, <c>stage</c> or <c>prod</c>.</summary>
    public required string Environment { get; init; }

    /// <summary>Cost center tag value, for example <c>CLV-LOAN</c>.</summary>
    public required string CostCenter { get; init; }

    /// <summary>Owner email for the owner tag. Defaults to the vertical's owner email.</summary>
    public string? Owner { get; init; }

    /// <summary>Deploy only: <c>DEPLOY</c>, or <c>REPLACE &lt;domain&gt;-&lt;environment&gt;</c> when the preview reported data at risk.</summary>
    public string? Confirmation { get; init; }

    /// <summary>
    /// Include the PostgreSQL database the hosted BFF uses (issue #372). Defaults to on in <c>dev</c>, the only
    /// environment Press Infra provisions a database for today.
    /// </summary>
    public bool? IncludeDatabase { get; init; }
}
