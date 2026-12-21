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
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Pervaxis.Forge.Api.Infrastructure.Http;
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Services;

public sealed class GitHubDeploymentSettingsServiceTests
{
    [Fact]
    public async Task Configure_CreatesEnvironmentAndVariablesInOrder()
    {
        var handler = new RecordingHandler();
        var account = Guid.NewGuid().ToString("N");
        var credential = Guid.NewGuid().ToString("N");
        var service = CreateService(handler, credential);

        await service.ConfigureAsync("example-bff", "dev", account, "us-east-1", deployFromMain: false);

        handler.Requests.Select(r => $"{r.Method} {r.Path}").Should().Equal(
            "PUT /repos/example-org/example-bff/environments/dev",
            "POST /repos/example-org/example-bff/environments/dev/variables",
            "POST /repos/example-org/example-bff/environments/dev/variables",
            "POST /repos/example-org/example-bff/actions/variables");
        handler.Requests.Select(r => r.Authorization).Should().OnlyContain(value => value == credential);
        AssertVariable(handler.Requests[1].Body, "AWS_ACCOUNT_ID", account);
        AssertVariable(handler.Requests[2].Body, "AWS_REGION", "us-east-1");
        AssertVariable(handler.Requests[3].Body, "MAIN_ENVIRONMENT", "dev");
    }

    [Fact]
    public async Task Configure_WithDeployFromMain_ConfirmsDeploymentLast()
    {
        var handler = new RecordingHandler();
        var service = CreateService(handler, Guid.NewGuid().ToString("N"));

        await service.ConfigureAsync("example-bff", "dev", Guid.NewGuid().ToString("N"), "us-east-1", deployFromMain: true);

        handler.Requests.Should().HaveCount(5);
        handler.Requests[4].Path.Should().Be("/repos/example-org/example-bff/actions/variables");
        AssertVariable(handler.Requests[4].Body, "DEPLOY_FROM_MAIN", "true");
    }

    [Fact]
    public async Task Configure_WhenGitHubRejectsASetting_ReportsTheCreatedRepositoryAndStops()
    {
        var handler = new RecordingHandler { FailureAt = 2 };
        var service = CreateService(handler, Guid.NewGuid().ToString("N"));

        var act = () => service.ConfigureAsync("example-bff", "dev", Guid.NewGuid().ToString("N"), "us-east-1", deployFromMain: false);

        (await act.Should().ThrowAsync<PrintRepositoryException>()).Which.Message.Should().Contain("was created");
        handler.Requests.Should().HaveCount(2);
    }

    [Fact]
    public async Task Configure_WhenCredentialProviderFails_ReportsTheCreatedRepository()
    {
        var tokens = new Mock<IGitHubStudioTokenProvider>();
        tokens.Setup(t => t.GetTokenAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PrintRepositoryException("GitHub configuration unavailable."));
        var handler = new RecordingHandler();
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.invalid") };
        var service = new GitHubDeploymentSettingsService(
            new GitHubHttpClient(client), tokens.Object, Options.Create(new ForgeGitHubOptions { Organization = "example-org" }));

        var act = () => service.ConfigureAsync("example-bff", "dev", Guid.NewGuid().ToString("N"), "us-east-1", deployFromMain: false);

        (await act.Should().ThrowAsync<PrintRepositoryException>()).Which.Message.Should().Contain("was created");
        handler.Requests.Should().BeEmpty();
    }

    private static void AssertVariable(string body, string name, string value)
    {
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("name").GetString().Should().Be(name);
        json.RootElement.GetProperty("value").GetString().Should().Be(value);
    }

    private static GitHubDeploymentSettingsService CreateService(RecordingHandler handler, string credential)
    {
        var tokens = new Mock<IGitHubStudioTokenProvider>();
        tokens.Setup(t => t.GetTokenAsync(It.IsAny<CancellationToken>())).ReturnsAsync(credential);
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.invalid") };
        return new GitHubDeploymentSettingsService(
            new GitHubHttpClient(client), tokens.Object, Options.Create(new ForgeGitHubOptions { Organization = "example-org" }));
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public int FailureAt { get; init; }
        public List<(HttpMethod Method, string Path, string Body, string? Authorization)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.Method, request.RequestUri!.AbsolutePath,
                await request.Content!.ReadAsStringAsync(cancellationToken), request.Headers.Authorization?.Parameter));
            return new HttpResponseMessage(Requests.Count == FailureAt ? HttpStatusCode.Forbidden : HttpStatusCode.Created);
        }
    }
}
