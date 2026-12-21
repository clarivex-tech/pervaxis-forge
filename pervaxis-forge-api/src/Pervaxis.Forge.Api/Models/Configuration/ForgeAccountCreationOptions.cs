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
/// The management-account role Forge assumes to create vertical AWS accounts (issues #393, #394). Empty in the
/// repository because the ARN holds the management account ID; deployed, it comes from the Forge account's SSM.
/// </summary>
public sealed class ForgeAccountCreationOptions
{
    public const string SectionName = "Forge:AccountCreation";
    public string RoleArn { get; set; } = string.Empty;
    /// <summary>The forge-verticals OU (issue #395). New accounts are moved here before the bootstrap can reach them.</summary>
    public string VerticalsOuId { get; set; } = string.Empty;
}
