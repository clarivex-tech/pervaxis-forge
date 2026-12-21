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
/// Sets up an AWS account Forge created for a vertical (issue #395): CDK bootstrap and the PressInfra-Access stack.
/// The account ID is in the route. Owner and cost center become tags on the bootstrap resources.
/// </summary>
public sealed record StartAccountBootstrapRequest
{
    /// <summary>The slug the account was created for. Must match the account's <c>pervaxis:vertical</c> tag.</summary>
    public required string VerticalSlug { get; init; }
    /// <summary><c>dev</c>, <c>stage</c> or <c>prod</c>.</summary>
    public required string Environment { get; init; }
    /// <summary>Owner email for the owner tag.</summary>
    public required string Owner { get; init; }
    /// <summary>Cost center tag value, for example <c>CLV-LOAN</c>.</summary>
    public required string CostCenter { get; init; }
    /// <summary>AWS region. Defaults to <c>us-east-1</c>.</summary>
    public string? Region { get; init; }
}
