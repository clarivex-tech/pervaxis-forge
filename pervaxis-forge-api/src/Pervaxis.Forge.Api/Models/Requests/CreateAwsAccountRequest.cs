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
/// Creates a vertical's AWS account in the Organization (issue #394). The account is named
/// <c>verticalSlug-accountName</c> and its email is derived from the shared mailbox; the caller never sends an email.
/// Account creation comes before enrollment, so the vertical does not need to exist yet.
/// </summary>
public sealed record CreateAwsAccountRequest
{
    /// <summary>The slug the vertical will be enrolled with, for example <c>demo1</c>.</summary>
    public required string VerticalSlug { get; init; }
    /// <summary>One word: lowercase letters and digits, starting with a letter, 3 to 20 characters, for example <c>dev</c>.</summary>
    public required string AccountName { get; init; }
}
