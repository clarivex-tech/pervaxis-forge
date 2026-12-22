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
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Engine.Manifest;
namespace Pervaxis.Forge.Api.Services;
/// <summary>
/// The prints Launch Starter Apps creates, in order (issue #408). The dashboard draws one print step and one
/// deployment step per entry, so a new starter print is a new entry here and nothing else.
/// </summary>
public sealed class StarterCatalog
{
    /// <summary>Press Infra environment the starter apps are provisioned and deployed in.</summary>
    public const string Environment = "dev";

    public IReadOnlyList<StarterPrintDefinition> Prints { get; } =
    [
        new("bff", "BFF (REST API)", "RestApi", vertical => Common(vertical, "RestApi", $"{vertical.Slug}-api-service",
                $"{vertical.DisplayName} API", $"Starter REST BFF for {vertical.DisplayName}.") with
            {
                // Press Infra provisions the dev database; the BFF owns its schema and migrations.
                Database = new GenerationDatabaseConfig { Engine = "PostgreSQL", Schema = vertical.Slug },
                MultiTenancy = true,
                // The BFF deploys only with this opt-in (the wizard's "Deploy from main"); launching is the opt-in.
                DeployFromMain = true,
            }),
        new("ui", "UI (Angular)", "Monolithic", vertical => Common(vertical, "Monolithic", $"{vertical.Slug}-ui",
                $"{vertical.DisplayName} App", $"Starter Angular UI for {vertical.DisplayName}.") with
            {
                UiTargets = ["web"],
                // The user pool, client and domain come from Press Infra (UsePressInfraIdentity).
                AngularAuth = new AngularAuthConfig
                {
                    Provider = "Cognito",
                    Scopes = ["openid", "email", "profile"],
                    RedirectUri = $"http://localhost:{vertical.LocalPort}/auth/callback",
                    PostLogoutRedirectUri = $"http://localhost:{vertical.LocalPort}/login",
                },
            }),
    ];

    /// <summary>The settings every starter print shares with a Generate Services push that uses Press Infra.</summary>
    private static GenerationRequest Common(Vertical vertical, string type, string name, string displayName, string description) => new()
    {
        VerticalSlug = vertical.Slug,
        Name = name,
        DisplayName = displayName,
        Description = description,
        Version = "1.0.0",
        Type = type,
        PushToGitHub = true,
        RepositoryName = PrintRepositoryService.DefaultName(vertical.Slug, type),
        PressInfraEnvironment = Environment,
        UsePressInfraIdentity = true,
        DeploymentEnvironment = Environment,
    };
}
