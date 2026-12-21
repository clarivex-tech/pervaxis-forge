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
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;
using Xunit;
namespace Pervaxis.Forge.Api.Tests.Endpoints;
/// <summary>Account creation is gated by a recorded human approval for agents; the admin key bypasses it (#394).</summary>
public sealed class AwsAccountEndpointsTests
{
    private const string AdminKey = "aws-account-admin-key";
    private const string AgentId = "test-account-agent";
    private static readonly Guid CredentialId = Guid.Parse("ccccddddeeeeffffccccddddeeeeffff");
    private static readonly string AgentKey = $"fk_{CredentialId:N}_{new string('c', 64)}";
    private readonly Mock<IAwsAccountService> _service = new();
    private readonly Mock<IPressInfraRunService> _runs = new();

    private WebApplicationFactory<Program> BuildFactory(bool hasApproval)
    {
        var credentials = new Mock<IAgentCredentialService>();
        credentials
            .Setup(s => s.FindActiveByKeyAsync(AgentKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AgentCredential
            {
                Id = CredentialId,
                AgentId = AgentId,
                HashedKey = "ignored",
                Scopes = [ForgeScopes.Admin, ForgeScopes.Read],
                CreatedAt = DateTime.UtcNow,
            });
        var approvals = new Mock<IHumanApprovalService>();
        approvals
            .Setup(s => s.HasActiveApprovalAsync(AgentId, ForgeGatedActions.CreateAccount, "demo1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasApproval);
        _service
            .Setup(s => s.CreateAsync(It.IsAny<CreateAwsAccountRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AwsAccountRequestResponse { RequestId = "car-abcdef123456", State = "IN_PROGRESS", AccountName = "demo1-dev" });
        _runs
            .Setup(r => r.StartBootstrapAsync(It.IsAny<StartAccountBootstrapRequest>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PressInfraRunStartedResponse { RunId = 77, RequestId = "r-1", Mode = "bootstrap", Environment = "dev", RunUrl = "https://github.com/run/77" });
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
                services.RemoveAll<IAwsAccountService>();
                services.AddSingleton(_service.Object);
                services.RemoveAll<IPressInfraRunService>();
                services.AddSingleton(_runs.Object);
            });
        });
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory, string key)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("X-Api-Key", key);
        return client;
    }

    private static readonly CreateAwsAccountRequest Body = new() { VerticalSlug = "demo1", AccountName = "dev" };

    [Fact]
    public async Task Create_ByAgentWithoutApproval_Returns403_AndDoesNotCreate()
    {
        await using var factory = BuildFactory(hasApproval: false);
        using var client = Client(factory, AgentKey);

        var response = await client.PostAsJsonAsync("/api/v1/aws-accounts", Body);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        _service.Verify(s => s.CreateAsync(It.IsAny<CreateAwsAccountRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_ByAgentWithApproval_Returns202()
    {
        await using var factory = BuildFactory(hasApproval: true);
        using var client = Client(factory, AgentKey);

        var response = await client.PostAsJsonAsync("/api/v1/aws-accounts", Body);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        response.Headers.Location!.ToString().Should().Be("/api/v1/aws-accounts/requests/car-abcdef123456");
    }

    [Fact]
    public async Task Create_ByAdmin_SkipsApproval()
    {
        await using var factory = BuildFactory(hasApproval: false);
        using var client = Client(factory, AdminKey);

        var response = await client.PostAsJsonAsync("/api/v1/aws-accounts", Body);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task Create_NameInUse_Returns409()
    {
        await using var factory = BuildFactory(hasApproval: true);
        _service
            .Setup(s => s.CreateAsync(It.IsAny<CreateAwsAccountRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AwsAccountConflictException("demo1-dev"));
        using var client = Client(factory, AdminKey);

        var response = await client.PostAsJsonAsync("/api/v1/aws-accounts", Body);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private static readonly StartAccountBootstrapRequest BootstrapBody = new()
    {
        VerticalSlug = "demo1", Environment = "dev", Owner = "owner@clarivex.tech", CostCenter = "CLV-DEMO",
    };

    [Fact]
    public async Task Bootstrap_ByAgentWithoutApproval_Returns403_AndTouchesNothing()
    {
        await using var factory = BuildFactory(hasApproval: false);
        using var client = Client(factory, AgentKey);

        var response = await client.PostAsJsonAsync("/api/v1/aws-accounts/222222222222/bootstrap", BootstrapBody);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        _service.Verify(s => s.PrepareForBootstrapAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _runs.Verify(r => r.StartBootstrapAsync(It.IsAny<StartAccountBootstrapRequest>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Bootstrap_ByAdmin_MovesTheAccountThenStartsTheRun()
    {
        await using var factory = BuildFactory(hasApproval: false);
        using var client = Client(factory, AdminKey);

        var response = await client.PostAsJsonAsync("/api/v1/aws-accounts/222222222222/bootstrap", BootstrapBody);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        response.Headers.Location!.ToString().Should().Be("/api/v1/aws-accounts/bootstrap-runs/77");
        _service.Verify(s => s.PrepareForBootstrapAsync("222222222222", "demo1", It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Bootstrap_NotForgeAccount_Returns400_AndStartsNoRun()
    {
        await using var factory = BuildFactory(hasApproval: true);
        _service
            .Setup(s => s.PrepareForBootstrapAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException([new ValidationFailure("accountId", "not Forge's")]));
        using var client = Client(factory, AdminKey);

        var response = await client.PostAsJsonAsync("/api/v1/aws-accounts/222222222222/bootstrap", BootstrapBody);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        _runs.Verify(r => r.StartBootstrapAsync(It.IsAny<StartAccountBootstrapRequest>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetRequest_Unknown_Returns404()
    {
        await using var factory = BuildFactory(hasApproval: false);
        _service
            .Setup(s => s.GetRequestAsync("car-abcdef123456", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AwsAccountRequestResponse?)null);
        using var client = Client(factory, AdminKey);

        var response = await client.GetAsync("/api/v1/aws-accounts/requests/car-abcdef123456");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
