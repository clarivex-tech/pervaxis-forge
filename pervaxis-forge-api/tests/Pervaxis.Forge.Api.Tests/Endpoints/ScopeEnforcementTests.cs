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
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Endpoints;

/// <summary>
/// Verifies that the forge.read / forge.generate / forge.push / forge.deploy / forge.admin
/// authorization policies are enforced per endpoint.  Each test supplies a per-agent credential
/// with one specific scope and asserts the response code for a representative endpoint.
/// The admin key (forge-admin role) bypasses all scope checks.
/// </summary>
public sealed class ScopeEnforcementTests
{
    private const string AdminKey = "scope-tests-admin-key";

    // A valid per-agent key for a credential that carries exactly one scope
    private static readonly Guid AgentId = Guid.Parse("aaaabbbbccccddddaaaabbbbccccdddd");
    private static readonly string AgentKey = $"fk_{AgentId:N}_{new string('a', 64)}";

    private WebApplicationFactory<Program> BuildFactory(string[] agentScopes)
    {
        var credServiceMock = new Mock<IAgentCredentialService>();
        credServiceMock
            .Setup(s => s.FindActiveByKeyAsync(AgentKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AgentCredential
            {
                Id = AgentId,
                AgentId = "scope-test-agent",
                HashedKey = "ignored",
                Scopes = agentScopes,
                CreatedAt = DateTime.UtcNow,
            });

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

    // ── forge.read ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GetCapabilities_WithReadScope_IsNotForbidden()
    {
        await using var factory = BuildFactory(["read"]);
        using var client = AgentClient(factory);

        var response = await client.GetAsync("/api/v1/capabilities");

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetCapabilities_WithGenerateScope_Returns403()
    {
        await using var factory = BuildFactory(["generate"]);
        using var client = AgentClient(factory);

        var response = await client.GetAsync("/api/v1/capabilities");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ListVerticals_WithReadScope_IsNotForbidden()
    {
        await using var factory = BuildFactory(["read"]);
        using var client = AgentClient(factory);

        var response = await client.GetAsync("/api/v1/verticals");

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ListVerticals_WithAdminScope_Returns403()
    {
        // admin scope does not grant read access
        await using var factory = BuildFactory(["admin"]);
        using var client = AgentClient(factory);

        var response = await client.GetAsync("/api/v1/verticals");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── forge.generate ──────────────────────────────────────────────────────

    [Fact]
    public async Task GenerateZip_WithGenerateScope_IsNotForbidden()
    {
        await using var factory = BuildFactory(["generate"]);
        using var client = AgentClient(factory);

        var body = new GenerationRequest
        {
            VerticalSlug = "test", Name = "svc", DisplayName = "Svc",
            Description = "d", Version = "1.0.0", Type = "RestApi"
        };

        var response = await client.PostAsJsonAsync("/api/v1/generate/zip", body);

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GenerateZip_WithReadScope_Returns403()
    {
        await using var factory = BuildFactory(["read"]);
        using var client = AgentClient(factory);

        var body = new GenerationRequest
        {
            VerticalSlug = "test", Name = "svc", DisplayName = "Svc",
            Description = "d", Version = "1.0.0", Type = "RestApi"
        };

        var response = await client.PostAsJsonAsync("/api/v1/generate/zip", body);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── forge.push ──────────────────────────────────────────────────────────

    [Fact]
    public async Task GenerateSingle_WithPushScope_IsNotForbidden()
    {
        await using var factory = BuildFactory(["push"]);
        using var client = AgentClient(factory);

        var body = new GenerationRequest
        {
            VerticalSlug = "test", Name = "svc", DisplayName = "Svc",
            Description = "d", Version = "1.0.0", Type = "RestApi"
        };

        var response = await client.PostAsJsonAsync("/api/v1/generate", body);

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GenerateSingle_WithGenerateScope_Returns403()
    {
        // generate scope does not grant access to the push-capable endpoint
        await using var factory = BuildFactory(["generate"]);
        using var client = AgentClient(factory);

        var body = new GenerationRequest
        {
            VerticalSlug = "test", Name = "svc", DisplayName = "Svc",
            Description = "d", Version = "1.0.0", Type = "RestApi"
        };

        var response = await client.PostAsJsonAsync("/api/v1/generate", body);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── forge.deploy ────────────────────────────────────────────────────────

    [Fact]
    public async Task StartPressInfraRun_WithDeployScope_IsNotForbidden()
    {
        await using var factory = BuildFactory(["deploy"]);
        using var client = AgentClient(factory);

        var body = new StartPressInfraRunRequest { Mode = "plan", Environment = "dev", CostCenter = "CLV-TEST" };

        var response = await client.PostAsJsonAsync("/api/v1/verticals/test-slug/press-infra/runs", body);

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task StartPressInfraRun_WithReadScope_Returns403()
    {
        await using var factory = BuildFactory(["read"]);
        using var client = AgentClient(factory);

        var body = new StartPressInfraRunRequest { Mode = "plan", Environment = "dev", CostCenter = "CLV-TEST" };

        var response = await client.PostAsJsonAsync("/api/v1/verticals/test-slug/press-infra/runs", body);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── forge.admin ─────────────────────────────────────────────────────────

    [Fact]
    public async Task EnrollVertical_WithAdminScope_IsNotForbidden()
    {
        await using var factory = BuildFactory(["admin"]);
        using var client = AgentClient(factory);

        // Authorization is checked before parameter binding — body content does not affect the 403 decision.
        var response = await client.PostAsync("/api/v1/verticals",
            new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task EnrollVertical_WithReadScope_Returns403()
    {
        await using var factory = BuildFactory(["read"]);
        using var client = AgentClient(factory);

        var response = await client.PostAsync("/api/v1/verticals",
            new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── Admin key bypasses all scopes ────────────────────────────────────────

    [Theory]
    [InlineData("GET", "/api/v1/capabilities")]
    [InlineData("GET", "/api/v1/verticals")]
    public async Task AdminKey_BypassesScopeChecks_ForReadEndpoints(string method, string url)
    {
        await using var factory = BuildFactory([]);
        using var client = AdminClient(factory);

        var request = new HttpRequestMessage(new HttpMethod(method), url);
        var response = await client.SendAsync(request);

        // Admin key (forge-admin role) is never 401 or 403
        response.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }
}
