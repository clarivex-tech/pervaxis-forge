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

using System.Net;
using System.Net.Http.Json;
using Amazon.SecretsManager;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Infrastructure.Security;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Endpoints;

/// <summary>
/// Verifies that gated actions (live deploy, unenroll) fail with 403 when the calling
/// per-agent credential has no recorded human approval, and succeed (past the gate) when
/// one is present. The ForgeAdmin shared key bypasses the gate entirely.
/// </summary>
public sealed class ApprovalGateTests
{
    private const string AdminKey = "approval-gate-admin-key";
    private const string AgentId = "test-approval-agent";

    private static readonly Guid CredentialId = Guid.Parse("bbbbccccddddeeeebbbbccccddddeeee");
    private static readonly string AgentKey = $"fk_{CredentialId:N}_{new string('b', 64)}";

    private WebApplicationFactory<Program> BuildFactory(bool hasDeployApproval, bool hasUnenrollApproval, string? approvalSlug = null)
    {
        var credServiceMock = new Mock<IAgentCredentialService>();
        credServiceMock
            .Setup(s => s.FindActiveByKeyAsync(AgentKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AgentCredential
            {
                Id = CredentialId,
                AgentId = AgentId,
                HashedKey = "ignored",
                Scopes = [ForgeScopes.Deploy, ForgeScopes.Admin],
                CreatedAt = DateTime.UtcNow,
            });

        var approvalServiceMock = new Mock<IHumanApprovalService>();

        // Wire up HasActiveApprovalAsync based on test scenario
        approvalServiceMock
            .Setup(s => s.HasActiveApprovalAsync(
                AgentId,
                ForgeGatedActions.Deploy,
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, string _, string? slug, CancellationToken _) =>
                hasDeployApproval && (approvalSlug == null || approvalSlug == slug));

        approvalServiceMock
            .Setup(s => s.HasActiveApprovalAsync(
                AgentId,
                ForgeGatedActions.Unenroll,
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, string _, string? slug, CancellationToken _) =>
                hasUnenrollApproval && (approvalSlug == null || approvalSlug == slug));

        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, cfg) =>
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Forge:Authentication:Scheme"] = "ApiKey",
                    ["Forge:Authentication:ApiKey"] = AdminKey,
                    ["Forge:DataProtection:Enabled"] = "false",
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IAmazonSecretsManager>();
                services.AddSingleton(Mock.Of<IAmazonSecretsManager>());
                services.RemoveAll<IAgentCredentialService>();
                services.AddSingleton(credServiceMock.Object);
                services.RemoveAll<IHumanApprovalService>();
                services.AddSingleton(approvalServiceMock.Object);
            });
        });
    }

    private HttpClient AgentClient(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Api-Key", AgentKey);
        return client;
    }

    private HttpClient AdminClient(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Api-Key", AdminKey);
        return client;
    }

    // ── StartPressInfraRun – deploy mode ────────────────────────────────────

    [Fact]
    public async Task StartPressInfraRun_Deploy_WithoutApproval_Returns403()
    {
        await using var factory = BuildFactory(hasDeployApproval: false, hasUnenrollApproval: false);
        using var client = AgentClient(factory);

        var body = new StartPressInfraRunRequest { Mode = "deploy", Environment = "prod", CostCenter = "CLV-TEST" };

        var response = await client.PostAsJsonAsync("/api/v1/verticals/my-vertical/press-infra/runs", body);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task StartPressInfraRun_Deploy_WithApproval_IsNotForbidden()
    {
        await using var factory = BuildFactory(hasDeployApproval: true, hasUnenrollApproval: false);
        using var client = AgentClient(factory);

        var body = new StartPressInfraRunRequest { Mode = "deploy", Environment = "prod", CostCenter = "CLV-TEST" };

        var response = await client.PostAsJsonAsync("/api/v1/verticals/my-vertical/press-infra/runs", body);

        // Gate passes; downstream may return 404/503 — that is not the gate's concern.
        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task StartPressInfraRun_PlanMode_WithoutApproval_IsNotForbidden()
    {
        // Plan is a dry-run; it is NOT gated.
        await using var factory = BuildFactory(hasDeployApproval: false, hasUnenrollApproval: false);
        using var client = AgentClient(factory);

        var body = new StartPressInfraRunRequest { Mode = "plan", Environment = "dev", CostCenter = "CLV-TEST" };

        var response = await client.PostAsJsonAsync("/api/v1/verticals/my-vertical/press-infra/runs", body);

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    // ── UnenrollVertical ────────────────────────────────────────────────────

    [Fact]
    public async Task UnenrollVertical_WithoutApproval_Returns403()
    {
        await using var factory = BuildFactory(hasDeployApproval: false, hasUnenrollApproval: false);
        using var client = AgentClient(factory);

        var response = await client.DeleteAsync("/api/v1/verticals/my-vertical");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UnenrollVertical_WithApproval_IsNotForbidden()
    {
        await using var factory = BuildFactory(hasDeployApproval: false, hasUnenrollApproval: true);
        using var client = AgentClient(factory);

        var response = await client.DeleteAsync("/api/v1/verticals/my-vertical");

        // Gate passes; downstream may return 404 — that is not the gate's concern.
        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    // ── ForgeAdmin bypasses the gate ─────────────────────────────────────────

    [Fact]
    public async Task StartPressInfraRun_Deploy_AdminKey_BypassesApprovalGate()
    {
        await using var factory = BuildFactory(hasDeployApproval: false, hasUnenrollApproval: false);
        using var client = AdminClient(factory);

        var body = new StartPressInfraRunRequest { Mode = "deploy", Environment = "prod", CostCenter = "CLV-TEST" };

        var response = await client.PostAsJsonAsync("/api/v1/verticals/my-vertical/press-infra/runs", body);

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UnenrollVertical_AdminKey_BypassesApprovalGate()
    {
        await using var factory = BuildFactory(hasDeployApproval: false, hasUnenrollApproval: false);
        using var client = AdminClient(factory);

        var response = await client.DeleteAsync("/api/v1/verticals/my-vertical");

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }
}
