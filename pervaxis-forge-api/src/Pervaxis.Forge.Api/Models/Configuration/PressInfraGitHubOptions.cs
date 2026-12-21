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
/// Where Forge starts Press Infra runs (spec 3.8, decision D4). The token needs only Actions read and write on the
/// repository. Locally it comes from user secrets (<c>PressInfra:GitHub:Token</c>); deployed, from Secrets Manager.
/// </summary>
public sealed class PressInfraGitHubOptions
{
    public const string SectionName = "PressInfra:GitHub";

    /// <summary>The token itself. Never put it in appsettings files; use user secrets or an environment variable.</summary>
    public string? Token { get; set; }

    /// <summary>Secrets Manager secret ID or ARN holding the token, used when <see cref="Token"/> is empty.</summary>
    public string? TokenSecretId { get; set; }

    public string Owner { get; set; } = "clarivex-tech";

    public string Repository { get; set; } = "pervaxis-forge";

    public string WorkflowFile { get; set; } = "press-infra-deploy.yml";
    /// <summary>The workflow that sets up a vertical account Forge created (issue #395).</summary>
    public string BootstrapWorkflowFile { get; set; } = "account-bootstrap.yml";

    /// <summary>The branch the workflow runs on. <c>develop</c> until <c>pervaxis-forge-infra</c> is on <c>main</c>.</summary>
    public string Ref { get; set; } = "develop";
}
