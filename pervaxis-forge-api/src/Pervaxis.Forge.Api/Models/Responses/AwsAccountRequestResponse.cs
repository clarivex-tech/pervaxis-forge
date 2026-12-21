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
/// <summary>An AWS account creation request and where it stands (issue #394).</summary>
public sealed record AwsAccountRequestResponse
{
    /// <summary>The Organizations request ID (<c>car-...</c>); poll it until <see cref="State"/> is not IN_PROGRESS.</summary>
    public required string RequestId { get; init; }
    /// <summary><c>IN_PROGRESS</c>, <c>SUCCEEDED</c> or <c>FAILED</c>.</summary>
    public required string State { get; init; }
    public required string AccountName { get; init; }
    /// <summary>The derived root email. Only returned when the request is created.</summary>
    public string? Email { get; init; }
    /// <summary>The new account ID, once <see cref="State"/> is SUCCEEDED. Use it to enroll the vertical.</summary>
    public string? AccountId { get; init; }
    /// <summary>The AWS reason when <see cref="State"/> is FAILED, for example <c>EMAIL_ALREADY_EXISTS</c>.</summary>
    public string? FailureReason { get; init; }
}
