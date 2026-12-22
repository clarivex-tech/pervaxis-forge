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
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;
using Xunit;
namespace Pervaxis.Forge.Api.Tests.Endpoints;
/// <summary>Launch Starter Apps can start a live deploy, so agents need the deploy approval (#410).</summary>
public sealed class StarterAppsEndpointsTests
{
    private const string AdminKey = "starter-apps-admin-key";
    private const string AgentId = "test-starter-agent";
    private static readonly Guid CredentialId = Guid.Parse("ddddeeeeffff0000ddddeeeeffff0000");
    private static readonly string AgentKey = $"fk_{CredentialId:N}_{new string('d', 64)}";
    private readonly Mock<IStarterAppsLauncher> _launcher = new();

    private static readonly StarterAppsNextResponse Started = new()
    {
        Action = StarterAppsAction.StartedPlan,
        StepKey = "infrastructure",
        Status = new StarterAppsStatusResponse { VerticalSlug = "demo1", Environment = "dev", State = StarterAppsState.InProgress, Steps = [] },
    };

    private WebApplicationFactory<Program> BuildFactory(bool hasApproval, params string[] scopes)
    {
        var credentials = new Mock<IAgentCredentialService>();
        credentials
            .Setup(s => s.FindActiveByKeyAsync(AgentKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AgentCredential { Id = CredentialId, AgentId = AgentId, HashedKey = "ignored", Scopes = scopes, CreatedAt = DateTime.UtcNow });
        var approvals = new Mock<IHumanApprovalService>();
        approvals
            .Setup(s => s.HasActiveApprovalAsync(AgentId, ForgeGatedActions.Deploy, "demo1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasApproval);
        _launcher.Setup(l => l.RunNextAsync("demo1", It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(Started);
        _launcher.Setup(l => l.RunNextAsync("unknown", It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((StarterAppsNextResponse?)null);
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
                services.AddSingleton(credentials.Object);
                services.RemoveAll<IHumanApprovalService>();
                services.AddSingleton(approvals.Object);
                services.RemoveAll<IStarterAppsLauncher>();
                services.AddSingleton(_launcher.Object);
            });
        });
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory, string key)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("X-Api-Key", key);
        return client;
    }

    [Fact]
    public async Task Agent_without_the_deploy_approval_gets_403_and_nothing_runs()
    {
        await using var factory = BuildFactory(hasApproval: false, ForgeScopes.Deploy, ForgeScopes.Push);
        using var client = Client(factory, AgentKey);

        var response = await client.PostAsync("/api/v1/verticals/demo1/starter-apps/next", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        _launcher.Verify(l => l.RunNextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Agent_without_the_push_scope_gets_403()
    {
        await using var factory = BuildFactory(hasApproval: true, ForgeScopes.Deploy);
        using var client = Client(factory, AgentKey);

        var response = await client.PostAsync("/api/v1/verticals/demo1/starter-apps/next", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        _launcher.Verify(l => l.RunNextAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Agent_with_approval_and_scopes_runs_the_next_step()
    {
        await using var factory = BuildFactory(hasApproval: true, ForgeScopes.Deploy, ForgeScopes.Push);
        using var client = Client(factory, AgentKey);

        var response = await client.PostAsync("/api/v1/verticals/demo1/starter-apps/next", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Contain(StarterAppsAction.StartedPlan);
    }

    [Fact]
    public async Task Admin_skips_the_approval_and_unknown_vertical_is_404()
    {
        await using var factory = BuildFactory(hasApproval: false);
        using var client = Client(factory, AdminKey);

        (await client.PostAsync("/api/v1/verticals/demo1/starter-apps/next", null)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.PostAsync("/api/v1/verticals/unknown/starter-apps/next", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
