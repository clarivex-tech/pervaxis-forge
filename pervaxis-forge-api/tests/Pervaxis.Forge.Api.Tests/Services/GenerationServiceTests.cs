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

using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Services;

public sealed class GenerationServiceTests
{
    [Theory]
    [InlineData("RestApi")]
    [InlineData("Monolithic")]
    public async Task GenerateAsync_WithPressInfraIdentity_StoresResolvedSettings(string type)
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVertical("clarivolt", CreateVerticalResponse().Id);
        var tenant = Guid.NewGuid();
        var status = IdentityStatus(tenant) with { Status = type == "RestApi" ? PressInfraStatus.Onboarded : PressInfraStatus.NotOnboarded };
        var infra = new Mock<IPressInfraStatusService>(MockBehavior.Strict);
        infra.Setup(s => s.GetStatusAsync("clarivolt", "dev", It.IsAny<CancellationToken>())).ReturnsAsync(status);
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), Mock.Of<IPrintRepositoryService>(), infra.Object);
        var request = CreateRequest("clarivolt", type == "RestApi" ? "billing-service" : "billing-web") with
        {
            Type = type, PressInfraEnvironment = "dev", UsePressInfraIdentity = true,
            InitialTenantId = null, Cognito = null,
            AngularAuth = type == "Monolithic" ? new AngularAuthConfig
            {
                Provider = "Cognito", Scopes = ["openid"],
                RedirectUri = "http://localhost:4200/auth/callback", PostLogoutRedirectUri = "http://localhost:4200/login",
            } : null,
        };

        var zipBytes = await service.GenerateZipAsync(request);
        using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(zipBytes));
        if (type == "RestApi")
        {
            using var reader = new StreamReader(archive.GetEntry("src/Pervaxis.Clv.Billing/appsettings.json")!.Open());
            var settings = await reader.ReadToEndAsync();
            settings.Should().Contain("us-east-1_Example").And.Contain("exampleclient123").And.Contain("PlatformAdmin");
            settings.Should().Contain(tenant.ToString());
        }

        await service.GenerateAsync(request, "api-user");

        var json = (await fixture.Db.GeneratedServices.SingleAsync()).ManifestJson;
        var manifest = json.Deserialize<ForgeManifest>();
        manifest!.InitialTenantId.Should().Be(tenant);
        if (type == "RestApi")
        {
            manifest.Cognito!.UserPoolId.Should().Be("us-east-1_Example");
            manifest.Cognito.ClientIds.Should().Equal("exampleclient123");
            manifest.Cognito.AdminGroup.Should().Be("PlatformAdmin");
        }
        else
        {
            manifest.AngularAuth!.UserPoolId.Should().Be("us-east-1_Example");
            manifest.AngularAuth.ClientId.Should().Be("exampleclient123");
            manifest.AngularAuth.Domain.Should().Be("https://example.auth.us-east-1.amazoncognito.com");
        }
    }

    [Fact]
    public async Task GenerateZipAsync_WithMissingIdentityParameter_ReportsItsPath()
    {
        await using var fixture = await TestDb.CreateAsync();
        var status = IdentityStatus(Guid.NewGuid()) with
        {
            Parameters = IdentityStatus(Guid.NewGuid()).Parameters.Where(p => !p.Name.EndsWith("/cognito/domain")).ToArray(),
        };
        var infra = new Mock<IPressInfraStatusService>();
        infra.Setup(s => s.GetStatusAsync("clarivolt", "dev", It.IsAny<CancellationToken>())).ReturnsAsync(status);
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), Mock.Of<IPrintRepositoryService>(), infra.Object);

        await service.Invoking(s => s.GenerateZipAsync(CreateRequest("clarivolt", "billing-service") with
        {
            PressInfraEnvironment = "dev", UsePressInfraIdentity = true,
        })).Should().ThrowAsync<InvalidOperationException>().WithMessage("*/pervaxis/clarivolt/dev/cognito/domain*");
    }

    [Fact]
    public async Task GenerateZipAsync_WithoutIdentityOptIn_PreservesExistingPressInfraBehavior()
    {
        await using var fixture = await TestDb.CreateAsync();
        var infra = new Mock<IPressInfraStatusService>();
        infra.Setup(s => s.GetStatusAsync("clarivolt", "dev", It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityStatus(Guid.NewGuid()) with { Parameters = [] });
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), Mock.Of<IPrintRepositoryService>(), infra.Object);

        var result = await service.GenerateZipAsync(CreateRequest("clarivolt", "billing-service") with { PressInfraEnvironment = "dev" });

        result.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GenerateZipAsync_WithInvalidPlatformTenant_ReportsItsPath()
    {
        await using var fixture = await TestDb.CreateAsync();
        var status = IdentityStatus(Guid.Empty);
        var infra = new Mock<IPressInfraStatusService>();
        infra.Setup(s => s.GetStatusAsync("clarivolt", "dev", It.IsAny<CancellationToken>())).ReturnsAsync(status);
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), Mock.Of<IPrintRepositoryService>(), infra.Object);

        await service.Invoking(s => s.GenerateZipAsync(CreateRequest("clarivolt", "billing-service") with
        {
            PressInfraEnvironment = "dev", UsePressInfraIdentity = true,
        })).Should().ThrowAsync<InvalidOperationException>().WithMessage("*/pervaxis/clarivolt/dev/tenancy/platform-tenant-id*");
    }

    private static PressInfraStatusResponse IdentityStatus(Guid tenant) => new()
    {
        Domain = "clarivolt", Environment = "dev", Status = PressInfraStatus.Onboarded, UsageTableName = "example-usage",
        Parameters =
        [
            new("/pervaxis/clarivolt/dev/cognito/user-pool-id", "us-east-1_Example"),
            new("/pervaxis/clarivolt/dev/cognito/ui-client-id", "exampleclient123"),
            new("/pervaxis/clarivolt/dev/cognito/domain", "https://example.auth.us-east-1.amazoncognito.com"),
            new("/pervaxis/clarivolt/dev/cognito/admin-group", "PlatformAdmin"),
            new("/pervaxis/clarivolt/dev/tenancy/platform-tenant-id", tenant.ToString()),
        ],
    };

    [Theory]
    [InlineData("PostgreSQL")]
    [InlineData("postgresql")]
    public async Task GenerateZipAsync_DefaultWorkspaceSelectionIncludesModuleHistoryAndTests(string engine)
    {
        await using var fixture = await TestDb.CreateAsync();
        // Exercise the real request -> BuildManifest -> PrintGenerator path, including wizard casing.
        var request = CreateRequest("clarivolt", "billing-service") with
        {
            Database = new GenerationDatabaseConfig { Engine = engine, Schema = "billing" },
        };
        var service = CreateService(fixture.Db);
        (await service.ValidateAsync(request)).IsValid.Should().BeTrue();
        var zip = await service.GenerateZipAsync(request);
        using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(zip));
        var paths = archive.Entries.Select(entry => entry.FullName).ToArray();
        paths.Should().Contain("src/Pervaxis.Clv.Billing/Domains/Workspace/WorkspaceModule.cs");
        paths.Should().Contain("src/Pervaxis.Clv.Billing/Data/Migrations/20261120000000_AddWorkspaceTasks.cs");
        paths.Should().Contain("src/Pervaxis.Clv.Billing/Data/Migrations/20261120000000_AddWorkspaceTasks.Designer.cs");
        paths.Should().Contain("tests/Pervaxis.Clv.Billing.Tests/Domains/Workspace/Tasks/WorkspaceTaskHttpTests.cs");
        paths.Should().Contain("tests/Pervaxis.Clv.Billing.Tests/Domains/Workspace/Tasks/WorkspaceTaskRepositoryTests.cs");
        using var snapshot = new StreamReader(archive.GetEntry("src/Pervaxis.Clv.Billing/Data/Migrations/BillingServiceDbContextModelSnapshot.cs")!.Open());
        (await snapshot.ReadToEndAsync()).Should().Contain("workspace_tasks");
        using var metadata = new StreamReader(archive.GetEntry("SCAFFOLD_VERSION.md")!.Open());
        (await metadata.ReadToEndAsync()).Should().Contain("Workspace reference module enabled: `true`");
    }

    [Fact]
    public async Task TokenEnrichment_RoundTripsThroughValidationGenerationAndRegeneration()
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVerticalWithGeneratedService("clarivolt", "existing-service");
        var service = CreateService(fixture.Db);
        var request = CreateRequest("clarivolt", "identity-token-enrichment") with
        {
            Type = "IdentityTokenEnrichment", Cognito = null, GenesisModules = [], Database = null,
            TokenEnrichment = new TokenEnrichmentConfig { Region = "us-east-1", UserPoolId = "us-east-1_Example" }
        };
        (await service.ValidateAsync(request)).IsValid.Should().BeTrue();
        var result = await service.GenerateAsync(request, "api-user");
        result.ServiceName.Should().Be("identity-token-enrichment");
        var stored = await fixture.Db.GeneratedServices.SingleAsync(s => s.ServiceName == "identity-token-enrichment");
        var (zip, _) = await service.RegenerateAsync("clarivolt", stored.Id);
        using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(zip));
        using var reader = new StreamReader(archive.GetEntry("template.yaml")!.Open());
        (await reader.ReadToEndAsync()).Should().Contain("us-east-1_Example");

        var invalid = request with { TokenEnrichment = request.TokenEnrichment with { Region = "eu-west-1" } };
        (await service.ValidateAsync(invalid)).IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task GenerateAsync_RejectsDuplicateServiceNameWithinVertical()
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVerticalWithGeneratedService("clarivolt", "billing-service");

        var service = CreateService(fixture.Db);
        var request = CreateRequest("clarivolt", "billing-service");

        var action = () => service.GenerateAsync(request, "api-user");

        await action.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task ListGeneratedServicesAsync_ReturnsPersistedServices()
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVerticalWithGeneratedService("clarivolt", "billing-service");

        var service = CreateService(fixture.Db);

        var services = await service.ListGeneratedServicesAsync("clarivolt");

        services.Should().HaveCount(1);
        services[0].ServiceName.Should().Be("billing-service");
        services[0].ServiceType.Should().Be("RestApi");
        services[0].CloudProvider.Should().Be("AWS");
        services[0].GeneratedBy.Should().Be("forge-api");
    }

    [Fact]
    public async Task RegenerateAsync_RebuildsZipFromStoredManifest()
    {
        await using var fixture = await TestDb.CreateAsync();
        var serviceId = fixture.SeedVerticalWithGeneratedService("clarivolt", "billing-service");

        var service = CreateService(fixture.Db);

        var (zip, regenerated) = await service.RegenerateAsync("clarivolt", serviceId);

        zip.Should().NotBeEmpty();
        regenerated.ServiceName.Should().Be("billing-service");
        regenerated.GeneratedBy.Should().Be("forge-api");
    }

    [Fact]
    public async Task GenerateAsync_ReturnsArtifactStatusAndFiles()
    {
        await using var fixture = await TestDb.CreateAsync();

        var service = CreateService(fixture.Db);
        var request = CreateRequest("clarivolt", "claims-web");
        request = request with { Type = "Monolithic",
            Cognito = null,
            AngularAuth = new AngularAuthConfig { Provider = "Cognito", UserPoolId = "us-east-1_Example", ClientId = "exampleclient123", Domain = "https://example.auth.us-east-1.amazoncognito.com", Scopes = ["openid"], RedirectUri = "http://localhost:4200/auth/callback", PostLogoutRedirectUri = "http://localhost:4200/login" }, GenesisModules = [], UiTargets = ["web", "mobile"] };

        var result = await service.GenerateAsync(request, "api-user");

        result.Artifacts.Should().HaveCount(2);
        result.Artifacts.Should().Contain(artifact => artifact.Target == "web" && artifact.Status == "Succeeded");
        result.Artifacts.Should().Contain(artifact => artifact.Target == "mobile" && artifact.Status == "Succeeded");
        result.Artifacts[0].Files.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GenerateZipAsync_ReturnsZipBytes()
    {
        await using var fixture = await TestDb.CreateAsync();

        var service = CreateService(fixture.Db);
        var request = CreateRequest("clarivolt", "claims-web") with
        {
            Type = "Monolithic",
            Cognito = null,
            AngularAuth = new AngularAuthConfig { Provider = "Cognito", UserPoolId = "us-east-1_Example", ClientId = "exampleclient123", Domain = "https://example.auth.us-east-1.amazoncognito.com", Scopes = ["openid"], RedirectUri = "http://localhost:4200/auth/callback", PostLogoutRedirectUri = "http://localhost:4200/login" },
            UiTargets = ["web", "mobile"]
        };

        var zip = await service.GenerateZipAsync(request);

        zip.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GenerateZipAsync_AllowsDuplicateServiceNames()
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVerticalWithGeneratedService("clarivolt", "claims-web");

        var service = CreateService(fixture.Db);
        var request = CreateRequest("clarivolt", "claims-web") with
        {
            Type = "Monolithic",
            Cognito = null,
            AngularAuth = new AngularAuthConfig { Provider = "Cognito", UserPoolId = "us-east-1_Example", ClientId = "exampleclient123", Domain = "https://example.auth.us-east-1.amazoncognito.com", Scopes = ["openid"], RedirectUri = "http://localhost:4200/auth/callback", PostLogoutRedirectUri = "http://localhost:4200/login" },
            UiTargets = ["web"],
        };

        var zip = await service.GenerateZipAsync(request);

        zip.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GenerateAsync_PushesToTheStudioOrg_AndRecordsTheRepository()
    {
        await using var fixture = await TestDb.CreateAsync();

        fixture.Db.Verticals.Add(new Vertical
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Slug = "clarivolt",
            DisplayName = "Clarivolt",
            Description = "Vertical for test coverage",
            OwnerTeam = "Platform",
            OwnerEmail = "team@clarivex.tech",
            ComponentPrefix = "clv",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            SourceControlConfig = new VerticalSourceControlConfig
            {
                Platform = "GitHub",
                GitHubOrg = "clarivex-tech",
                AccessToken = "ghp_test",
                DefaultVisibility = "Private",
                DefaultBranchProtection = true
            }
        });
        await fixture.Db.SaveChangesAsync();

        var verticalService = new Mock<IVerticalService>();
        verticalService.Setup(v => v.GetAsync("clarivolt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VerticalResponse
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Slug = "clarivolt",
                DisplayName = "Clarivolt",
                CloudProvider = "AWS",
                SourceControl = "GitHub",
                GitHubOrg = "clarivex-tech",
                Environments = ["test"],
                EnrolledAt = DateTimeOffset.UtcNow,
                ComponentPrefix = "clv"
            });

        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        repositories.Setup(s => s.PublishAsync("clarivolt-ui", It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrintRepository(
                "clarivolt-ui", "https://github.com/clarivex-studio/clarivolt-ui", "develop", ["main", "develop"],
                PrintRepositoryService.ProtectionNotAvailable, ["Branch protection is not available."]));

        var service = new GenerationService(
            fixture.Db,
            verticalService.Object,
            new PrintGenerator(),
            repositories.Object);

        var request = CreateRequest("clarivolt", "intake-service-shell-d") with
        {
            Type = "AngularMfe",
            Cognito = null,
            PushToGitHub = true,
            CanvasModules = ["Settings", "Profile"]
        };

        var result = await service.GenerateAsync(request, "api-user");

        // A frontend print defaults to <vertical>-ui (spec G6).
        result.GitHubRepoUrl.Should().Be("https://github.com/clarivex-studio/clarivolt-ui");
        result.DefaultBranch.Should().Be("develop");
        result.Warnings.Should().ContainSingle();
        var saved = await fixture.Db.GeneratedServices.SingleAsync(s => s.ServiceName == "intake-service-shell-d");
        saved.RepositoryName.Should().Be("clarivolt-ui");
        saved.RepositoryUrl.Should().Be("https://github.com/clarivex-studio/clarivolt-ui");
        saved.DefaultBranch.Should().Be("develop");
        saved.BranchProtection.Should().Be("not-available");
        saved.PushedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GenerateAsync_UsesTheRequestedRepositoryName_AndRecordsNothingWhenThePushFails()
    {
        await using var fixture = await TestDb.CreateAsync();
        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        repositories.Setup(s => s.PublishAsync("loanlytic-bff", It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PrintRepositoryException("Repository clarivex-studio/loanlytic-bff already exists."));
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), repositories.Object);

        var act = () => service.GenerateAsync(
            CreateRequest("clarivolt", "billing-service") with { PushToGitHub = true, RepositoryName = " loanlytic-bff " }, "api-user");

        await act.Should().ThrowAsync<PrintRepositoryException>();
        (await fixture.Db.GeneratedServices.AnyAsync()).Should().BeFalse("a failed push must not leave a print record");
        (await fixture.Db.GenerationLogs.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task GenerateAsync_WithoutPush_DoesNotCallGitHub()
    {
        await using var fixture = await TestDb.CreateAsync();
        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), repositories.Object);

        var result = await service.GenerateAsync(CreateRequest("clarivolt", "billing-service") with { PushToGitHub = false }, "api-user");

        result.GitHubRepoUrl.Should().BeNull();
        var saved = await fixture.Db.GeneratedServices.SingleAsync();
        saved.RepositoryName.Should().BeNull();
        saved.PushedAt.Should().BeNull();
    }

    [Fact]
    public async Task GenerateAsync_WithDeploymentEnvironment_UsesStoredCloudSettingsAfterPublishing()
    {
        await using var fixture = await TestDb.CreateAsync();
        var verticalId = CreateVerticalResponse().Id;
        fixture.SeedVertical("clarivolt", verticalId);
        var account = Guid.NewGuid().ToString("N");
        var vertical = await fixture.Db.Verticals.SingleAsync();
        vertical.CloudConfig = new VerticalCloudConfig { Provider = "AWS", AwsAccountId = account, DefaultRegion = "us-east-1" };
        await fixture.Db.SaveChangesAsync();

        var sequence = new MockSequence();
        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        repositories.InSequence(sequence).Setup(s => s.PublishAsync("clarivolt-ui", It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrintRepository("clarivolt-ui", "https://example.invalid/repo", "develop", ["main", "develop"], PrintRepositoryService.ProtectionApplied, []));
        var deployment = new Mock<IGitHubDeploymentSettingsService>(MockBehavior.Strict);
        deployment.InSequence(sequence).Setup(s => s.ConfigureAsync("clarivolt-ui", "dev", account, "us-east-1", false, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), repositories.Object, null, deployment.Object);
        var request = CreateRequest("clarivolt", "example-mfe") with
        {
            Type = "AngularMfe", Cognito = null, PushToGitHub = true, DeploymentEnvironment = "dev",
            CanvasModules = ["Settings", "Profile"]
        };

        await service.GenerateAsync(request, "api-user");

        deployment.VerifyAll();
        (await fixture.Db.GeneratedServices.SingleAsync()).RepositoryName.Should().Be("clarivolt-ui");
    }

    [Fact]
    public async Task GenerateAsync_WithMissingCloudSettings_FailsBeforeCreatingARepository()
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVertical("clarivolt", CreateVerticalResponse().Id);
        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        var deployment = new Mock<IGitHubDeploymentSettingsService>(MockBehavior.Strict);
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), repositories.Object, null, deployment.Object);
        var request = CreateRequest("clarivolt", "example-mfe") with
        {
            Type = "AngularMfe", Cognito = null, PushToGitHub = true, DeploymentEnvironment = "dev",
            CanvasModules = ["Settings", "Profile"]
        };

        var act = () => service.GenerateAsync(request, "api-user");

        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Message.Should().Contain("account and region");
        repositories.VerifyNoOtherCalls();
        deployment.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GenerateAsync_WithDeployFromMain_PassesTheConfirmationToTheDeploymentSettings()
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVertical("clarivolt", CreateVerticalResponse().Id);
        var account = Guid.NewGuid().ToString("N");
        var vertical = await fixture.Db.Verticals.SingleAsync();
        vertical.CloudConfig = new VerticalCloudConfig { Provider = "AWS", AwsAccountId = account, DefaultRegion = "us-east-1" };
        await fixture.Db.SaveChangesAsync();
        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        repositories.Setup(s => s.PublishAsync("clarivolt-ui", It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrintRepository("clarivolt-ui", "https://example.invalid/repo", "develop", ["main", "develop"], PrintRepositoryService.ProtectionApplied, []));
        var deployment = new Mock<IGitHubDeploymentSettingsService>(MockBehavior.Strict);
        deployment.Setup(s => s.ConfigureAsync("clarivolt-ui", "dev", account, "us-east-1", true, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), repositories.Object, null, deployment.Object);
        var request = CreateRequest("clarivolt", "example-mfe") with
        {
            Type = "AngularMfe", Cognito = null, PushToGitHub = true, DeploymentEnvironment = "dev", DeployFromMain = true,
            CanvasModules = ["Settings", "Profile"]
        };

        await service.GenerateAsync(request, "api-user");

        deployment.VerifyAll();
    }

    [Fact]
    public async Task GenerateAsync_WithDeployFromMainButNoDeploymentEnvironment_FailsBeforeCreatingARepository()
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVertical("clarivolt", CreateVerticalResponse().Id);
        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        var deployment = new Mock<IGitHubDeploymentSettingsService>(MockBehavior.Strict);
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), repositories.Object, null, deployment.Object);
        var request = CreateRequest("clarivolt", "example-mfe") with
        {
            Type = "AngularMfe", Cognito = null, PushToGitHub = true, DeployFromMain = true,
            CanvasModules = ["Settings", "Profile"]
        };

        var act = () => service.GenerateAsync(request, "api-user");

        (await act.Should().ThrowAsync<InvalidOperationException>()).Which.Message.Should().Contain("Deploy from main");
        repositories.VerifyNoOtherCalls();
        deployment.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GenerateAsync_WithoutPush_IgnoresDeploymentEnvironment()
    {
        await using var fixture = await TestDb.CreateAsync();
        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        var deployment = new Mock<IGitHubDeploymentSettingsService>(MockBehavior.Strict);
        var service = new GenerationService(fixture.Db, CreateVerticalService(), new PrintGenerator(), repositories.Object, null, deployment.Object);

        var result = await service.GenerateAsync(
            CreateRequest("clarivolt", "billing-service") with { PushToGitHub = false, DeploymentEnvironment = "dev" }, "api-user");

        result.GitHubRepoUrl.Should().BeNull();
        repositories.VerifyNoOtherCalls();
        deployment.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ValidateAsync_DefaultsMissingMonolithTargetsToWeb()
    {
        await using var fixture = await TestDb.CreateAsync();

        var service = CreateService(fixture.Db);
        var request = CreateRequest("clarivolt", "claims-web") with
        {
            Type = "Monolithic",
            Cognito = null,
            AngularAuth = new AngularAuthConfig { Provider = "Cognito", UserPoolId = "us-east-1_Example", ClientId = "exampleclient123", Domain = "https://example.auth.us-east-1.amazoncognito.com", Scopes = ["openid"], RedirectUri = "http://localhost:4200/auth/callback", PostLogoutRedirectUri = "http://localhost:4200/login" },
            UiTargets = null!,
            GenesisModules = null!,
            CanvasModules = null!
        };

        var result = await service.ValidateAsync(request);

        result.IsValid.Should().BeTrue();
        using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(await service.GenerateZipAsync(request)));
        using var metadataReader = new StreamReader(zip.GetEntry("manifest.json")!.Open());
        using var metadata = System.Text.Json.JsonDocument.Parse(await metadataReader.ReadToEndAsync());
        metadata.RootElement.GetProperty("uiTargets").EnumerateArray().Select(t => t.GetString()).Should().Equal("web");
        using var shellReader = new StreamReader(zip.GetEntry("apps/claims-web/src/app/platform/shell/app.component.html")!.Open());
        (await shellReader.ReadToEndAsync()).Should().Contain("<p-drawer");
    }

    [Theory]
    [InlineData("Cognito")]
    public async Task AngularAuth_IsPreservedThroughGenerationAndRegeneration(string provider)
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVerticalWithGeneratedService("clarivolt", "billing-service");
        var service = CreateService(fixture.Db);
        var request = CreateRequest("clarivolt", "claims-web") with
        {
            Type = "Monolithic",
            UiTargets = ["web"],
            Cognito = null,
            AngularAuth = new AngularAuthConfig
            {
                Provider = provider, UserPoolId = "us-east-1_Example", ClientId = "exampleclient123",
                Domain = "https://example.auth.us-east-1.amazoncognito.com", Scopes = ["openid", "phone"],
                RedirectUri = "http://localhost:4200/auth/callback",
                PostLogoutRedirectUri = "http://localhost:4200/login"
            }
        };
        var preview = await service.ValidateAsync(request);
        preview.IsValid.Should().BeTrue();
        await service.GenerateAsync(request, "api-user");
        var stored = await fixture.Db.GeneratedServices.SingleAsync(s => s.ServiceName == "claims-web");
        var manifest = System.Text.Json.JsonSerializer.Deserialize<ForgeManifest>(stored.ManifestJson.RootElement.GetRawText());
        manifest!.AngularAuth!.Provider.Should().Be(provider);
        var (zip, _) = await service.RegenerateAsync("clarivolt", stored.Id);
        using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(zip));
        archive.GetEntry("apps/claims-web/src/assets/app-config.json").Should().NotBeNull();
        (archive.GetEntry("apps/claims-web/src/app/platform/core/auth/cognito-client.ts") is not null).Should().Be(provider == "Cognito");
    }

    [Fact]
    public async Task ValidateAsync_RejectsIncompleteAngularCognitoSettings()
    {
        await using var fixture = await TestDb.CreateAsync();
        var request = CreateRequest("clarivolt", "claims-web") with
        {
            Type = "Monolithic",
            Cognito = null,
            AngularAuth = new AngularAuthConfig { Provider = "Cognito" }
        };
        var result = await CreateService(fixture.Db).ValidateAsync(request);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("AngularAuth.ClientId"));
    }

    [Fact]
    public async Task RestGeneration_EnforcesMultiTenancyAndPersistsTheSuppliedTenantId()
    {
        await using var fixture = await TestDb.CreateAsync();
        var request = CreateRequest("clarivolt", "billing-service") with { MultiTenancy = false };
        await CreateService(fixture.Db).GenerateAsync(request, "api-user");
        var stored = await fixture.Db.GeneratedServices.SingleAsync();
        var manifest = System.Text.Json.JsonSerializer.Deserialize<ForgeManifest>(stored.ManifestJson.RootElement.GetRawText())!;
        manifest.MultiTenancy.Should().BeTrue();
        manifest.InitialTenantId.Should().Be(request.InitialTenantId);
    }

    [Fact]
    public async Task QuickStartAsync_GeneratesBothPrints_AndRecordsRepositories()
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVertical("clarivolt", Guid.Parse("11111111-1111-1111-1111-111111111111"));

        var verticalService = new Mock<IVerticalService>();
        verticalService.Setup(v => v.GetAsync("clarivolt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateVerticalResponse());

        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        repositories.Setup(s => s.PublishAsync("clarivolt-bff", It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrintRepository("clarivolt-bff", "https://github.com/clarivex-studio/clarivolt-bff", "develop", ["main", "develop"], PrintRepositoryService.ProtectionNotAvailable, []));
        repositories.Setup(s => s.PublishAsync("clarivolt-ui", It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrintRepository("clarivolt-ui", "https://github.com/clarivex-studio/clarivolt-ui", "develop", ["main", "develop"], PrintRepositoryService.ProtectionNotAvailable, []));

        var service = new GenerationService(fixture.Db, verticalService.Object, new PrintGenerator(), repositories.Object);

        var result = await service.QuickStartAsync("clarivolt", CreateQuickStartRequest(), "api-user");

        result.VerticalSlug.Should().Be("clarivolt");
        result.Bff.RepositoryUrl.Should().Be("https://github.com/clarivex-studio/clarivolt-bff");
        result.Bff.WasAlreadyGenerated.Should().BeFalse();
        result.Ui.RepositoryUrl.Should().Be("https://github.com/clarivex-studio/clarivolt-ui");
        result.Ui.WasAlreadyGenerated.Should().BeFalse();

        var saved = await fixture.Db.GeneratedServices.ToListAsync();
        saved.Should().HaveCount(2);
        saved.Should().Contain(s => s.ServiceName == "clarivolt-bff-service" && s.RepositoryUrl == "https://github.com/clarivex-studio/clarivolt-bff");
        saved.Should().Contain(s => s.ServiceName == "clarivolt-ui" && s.RepositoryUrl == "https://github.com/clarivex-studio/clarivolt-ui");
    }

    [Fact]
    public async Task QuickStartAsync_WhenBothAlreadyPushed_ReturnsStoredData_WithoutCallingGitHub()
    {
        await using var fixture = await TestDb.CreateAsync();
        var verticalId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        fixture.SeedVertical("clarivolt", verticalId);
        fixture.SeedGeneratedServiceWithRepo(verticalId, "clarivolt-bff-service", "https://github.com/clarivex-studio/clarivolt-bff");
        fixture.SeedGeneratedServiceWithRepo(verticalId, "clarivolt-ui", "https://github.com/clarivex-studio/clarivolt-ui");

        var verticalService = new Mock<IVerticalService>();
        verticalService.Setup(v => v.GetAsync("clarivolt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateVerticalResponse(verticalId));

        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);

        var service = new GenerationService(fixture.Db, verticalService.Object, new PrintGenerator(), repositories.Object);

        var result = await service.QuickStartAsync("clarivolt", CreateQuickStartRequest(), "api-user");

        result.Bff.RepositoryUrl.Should().Be("https://github.com/clarivex-studio/clarivolt-bff");
        result.Bff.WasAlreadyGenerated.Should().BeTrue();
        result.Ui.RepositoryUrl.Should().Be("https://github.com/clarivex-studio/clarivolt-ui");
        result.Ui.WasAlreadyGenerated.Should().BeTrue();
        repositories.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task QuickStartAsync_WhenOnlyBffAlreadyPushed_GeneratesUiOnly()
    {
        await using var fixture = await TestDb.CreateAsync();
        var verticalId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        fixture.SeedVertical("clarivolt", verticalId);
        fixture.SeedGeneratedServiceWithRepo(verticalId, "clarivolt-bff-service", "https://github.com/clarivex-studio/clarivolt-bff");

        var verticalService = new Mock<IVerticalService>();
        verticalService.Setup(v => v.GetAsync("clarivolt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateVerticalResponse(verticalId));

        var repositories = new Mock<IPrintRepositoryService>(MockBehavior.Strict);
        repositories.Setup(s => s.PublishAsync("clarivolt-ui", It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PrintRepository("clarivolt-ui", "https://github.com/clarivex-studio/clarivolt-ui", "develop", ["main", "develop"], PrintRepositoryService.ProtectionApplied, []));

        var service = new GenerationService(fixture.Db, verticalService.Object, new PrintGenerator(), repositories.Object);

        var result = await service.QuickStartAsync("clarivolt", CreateQuickStartRequest(), "api-user");

        result.Bff.WasAlreadyGenerated.Should().BeTrue();
        result.Ui.WasAlreadyGenerated.Should().BeFalse();
        result.Ui.RepositoryUrl.Should().Be("https://github.com/clarivex-studio/clarivolt-ui");
    }

    [Fact]
    public async Task QuickStartAsync_WhenVerticalNotFound_ThrowsKeyNotFoundException()
    {
        await using var fixture = await TestDb.CreateAsync();
        var verticalService = new Mock<IVerticalService>();
        verticalService.Setup(v => v.GetAsync("unknown", It.IsAny<CancellationToken>()))
            .ReturnsAsync((VerticalResponse?)null);

        var service = new GenerationService(fixture.Db, verticalService.Object, new PrintGenerator(), Mock.Of<IPrintRepositoryService>());

        await service.Invoking(s => s.QuickStartAsync("unknown", CreateQuickStartRequest(), "api-user"))
            .Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task QuickStartAsync_WhenGitHubPushFails_ThrowsAndDoesNotRecordService()
    {
        await using var fixture = await TestDb.CreateAsync();
        fixture.SeedVertical("clarivolt", Guid.Parse("11111111-1111-1111-1111-111111111111"));

        var verticalService = new Mock<IVerticalService>();
        verticalService.Setup(v => v.GetAsync("clarivolt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateVerticalResponse());

        var repositories = new Mock<IPrintRepositoryService>();
        repositories.Setup(s => s.PublishAsync("clarivolt-bff", It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PrintRepositoryException("Repository clarivex-studio/clarivolt-bff already exists."));

        var service = new GenerationService(fixture.Db, verticalService.Object, new PrintGenerator(), repositories.Object);

        await service.Invoking(s => s.QuickStartAsync("clarivolt", CreateQuickStartRequest(), "api-user"))
            .Should().ThrowAsync<PrintRepositoryException>();

        (await fixture.Db.GeneratedServices.AnyAsync()).Should().BeFalse("a failed push must not leave a print record");
    }

    private static QuickStartRequest CreateQuickStartRequest() => new()
    {
        Cognito = new CognitoConfig
        {
            UserPoolId = "us-east-1_ExampleXYZ",
            ClientIds = ["exampleclient123456789"],
            AdminGroup = "PlatformAdmins"
        },
        InitialTenantId = Guid.Parse("3f2b8c1e-6a4d-4e2f-9b1a-7c5d8e9f0a1b"),
        DatabaseSchema = "clarivolt",
        CognitoDomain = "https://clarivolt.auth.us-east-1.amazoncognito.com"
    };

    private static GenerationService CreateService(ForgeDbContext db) =>
        new(db, CreateVerticalService(), new PrintGenerator(), Mock.Of<IPrintRepositoryService>());

    private static IVerticalService CreateVerticalService()
    {
        var verticalService = new Mock<IVerticalService>();
        verticalService.Setup(v => v.GetAsync("clarivolt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateVerticalResponse());

        return verticalService.Object;
    }

    private static VerticalResponse CreateVerticalResponse(Guid? id = null) => new()
    {
        Id = id ?? Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Slug = "clarivolt",
        DisplayName = "Clarivolt",
        CloudProvider = "AWS",
        SourceControl = "GitHub",
        GitHubOrg = "clarivex-tech",
        Environments = ["test"],
        EnrolledAt = DateTimeOffset.UtcNow,
        ComponentPrefix = "clv"
    };

    private static GenerationRequest CreateRequest(string verticalSlug, string name) => new()
    {
        VerticalSlug = verticalSlug,
        Name = name,
        DisplayName = "Billing Service",
        Description = "Billing scaffold",
        Version = "1.0.0",
        Type = "RestApi",
        InitialTenantId = Guid.Parse("3f2b8c1e-6a4d-4e2f-9b1a-7c5d8e9f0a1b"),
        Cognito = new CognitoConfig { UserPoolId = "us-east-1_Example", ClientIds = ["exampleclient123"] },
        GenesisModules = ["Messaging"],
        Database = new GenerationDatabaseConfig
        {
            Engine = "PostgreSQL",
            Schema = "billing"
        },
        Metadata = new GenerationMetadata()
    };

    private sealed class TestDb : IAsyncDisposable
    {
        public ForgeDbContext Db { get; }

        private TestDb(ForgeDbContext db)
        {
            Db = db;
        }

        public static async Task<TestDb> CreateAsync()
        {
            var options = new DbContextOptionsBuilder<ForgeDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var db = new ForgeDbContext(options);
            await db.Database.EnsureCreatedAsync();

            return new TestDb(db);
        }

        public Guid SeedVerticalWithGeneratedService(string slug, string serviceName)
        {
            var verticalId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            Db.Verticals.Add(new Vertical
            {
                Id = verticalId,
                Slug = slug,
                DisplayName = "Clarivolt",
                OwnerTeam = "Platform",
                OwnerEmail = "team@clarivex.tech",
                ComponentPrefix = "clv",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });

            Db.GeneratedServices.Add(new GeneratedService
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                VerticalId = verticalId,
                ServiceName = serviceName,
                ServiceType = "RestApi",
                ManifestJson = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(new ForgeManifest
                {
                    Product = "clv",
                    VerticalSlug = slug,
                    ServiceName = serviceName,
                    ServiceType = Pervaxis.Forge.Engine.Manifest.ServiceType.RestApi,
                    MultiTenancy = true,
                    InitialTenantId = Guid.Parse("3f2b8c1e-6a4d-4e2f-9b1a-7c5d8e9f0a1b"),
                    Database = new DatabaseConfig { Engine = "postgresql" },
                    Cognito = new CognitoConfig { UserPoolId = "us-east-1_Example", ClientIds = ["exampleclient123"] },
                    ComponentPrefix = "clv",
                    CloudProvider = "AWS",
                    GenesisModules = ["Messaging"],
                    CanvasModules = [],
                    Metadata = new ManifestMetadata
                    {
                        Version = "1.0.0",
                        CreatedAtUtc = new DateTimeOffset(2026, 5, 15, 0, 0, 0, TimeSpan.Zero)
                    }
                })),
                CloudProvider = "AWS",
                GeneratedAt = DateTimeOffset.UtcNow,
                GeneratedBy = "forge-api"
            });

            Db.SaveChanges();
            return Guid.Parse("22222222-2222-2222-2222-222222222222");
        }

        public void SeedVertical(string slug, Guid verticalId)
        {
            Db.Verticals.Add(new Vertical
            {
                Id = verticalId,
                Slug = slug,
                DisplayName = "Clarivolt",
                OwnerTeam = "Platform",
                OwnerEmail = "team@clarivex.tech",
                ComponentPrefix = "clv",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            Db.SaveChanges();
        }

        public void SeedGeneratedServiceWithRepo(Guid verticalId, string serviceName, string repositoryUrl)
        {
            Db.GeneratedServices.Add(new GeneratedService
            {
                Id = Guid.NewGuid(),
                VerticalId = verticalId,
                ServiceName = serviceName,
                ServiceType = "RestApi",
                ManifestJson = System.Text.Json.JsonDocument.Parse("{}"),
                CloudProvider = "AWS",
                GeneratedAt = DateTimeOffset.UtcNow,
                GeneratedBy = "forge-api",
                RepositoryName = serviceName,
                RepositoryUrl = repositoryUrl,
                DefaultBranch = "develop",
                BranchProtection = "not-available",
                PushedAt = DateTimeOffset.UtcNow
            });
            Db.SaveChanges();
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
        }
    }
}
