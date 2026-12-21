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

public record GenerationRequest
{
    public required string VerticalSlug { get; init; }
    public required string Name { get; init; }
    public required string DisplayName { get; init; }
    public required string Description { get; init; }
    public required string Version { get; init; }
    public required string Type { get; init; }
    public List<string> UiTargets { get; init; } = [];
    public List<string> GenesisModules { get; init; } = [];
    public List<string> CanvasModules { get; init; } = [];
    public GenerationDatabaseConfig? Database { get; init; }
    public List<GenerationQueueConfig> Queues { get; init; } = [];
    public GenerationMetadata Metadata { get; init; } = new();
    /// <summary>Create a private repository in the Forge GitHub organization and push the print (docs/FORGE_GITHUB_STUDIO_SPEC.md).</summary>
    public bool PushToGitHub { get; init; } = false;

    /// <summary>The new repository's name. Defaults to <c>&lt;vertical&gt;-bff</c>, <c>-ui</c> or <c>-token-enrichment</c>.</summary>
    public string? RepositoryName { get; init; }
    public AuthConfig? Auth { get; init; }
    public ResilienceConfig? Resilience { get; init; }
    public ObservabilityConfig? Observability { get; init; }
    public ValidationConfig? Validation { get; init; }
    public BackgroundJobConfig? BackgroundJobs { get; init; }
    public UtilitiesConfig? Utilities { get; init; }
    public bool MultiTenancy { get; init; } = false;
    /// <summary>Initial tenant identity shared by related REST services. Never used as a request fallback.</summary>
    public Guid? InitialTenantId { get; init; }

    public CognitoConfig? Cognito { get; init; }

    /// <summary>Feature catalog for entitlement switches. Required when the entitlements Genesis module is selected.</summary>
    public EntitlementsConfig? Entitlements { get; init; }

    /// <summary>Frappe site connection. Required when the frappe Genesis module is selected.</summary>
    public FrappeConfig? Frappe { get; init; }

    public AngularAuthConfig? AngularAuth { get; init; }
    public TokenEnrichmentConfig? TokenEnrichment { get; init; }

    /// <summary>
    /// Press Infra environment (dev, stage or prod) whose published values the print uses (spec R10). When set, Forge
    /// reads them from the vertical's AWS account and refuses to generate if a required value is missing. REST APIs and
    /// Angular monoliths using Press Infra identity are supported.
    /// </summary>
    public string? PressInfraEnvironment { get; init; }

    /// <summary>Use the selected Press Infra environment's identity and tenancy settings.</summary>
    public bool UsePressInfraIdentity { get; init; }

    /// <summary>Optional Press Infra environment for the new GitHub repository's deployment settings.</summary>
    public string? DeploymentEnvironment { get; init; }

    /// <summary>
    /// The "Deploy from main?" confirmation (issue #387): when true, merges to main deploy the print to AWS without a
    /// manual repository setting. Needs deployment settings (a deployment or Press Infra environment).
    /// </summary>
    public bool DeployFromMain { get; init; }
}
