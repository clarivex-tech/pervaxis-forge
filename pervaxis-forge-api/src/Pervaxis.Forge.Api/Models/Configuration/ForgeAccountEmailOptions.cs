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
namespace Pervaxis.Forge.Api.Models.Configuration;
/// <summary>
/// The shared mailbox that receives the root email of every vertical AWS account Forge creates (issue #392). Each
/// account gets a plus address, <c>LocalPart+vertical-account@Domain</c>. The values are settings, not code, and are
/// left empty in the repository because that mailbox can reset account root passwords.
/// </summary>
public sealed class ForgeAccountEmailOptions
{
    public const string SectionName = "Forge:AccountEmail";
    public string LocalPart { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
}
