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

using System.IO.Compression;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.Naming;
using Pervaxis.Forge.Engine.Validation;

namespace Pervaxis.Forge.Api.Services;

public sealed class GenerationService : IGenerationService
{
    private readonly ForgeDbContext db;
    private readonly IVerticalService verticalService;
    private readonly PrintGenerator printGenerator;
    private readonly IPrintRepositoryService printRepositoryService;
    private readonly IPressInfraStatusService? pressInfraStatusService;
    private readonly IGitHubDeploymentSettingsService? deploymentSettingsService;

    public GenerationService(
        ForgeDbContext db,
        IVerticalService verticalService,
        PrintGenerator printGenerator,
        IPrintRepositoryService printRepositoryService,
        IPressInfraStatusService? pressInfraStatusService = null,
        IGitHubDeploymentSettingsService? deploymentSettingsService = null)
    {
        this.db = db;
        this.verticalService = verticalService;
        this.printGenerator = printGenerator;
        this.printRepositoryService = printRepositoryService;
        this.pressInfraStatusService = pressInfraStatusService;
        this.deploymentSettingsService = deploymentSettingsService;
    }

    /// <summary>
    /// Applies the Press Infra values of the requested environment to the manifest (spec R10). Returns the manifest
    /// unchanged when no environment is requested.
    /// </summary>
    /// <exception cref="InvalidOperationException">A required Press Infra value is missing or cannot be read.</exception>
    private async Task<ForgeManifest> ApplyPressInfraAsync(GenerationRequest request, ForgeManifest manifest, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.PressInfraEnvironment))
        {
            if (request.UsePressInfraIdentity)
                throw new InvalidOperationException("Select a Press Infra environment to use its identity settings.");
            return manifest;
        }
        if (manifest.ServiceType != ServiceType.RestApi &&
            !(request.UsePressInfraIdentity && manifest.ServiceType == ServiceType.Monolithic))
            throw new InvalidOperationException("Press Infra values apply only to REST API prints or Angular monoliths using Press Infra identity.");
        if (pressInfraStatusService is null)
            throw new InvalidOperationException("Press Infra is not available in this Forge instance.");

        PressInfraStatusResponse? status;
        try
        {
            status = await pressInfraStatusService.GetStatusAsync(request.VerticalSlug, request.PressInfraEnvironment, ct);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException(ex.Message, ex);
        }

        if (status is null)
            throw new KeyNotFoundException($"Vertical '{request.VerticalSlug}' not found or inactive");
        if (status.Status == PressInfraStatus.Unreachable || status.Status == PressInfraStatus.NotConfigured
            || (manifest.ServiceType == ServiceType.RestApi
                && (status.Status != PressInfraStatus.Onboarded || string.IsNullOrWhiteSpace(status.UsageTableName))))
        {
            throw new InvalidOperationException(
                $"Press Infra values for {status.Domain} ({status.Environment}) are not available: " +
                (status.Message ?? $"/pervaxis/{status.Domain}/{status.Environment}/{PressInfraStatusService.UsageTableSegment} was not found."));
        }

        if (manifest.ServiceType == ServiceType.RestApi)
            manifest = manifest with { UsageTableName = status.UsageTableName };
        if (!request.UsePressInfraIdentity)
            return manifest;

        var prefix = $"/pervaxis/{status.Domain}/{status.Environment}/";
        string Required(string segment)
        {
            var path = prefix + segment;
            var value = status.Parameters.FirstOrDefault(p => p.Name == path)?.Value;
            if (string.IsNullOrWhiteSpace(value) || value == "(encrypted value hidden)")
                throw new InvalidOperationException($"Required Press Infra parameter {path} is missing or unavailable.");
            return value;
        }

        var pool = Required("cognito/user-pool-id");
        var client = Required("cognito/ui-client-id");
        var domain = Required("cognito/domain");
        var group = Required("cognito/admin-group");
        var tenantPath = prefix + "tenancy/platform-tenant-id";
        if (!Guid.TryParse(Required("tenancy/platform-tenant-id"), out var tenant) || tenant == Guid.Empty)
            throw new InvalidOperationException($"Press Infra parameter {tenantPath} must contain a non-empty GUID.");

        if (manifest.ServiceType == ServiceType.RestApi)
            return manifest with
            {
                InitialTenantId = tenant,
                Cognito = new CognitoConfig
                {
                    UserPoolId = pool,
                    ClientIds = [client],
                    AdminGroup = group,
                    AllowApiKey = manifest.Cognito?.AllowApiKey ?? false,
                },
            };

        var auth = manifest.AngularAuth ?? new AngularAuthConfig { Provider = "Cognito" };
        return manifest with
        {
            InitialTenantId = tenant,
            AngularAuth = auth with { UserPoolId = pool, ClientId = client, Domain = domain },
        };
    }

    public async Task<GenerationResult> GenerateAsync(GenerationRequest request, string generatedBy, CancellationToken ct = default)
    {
        var vertical = await verticalService.GetAsync(request.VerticalSlug, ct);
        if (vertical == null)
            throw new KeyNotFoundException($"Vertical '{request.VerticalSlug}' not found or inactive");

        var manifest = await ApplyPressInfraAsync(request, BuildManifest(request, vertical), ct);
        await EnsureServiceNameAvailableAsync(vertical.Id, manifest.ServiceName, ct);
        var zipBytes = await printGenerator.GenerateAsync(manifest, vertical.CloudProvider, ct);
        var artifacts = BuildArtifacts(manifest, zipBytes, null);

        // A deployment-settings failure after the push leaves the repository for the operator to repair.
        PrintRepository? repository = null;
        if (request.PushToGitHub)
        {
            var environment = string.IsNullOrWhiteSpace(request.DeploymentEnvironment)
                ? request.PressInfraEnvironment
                : request.DeploymentEnvironment;
            string? accountId = null;
            string? region = null;
            if (!string.IsNullOrWhiteSpace(environment))
            {
                environment = environment.Trim().ToLowerInvariant();
                if (!PressInfraStatusService.Environments.Contains(environment))
                    throw new InvalidOperationException("Deployment environment must be dev, stage or prod.");
                if (!string.IsNullOrWhiteSpace(request.PressInfraEnvironment)
                    && !string.Equals(environment, request.PressInfraEnvironment.Trim(), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Deployment environment must match the selected Press Infra environment.");
                if (deploymentSettingsService is null)
                    throw new InvalidOperationException("GitHub deployment settings are not available in this Forge instance.");
                var cloud = await db.Verticals.AsNoTracking()
                    .Where(v => v.Id == vertical.Id && v.IsActive)
                    .Select(v => v.CloudConfig)
                    .FirstOrDefaultAsync(ct);
                if (cloud is null || !string.Equals(cloud.Provider, "AWS", StringComparison.OrdinalIgnoreCase)
                    || string.IsNullOrWhiteSpace(cloud.AwsAccountId) || string.IsNullOrWhiteSpace(cloud.DefaultRegion))
                    throw new InvalidOperationException("The vertical needs an AWS account and region before configuring deployment settings.");
                accountId = cloud.AwsAccountId.Trim();
                region = cloud.DefaultRegion.Trim();
            }
            else if (request.DeployFromMain)
            {
                throw new InvalidOperationException("Deploy from main needs a deployment environment for the repository's AWS settings.");
            }
            var repositoryName = string.IsNullOrWhiteSpace(request.RepositoryName)
                ? PrintRepositoryService.DefaultName(request.VerticalSlug, request.Type)
                : request.RepositoryName.Trim();
            repository = await printRepositoryService.PublishAsync(repositoryName, request.Description, zipBytes, ct);
            if (accountId is not null && region is not null && environment is not null)
                await (deploymentSettingsService ?? throw new InvalidOperationException("GitHub deployment settings are not available in this Forge instance."))
                    .ConfigureAsync(repository.Name, environment, accountId, region, request.DeployFromMain, ct);
        }
        var gitHubReposCreated = repository is not null;

        await WriteGenerationLogAsync(vertical.Id, manifest, 1, gitHubReposCreated, ct);
        await WriteGeneratedServiceAsync(vertical.Id, manifest, generatedBy, ct, repository);

        return new GenerationResult
        {
            ServiceName = request.Name,
            VerticalSlug = request.VerticalSlug,
            GitHubRepoUrl = repository?.Url,
            DefaultBranch = repository?.DefaultBranch,
            Warnings = repository?.Warnings ?? [],
            GeneratedAt = DateTimeOffset.UtcNow,
            Artifacts = artifacts
        };
    }

    public async Task<byte[]> GenerateZipAsync(GenerationRequest request, CancellationToken ct = default)
    {
        var vertical = await verticalService.GetAsync(request.VerticalSlug, ct);
        if (vertical == null)
            throw new KeyNotFoundException($"Vertical '{request.VerticalSlug}' not found or inactive");

        var manifest = await ApplyPressInfraAsync(request, BuildManifest(request, vertical), ct);
        return await printGenerator.GenerateAsync(manifest, vertical.CloudProvider, ct);
    }

    public async Task<BatchGenerationResult> GenerateBatchAsync(BatchGenerationRequest request, CancellationToken ct = default)
    {
        var vertical = await verticalService.GetAsync(request.VerticalSlug, ct);
        if (vertical == null)
            throw new KeyNotFoundException($"Vertical '{request.VerticalSlug}' not found or inactive");

        var results = new List<GenerationResult>();
        var succeededCount = 0;

        foreach (var serviceSpec in request.Services)
        {
            try
            {
                var fullRequest = new GenerationRequest
                {
                    VerticalSlug = request.VerticalSlug,
                    Name = serviceSpec.Name,
                    DisplayName = serviceSpec.DisplayName,
                    Description = serviceSpec.Description,
                    Version = serviceSpec.Version,
                    Type = serviceSpec.Type,
                    UiTargets = serviceSpec.UiTargets,
                    GenesisModules = serviceSpec.GenesisModules,
                    Database = serviceSpec.Database,
                    Queues = serviceSpec.Queues,
                    Metadata = serviceSpec.Metadata,
                    Auth = serviceSpec.Auth,
                    Resilience = serviceSpec.Resilience,
                    Observability = serviceSpec.Observability,
                    Validation = serviceSpec.Validation,
                    BackgroundJobs = serviceSpec.BackgroundJobs,
                    Utilities = serviceSpec.Utilities,
                    MultiTenancy = serviceSpec.MultiTenancy,
                    InitialTenantId = serviceSpec.InitialTenantId,
                    Cognito = serviceSpec.Cognito,
                    Entitlements = serviceSpec.Entitlements,
                    Frappe = serviceSpec.Frappe,
                    AngularAuth = serviceSpec.AngularAuth,
                    TokenEnrichment = serviceSpec.TokenEnrichment
                };

                var manifest = BuildManifest(fullRequest, vertical);
                await EnsureServiceNameAvailableAsync(vertical.Id, manifest.ServiceName, ct);
                var zipBytes = await printGenerator.GenerateAsync(manifest, vertical.CloudProvider, ct);

                results.Add(new GenerationResult
                {
                    ServiceName = serviceSpec.Name,
                    VerticalSlug = request.VerticalSlug,
                    GeneratedAt = DateTimeOffset.UtcNow,
                    Artifacts = BuildArtifacts(manifest, zipBytes, null)
                });

                succeededCount++;
            }
            catch (InvalidOperationException)
            {
                continue;
            }
        }

        await WriteGenerationLogAsync(vertical.Id, new ForgeManifest
        {
            Product = vertical.ComponentPrefix.ToLowerInvariant(),
            VerticalSlug = request.VerticalSlug,
            ServiceName = "batch",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = vertical.ComponentPrefix,
            CloudProvider = vertical.CloudProvider
        }, succeededCount, false, ct);

        return new BatchGenerationResult
        {
            VerticalSlug = request.VerticalSlug,
            Results = results.AsReadOnly(),
            TotalServices = request.Services.Count,
            SucceededCount = succeededCount,
            FailedCount = request.Services.Count - succeededCount,
            GeneratedAt = DateTimeOffset.UtcNow
        };
    }

    public async Task<ValidationPreviewResult> ValidateAsync(GenerationRequest request, CancellationToken ct = default)
    {
        var vertical = await verticalService.GetAsync(request.VerticalSlug, ct);
        if (vertical == null)
            throw new KeyNotFoundException($"Vertical '{request.VerticalSlug}' not found or inactive");

        var manifest = BuildManifest(request, vertical);
        string? pressInfraError = null;
        try
        {
            manifest = await ApplyPressInfraAsync(request, manifest, ct);
        }
        catch (InvalidOperationException ex)
        {
            // Reported with the other validation errors, so the wizard shows one list of problems.
            pressInfraError = ex.Message;
        }

        var validator = new ManifestValidator();
        var validationResult = validator.Validate(manifest);
        if (pressInfraError is not null)
        {
            validationResult = validationResult with { Errors = [.. validationResult.Errors, pressInfraError] };
        }

        string? @namespace = null;
        string? projectName = null;

        if (validationResult.IsValid)
        {
            if (manifest.ServiceType == ServiceType.RestApi || manifest.ServiceType == ServiceType.GraphQL || manifest.ServiceType == ServiceType.Grpc)
            {
                var derivedNames = NamingConvention.DeriveDotNetNames(manifest.Product, manifest.ServiceName);
                @namespace = derivedNames.DotNetNamespace;
                projectName = derivedNames.ProjectFile;
            }
            else if (manifest.ServiceType == ServiceType.AngularShell)
            {
                var derivedNames = NamingConvention.DeriveAngularShellNames(manifest.Product, manifest.ServiceName);
                @namespace = derivedNames.AngularShellComponentName;
                projectName = derivedNames.AngularShellRoutePath;
            }
            else if (manifest.ServiceType == ServiceType.AngularMfe || manifest.ServiceType == ServiceType.AngularMfeRemote)
            {
                var derivedNames = NamingConvention.DeriveAngularMfeNames(manifest.Product, manifest.ServiceName);
                @namespace = derivedNames.AngularMfeComponentName;
                projectName = derivedNames.AngularMfeRoutePath;
            }
        }

        return new ValidationPreviewResult
        {
            IsValid = validationResult.IsValid,
            Errors = validationResult.Errors,
            ServiceName = request.Name,
            Namespace = @namespace,
            ProjectName = projectName
        };
    }

    public async Task<IReadOnlyList<GenerationAuditEntry>> GetAuditLogAsync(string verticalSlug, CancellationToken ct = default)
    {
        var logs = await db.GenerationLogs
            .Where(log => log.Vertical.Slug == verticalSlug && log.Vertical.IsActive)
            .OrderByDescending(log => log.CreatedAt)
            .ToListAsync(ct);

        var entries = logs.Select(log => new GenerationAuditEntry
        {
            Id = log.Id,
            ServiceCount = log.ServiceCount,
            GitHubReposCreated = log.GitHubReposCreated,
            InfrastructureDeployed = log.InfrastructureDeployed,
            CreatedBy = log.CreatedBy,
            CreatedAt = new DateTimeOffset(log.CreatedAt, TimeSpan.Zero),
            Manifest = log.Manifest.RootElement
        }).ToList();

        return entries.AsReadOnly();
    }

    public async Task<IReadOnlyList<GeneratedServiceResponse>> ListGeneratedServicesAsync(string verticalSlug, CancellationToken ct = default)
    {
        var vertical = await db.Verticals.AsNoTracking().FirstOrDefaultAsync(v => v.Slug == verticalSlug && v.IsActive, ct);
        if (vertical is null)
            throw new KeyNotFoundException($"Vertical '{verticalSlug}' not found or inactive");

        var services = await db.GeneratedServices
            .AsNoTracking()
            .Where(s => s.VerticalId == vertical.Id)
            .OrderByDescending(s => s.GeneratedAt)
            .ToListAsync(ct);

        return services.Select(s => new GeneratedServiceResponse
        {
            Id = s.Id,
            ServiceName = s.ServiceName,
            ServiceType = s.ServiceType,
            CloudProvider = s.CloudProvider,
            GeneratedAt = s.GeneratedAt,
            GeneratedBy = s.GeneratedBy
        }).ToList();
    }

    public async Task<(byte[] Zip, GeneratedServiceResponse Service)> RegenerateAsync(string verticalSlug, Guid serviceId, CancellationToken ct = default)
    {
        var vertical = await db.Verticals.AsNoTracking().FirstOrDefaultAsync(v => v.Slug == verticalSlug && v.IsActive, ct);
        if (vertical is null)
            throw new KeyNotFoundException($"Vertical '{verticalSlug}' not found or inactive");

        var service = await db.GeneratedServices
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == serviceId && s.VerticalId == vertical.Id, ct);
        if (service is null)
            throw new KeyNotFoundException($"Generated service '{serviceId}' not found for vertical '{verticalSlug}'");

        var manifest = JsonSerializer.Deserialize<ForgeManifest>(service.ManifestJson.RootElement.GetRawText())
            ?? throw new InvalidOperationException("Stored manifest could not be read.");

        var zipBytes = await printGenerator.GenerateAsync(manifest, service.CloudProvider, ct);
        return (zipBytes, new GeneratedServiceResponse
        {
            Id = service.Id,
            ServiceName = service.ServiceName,
            ServiceType = service.ServiceType,
            CloudProvider = service.CloudProvider,
            GeneratedAt = service.GeneratedAt,
            GeneratedBy = service.GeneratedBy
        });
    }

    public async Task<QuickStartResult> QuickStartAsync(string verticalSlug, QuickStartRequest request, string generatedBy, CancellationToken ct = default)
    {
        var vertical = await verticalService.GetAsync(verticalSlug, ct);
        if (vertical is null)
            throw new KeyNotFoundException($"Vertical '{verticalSlug}' not found or inactive");

        // Engine service names follow naming rules (BFF must end with -service).
        var bffServiceName = $"{verticalSlug}-bff-service";
        var uiServiceName = $"{verticalSlug}-ui";

        var bffResult = await QuickStartPrintAsync(vertical, bffServiceName, "RestApi", request, generatedBy, ct);
        var uiResult = await QuickStartPrintAsync(vertical, uiServiceName, "Monolithic", request, generatedBy, ct);

        return new QuickStartResult
        {
            VerticalSlug = verticalSlug,
            Bff = bffResult,
            Ui = uiResult,
            GeneratedAt = DateTimeOffset.UtcNow
        };
    }

    private async Task<QuickStartPrintResult> QuickStartPrintAsync(
        VerticalResponse vertical,
        string serviceName,
        string serviceType,
        QuickStartRequest request,
        string generatedBy,
        CancellationToken ct)
    {
        // Idempotency: return stored data when this service was already generated and pushed.
        var existing = await db.GeneratedServices
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.VerticalId == vertical.Id && s.ServiceName == serviceName, ct);

        if (existing?.RepositoryUrl is not null)
        {
            return new QuickStartPrintResult
            {
                ServiceName = serviceName,
                RepositoryUrl = existing.RepositoryUrl,
                DefaultBranch = existing.DefaultBranch ?? "develop",
                WasAlreadyGenerated = true
            };
        }

        var genRequest = BuildDefaultRequest(vertical, serviceName, serviceType, request);
        var manifest = BuildManifest(genRequest, vertical);
        var zipBytes = await printGenerator.GenerateAsync(manifest, vertical.CloudProvider, ct);

        var repositoryName = PrintRepositoryService.DefaultName(vertical.Slug, serviceType);
        var repository = await printRepositoryService.PublishAsync(repositoryName, genRequest.Description, zipBytes, ct);

        await WriteGenerationLogAsync(vertical.Id, manifest, 1, gitHubReposCreated: true, ct);
        await WriteGeneratedServiceAsync(vertical.Id, manifest, generatedBy, ct, repository);

        return new QuickStartPrintResult
        {
            ServiceName = serviceName,
            RepositoryUrl = repository.Url,
            DefaultBranch = repository.DefaultBranch,
            Warnings = repository.Warnings,
            WasAlreadyGenerated = false
        };
    }

    private static GenerationRequest BuildDefaultRequest(VerticalResponse vertical, string serviceName, string serviceType, QuickStartRequest request)
    {
        var schema = string.IsNullOrWhiteSpace(request.DatabaseSchema) ? vertical.Slug : request.DatabaseSchema.Trim();
        var isBff = serviceType == "RestApi";
        return new GenerationRequest
        {
            VerticalSlug = vertical.Slug,
            Name = serviceName,
            DisplayName = $"{vertical.DisplayName} {(isBff ? "API" : "App")}",
            Description = $"Default {(isBff ? "REST BFF" : "Angular UI")} for {vertical.DisplayName}",
            Version = "1.0.0",
            Type = serviceType,
            PushToGitHub = true,
            RepositoryName = PrintRepositoryService.DefaultName(vertical.Slug, serviceType),
            Cognito = isBff ? request.Cognito : null,
            InitialTenantId = isBff ? request.InitialTenantId : null,
            Database = isBff ? new GenerationDatabaseConfig { Engine = "postgresql", Schema = schema } : null,
            AngularAuth = isBff ? null : BuildAngularAuth(vertical, request),
            MultiTenancy = isBff,
        };
    }

    private static AngularAuthConfig BuildAngularAuth(VerticalResponse vertical, QuickStartRequest request)
    {
        // Derive the Cognito domain from the user pool region (e.g. us-east-1_XYZ → us-east-1).
        var poolId = request.Cognito.UserPoolId ?? string.Empty;
        var region = poolId.Contains('_') ? poolId[..poolId.IndexOf('_')] : "us-east-1";
        var domain = string.IsNullOrWhiteSpace(request.CognitoDomain)
            ? $"https://{vertical.Slug}.auth.{region}.amazoncognito.com"
            : request.CognitoDomain;

        return new AngularAuthConfig
        {
            Provider = "Cognito",
            UserPoolId = poolId,
            ClientId = request.Cognito.ClientIds?.FirstOrDefault() ?? string.Empty,
            Domain = domain,
            Scopes = ["openid"],
            RedirectUri = $"http://localhost:{vertical.LocalPort}/auth/callback",
            PostLogoutRedirectUri = $"http://localhost:{vertical.LocalPort}/login",
        };
    }

    private static ServiceType ParseServiceType(string type) => type.ToLowerInvariant() switch
    {
        "identitytokenenrichment" => ServiceType.IdentityTokenEnrichment,
        "restapi" => ServiceType.RestApi,
        "angularshell" => ServiceType.AngularShell,
        "angularmfe" => ServiceType.AngularMfe,
        "angularmfremote" => ServiceType.AngularMfeRemote,
        "angularmferemote" => ServiceType.AngularMfeRemote,
        "graphql" => ServiceType.GraphQL,
        "grpc" => ServiceType.Grpc,
        "monolithic" => ServiceType.Monolithic,
        "ionic" => ServiceType.Ionic,
        _ => throw new InvalidOperationException($"Unsupported service type: '{type}'. Valid values: RestApi, AngularShell, AngularMfe, AngularMfeRemote, Monolithic, Ionic, GraphQL, Grpc, IdentityTokenEnrichment.")
    };

    private static ForgeManifest BuildManifest(GenerationRequest request, VerticalResponse vertical)
    {
        var serviceType = ParseServiceType(request.Type);
        var uiTargets = request.UiTargets ?? [];
        var genesisModules = request.GenesisModules ?? [];
        var canvasModules = request.CanvasModules ?? [];
        var isBackend = serviceType == ServiceType.RestApi
            || serviceType == ServiceType.GraphQL
            || serviceType == ServiceType.Grpc;
        var isAngular = serviceType == ServiceType.AngularShell
            || serviceType == ServiceType.AngularMfe
            || serviceType == ServiceType.AngularMfeRemote
            || serviceType == ServiceType.Monolithic
            || serviceType == ServiceType.Ionic;

        var manifest = new ForgeManifest
        {
            Product = vertical.ComponentPrefix.ToLowerInvariant(),
            VerticalSlug = request.VerticalSlug,
            ServiceName = request.Name,
            ServiceType = serviceType,
            ComponentPrefix = vertical.ComponentPrefix,
            CloudProvider = vertical.CloudProvider,
            LocalPort = vertical.LocalPort,
            UiTargets = uiTargets,
            GenesisModules = isBackend ? genesisModules : [],
            CanvasModules = isAngular ? canvasModules : [],
            Metadata = new ManifestMetadata
            {
                Version = request.Version,
                CreatedAtUtc = DateTimeOffset.UtcNow
            },
            Auth = request.Auth,
            Resilience = request.Resilience,
            Observability = request.Observability,
            Validation = request.Validation,
            BackgroundJobs = request.BackgroundJobs,
            Utilities = request.Utilities,
            MultiTenancy = serviceType == ServiceType.RestApi || request.MultiTenancy,
            InitialTenantId = request.InitialTenantId,
            Cognito = request.Cognito,
            Entitlements = request.Entitlements,
            Frappe = request.Frappe,
            AngularAuth = serviceType == ServiceType.Monolithic && request.AngularAuth is { } angularAuth
                ? angularAuth with
                {
                    RedirectUri = $"http://localhost:{vertical.LocalPort}/auth/callback",
                    PostLogoutRedirectUri = $"http://localhost:{vertical.LocalPort}/login",
                }
                : request.AngularAuth,
            TokenEnrichment = request.TokenEnrichment
        };

        if (isBackend && request.Database != null)
        {
            manifest = manifest with
            {
                Database = new DatabaseConfig
                {
                    Engine = request.Database.Engine,
                    Name = request.Database.Schema
                }
            };
        }

        return manifest with { UiTargets = manifest.GetEffectiveUiTargets() };
    }

    private async Task WriteGenerationLogAsync(Guid verticalId, ForgeManifest manifest, int serviceCount, bool gitHubReposCreated, CancellationToken ct = default)
    {
        var manifestJson = JsonSerializer.Serialize(manifest);
        var jsonDoc = JsonDocument.Parse(manifestJson);

        var log = new GenerationLog
        {
            Id = Guid.NewGuid(),
            VerticalId = verticalId,
            Manifest = jsonDoc,
            ServiceCount = serviceCount,
            InfrastructureDeployed = false,
            GitHubReposCreated = gitHubReposCreated,
            CreatedBy = "forge-api",
            CreatedAt = DateTime.UtcNow
        };

        db.GenerationLogs.Add(log);
        await db.SaveChangesAsync(ct);
    }

    private async Task WriteGeneratedServiceAsync(Guid verticalId, ForgeManifest manifest, string generatedBy, CancellationToken ct = default, PrintRepository? repository = null)
    {
        var manifestJson = JsonSerializer.Serialize(manifest);
        var jsonDoc = JsonDocument.Parse(manifestJson);

        db.GeneratedServices.Add(new GeneratedService
        {
            Id = Guid.NewGuid(),
            VerticalId = verticalId,
            ServiceName = manifest.ServiceName,
            ServiceType = manifest.ServiceType.ToString(),
            ManifestJson = jsonDoc,
            CloudProvider = manifest.CloudProvider,
            GeneratedAt = DateTimeOffset.UtcNow,
            GeneratedBy = generatedBy,
            RepositoryName = repository?.Name,
            RepositoryUrl = repository?.Url,
            DefaultBranch = repository?.DefaultBranch,
            BranchProtection = repository?.BranchProtection,
            PushedAt = repository is null ? null : DateTimeOffset.UtcNow,
        });

        await db.SaveChangesAsync(ct);
    }

    private async Task EnsureServiceNameAvailableAsync(Guid verticalId, string serviceName, CancellationToken ct)
    {
        var exists = await db.GeneratedServices.AnyAsync(s => s.VerticalId == verticalId && s.ServiceName == serviceName, ct);
        if (exists)
            throw new InvalidOperationException($"Service name '{serviceName}' already exists for this vertical.");
    }

    private static IReadOnlyList<GenerationArtifactResponse> BuildArtifacts(ForgeManifest manifest, byte[] zipBytes, string? error)
    {
        using var archive = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        var targets = manifest.UiTargets.Count > 0 ? manifest.UiTargets : ["backend"];

        return targets.Select(target => new GenerationArtifactResponse
        {
            Target = target,
            ServiceType = manifest.ServiceType.ToString(),
            Status = string.IsNullOrWhiteSpace(error) ? "Succeeded" : "Failed",
            Path = $"{manifest.ServiceName}/{target}",
            Files = archive.Entries.Select(entry => entry.FullName).ToList(),
            Error = error
        }).ToList();
    }
}
