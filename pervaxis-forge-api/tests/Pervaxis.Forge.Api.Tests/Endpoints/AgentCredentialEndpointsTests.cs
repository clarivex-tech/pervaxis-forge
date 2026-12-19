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
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Endpoints;

public sealed class AgentCredentialEndpointsTests
{
    private const string AdminKey = "admin-test-key-fixed";

    // A valid fk_... key (100 chars) used to simulate an authenticated per-agent caller.
    private static readonly Guid AgentCredentialId = Guid.Parse("aaaabbbbccccddddaaaabbbbccccdddd");
    private static readonly string AgentKey =
        $"fk_{AgentCredentialId:N}_{new string('a', 64)}";

    private WebApplicationFactory<Program> BuildFactory(Mock<IAgentCredentialService>? credServiceMock = null)
    {
        credServiceMock ??= new Mock<IAgentCredentialService>();

        // Any fk_... key that matches AgentKey returns a live (non-admin) agent credential.
        credServiceMock
            .Setup(s => s.FindActiveByKeyAsync(AgentKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AgentCredential
            {
                Id = AgentCredentialId,
                AgentId = "apex-agent",
                HashedKey = "ignored-in-this-path",
                Scopes = ["read"],
                CreatedAt = DateTime.UtcNow,
            });

        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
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

    [Fact]
    public async Task CreateCredential_Unauthenticated_Returns401()
    {
        await using var factory = BuildFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });

        var response = await client.PostAsJsonAsync("/api/v1/agent-credentials",
            new CreateAgentCredentialRequest { AgentId = "test-agent" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateCredential_WithAdminKey_Returns201AndKey()
    {
        var mock = new Mock<IAgentCredentialService>();
        var newId = Guid.NewGuid();
        var expectedKey = $"fk_{newId:N}_{new string('b', 64)}";
        mock.Setup(s => s.CreateAsync("apex-agent", It.IsAny<string[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new AgentCredential
            {
                Id = newId,
                AgentId = "apex-agent",
                HashedKey = "hash",
                Scopes = ["read"],
                CreatedAt = DateTime.UtcNow,
            }, expectedKey));

        await using var factory = BuildFactory(mock);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Api-Key", AdminKey);

        var response = await client.PostAsJsonAsync("/api/v1/agent-credentials",
            new CreateAgentCredentialRequest { AgentId = "apex-agent", Scopes = ["read"] });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<AgentCredentialCreatedResponse>();
        body.Should().NotBeNull();
        body!.Key.Should().Be(expectedKey);
        body.AgentId.Should().Be("apex-agent");
    }

    [Fact]
    public async Task CreateCredential_WithAgentKey_Returns403()
    {
        // Per-agent credentials must not be able to create credentials — forge-admin role required.
        await using var factory = BuildFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Api-Key", AgentKey);

        var response = await client.PostAsJsonAsync("/api/v1/agent-credentials",
            new CreateAgentCredentialRequest { AgentId = "rogue-agent" });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RevokeCredential_Unauthenticated_Returns401()
    {
        await using var factory = BuildFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });

        var response = await client.DeleteAsync($"/api/v1/agent-credentials/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RevokeCredential_WithAdminKey_Returns200()
    {
        var targetId = Guid.NewGuid();
        var mock = new Mock<IAgentCredentialService>();
        mock.Setup(s => s.RevokeAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await using var factory = BuildFactory(mock);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Api-Key", AdminKey);

        var response = await client.DeleteAsync($"/api/v1/agent-credentials/{targetId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RevokeCredential_WithAgentKey_Returns403()
    {
        // Per-agent credentials must not be able to revoke credentials — forge-admin role required.
        await using var factory = BuildFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Api-Key", AgentKey);

        var response = await client.DeleteAsync($"/api/v1/agent-credentials/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RevokeCredential_NonExistentId_Returns404()
    {
        var targetId = Guid.NewGuid();
        var mock = new Mock<IAgentCredentialService>();
        mock.Setup(s => s.RevokeAsync(targetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await using var factory = BuildFactory(mock);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Api-Key", AdminKey);

        var response = await client.DeleteAsync($"/api/v1/agent-credentials/{targetId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateCredential_WithUnknownScope_Returns400()
    {
        await using var factory = BuildFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Api-Key", AdminKey);

        var response = await client.PostAsJsonAsync("/api/v1/agent-credentials",
            new CreateAgentCredentialRequest { AgentId = "apex-agent", Scopes = ["read", "fly"] });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("read")]
    [InlineData("generate")]
    [InlineData("push")]
    [InlineData("deploy")]
    [InlineData("admin")]
    public async Task CreateCredential_WithKnownScope_DoesNotRejectScope(string scope)
    {
        var mock = new Mock<IAgentCredentialService>();
        var newId = Guid.NewGuid();
        mock.Setup(s => s.CreateAsync(It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new AgentCredential
            {
                Id = newId,
                AgentId = "apex-agent",
                HashedKey = "hash",
                Scopes = [scope],
                CreatedAt = DateTime.UtcNow,
            }, $"fk_{newId:N}_{new string('c', 64)}"));

        await using var factory = BuildFactory(mock);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });
        client.DefaultRequestHeaders.Add("X-Api-Key", AdminKey);

        var response = await client.PostAsJsonAsync("/api/v1/agent-credentials",
            new CreateAgentCredentialRequest { AgentId = "apex-agent", Scopes = [scope] });

        // 201 means scope was accepted (not rejected with 422)
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
