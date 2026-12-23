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
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Endpoints;

[Trait("Category", "Integration")]
public sealed class FrappeEndpointsTests
{
	private const string AdminKey = "admin-test-key-fixed";

	private WebApplicationFactory<Program> BuildFactory(
		Mock<IFrappeCloudClient>? frappeClientMock = null,
		Mock<IFrappeSecretService>? frappeSecretMock = null,
		Mock<IVerticalService>? verticalServiceMock = null)
	{
		frappeClientMock ??= new Mock<IFrappeCloudClient>();
		frappeSecretMock ??= new Mock<IFrappeSecretService>();
		verticalServiceMock ??= new Mock<IVerticalService>();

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
				services.RemoveAll<IFrappeCloudClient>();
				services.AddSingleton(frappeClientMock.Object);
				services.RemoveAll<IFrappeSecretService>();
				services.AddSingleton(frappeSecretMock.Object);
				services.RemoveAll<IVerticalService>();
				services.AddSingleton(verticalServiceMock.Object);
			});
		});
	}

	[Fact]
	public async Task CreateFrappeSite_HappyPath_Returns201AndSiteResponse()
	{
		// Arrange
		const string verticalId = "test-vertical";
		const string siteName = "mysite";
		const string expectedSiteUrl = "https://mysite.frappe.cloud";
		const string integrationEmail = $"integration-{verticalId}@forge.local";

		var verticalServiceMock = new Mock<IVerticalService>();
		verticalServiceMock
			.Setup(s => s.GetAsync(verticalId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(new VerticalResponse
			{
				Id = Guid.NewGuid(),
				Slug = verticalId,
				DisplayName = "Test Vertical",
				CloudProvider = "aws",
				SourceControl = "github",
				GitHubOrg = "test-org",
				Environments = new[] { "dev", "prod" },
				EnrolledAt = DateTimeOffset.UtcNow,
				ComponentPrefix = "test"
			});

		var frappeClientMock = new Mock<IFrappeCloudClient>();
		frappeClientMock
			.Setup(s => s.CreateSiteAsync(siteName, "Frappe Cloud", "en", It.IsAny<CancellationToken>()))
			.ReturnsAsync(new FrappeCloudSite(
				Name: siteName,
				Status: "Active",
				Domain: expectedSiteUrl,
				CreatedAt: DateTime.UtcNow,
				ModifiedAt: null));

		var integrationUser = new FrappeIntegrationUser(
			Email: integrationEmail,
			ApiKey: "test-api-key-123",
			ApiSecret: "test-api-secret-456");

		frappeClientMock
			.Setup(s => s.CreateIntegrationUserAsync(
				expectedSiteUrl,
				It.Is<FrappeIntegrationUserRequest>(r => r.Email == integrationEmail),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(integrationUser);

		var frappeSecretMock = new Mock<IFrappeSecretService>();
		frappeSecretMock
			.Setup(s => s.StoreAsync(
				verticalId,
				expectedSiteUrl,
				integrationUser.ApiKey,
				integrationUser.ApiSecret,
				It.IsAny<CancellationToken>()))
			.ReturnsAsync("arn:aws:secretsmanager:us-east-1:123456789012:secret:test");

		await using var factory = BuildFactory(frappeClientMock, frappeSecretMock, verticalServiceMock);
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
		});
		client.DefaultRequestHeaders.Add("X-API-Key", AdminKey);

		var request = new CreateFrappeSiteRequest { SiteName = siteName };

		// Act
		var response = await client.PostAsJsonAsync(
			$"/api/v1/verticals/{verticalId}/frappe-site",
			request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Created);

		var result = await response.Content.ReadFromJsonAsync<FrappeSiteResponse>();
		result.Should().NotBeNull();
		result!.SiteUrl.Should().Be(expectedSiteUrl);
		result.Status.Should().Be("Active");
		result.IntegrationUserId.Should().Be(integrationEmail);

		frappeClientMock.Verify(
			s => s.CreateSiteAsync(siteName, "Frappe Cloud", "en", It.IsAny<CancellationToken>()),
			Times.Once);
		frappeClientMock.Verify(
			s => s.CreateIntegrationUserAsync(
				expectedSiteUrl,
				It.IsAny<FrappeIntegrationUserRequest>(),
				It.IsAny<CancellationToken>()),
			Times.Once);
		frappeSecretMock.Verify(
			s => s.StoreAsync(
				verticalId,
				expectedSiteUrl,
				integrationUser.ApiKey,
				integrationUser.ApiSecret,
				It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	public async Task CreateFrappeSite_WithCustomPlan_UsesPlanAsProvided()
	{
		// Arrange
		const string verticalId = "test-vertical";
		const string siteName = "mysite";
		const string customPlan = "Professional";
		const string expectedSiteUrl = "https://mysite.frappe.cloud";

		var verticalServiceMock = new Mock<IVerticalService>();
		verticalServiceMock
			.Setup(s => s.GetAsync(verticalId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(new VerticalResponse
			{
				Id = Guid.NewGuid(),
				Slug = verticalId,
				DisplayName = "Test Vertical",
				CloudProvider = "aws",
				SourceControl = "github",
				GitHubOrg = "test-org",
				Environments = new[] { "dev", "prod" },
				EnrolledAt = DateTimeOffset.UtcNow,
				ComponentPrefix = "test"
			});

		var frappeClientMock = new Mock<IFrappeCloudClient>();
		frappeClientMock
			.Setup(s => s.CreateSiteAsync(siteName, customPlan, "en", It.IsAny<CancellationToken>()))
			.ReturnsAsync(new FrappeCloudSite(
				Name: siteName,
				Status: "Active",
				Domain: expectedSiteUrl,
				CreatedAt: DateTime.UtcNow,
				ModifiedAt: null));

		var frappeSecretMock = new Mock<IFrappeSecretService>();
		frappeSecretMock
			.Setup(s => s.StoreAsync(
				verticalId,
				It.IsAny<string>(),
				It.IsAny<string>(),
				It.IsAny<string>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync("arn:aws:secretsmanager:us-east-1:123456789012:secret:test");

		var integrationUser = new FrappeIntegrationUser(
			Email: $"integration-{verticalId}@forge.local",
			ApiKey: "api-key",
			ApiSecret: "api-secret");

		frappeClientMock
			.Setup(s => s.CreateIntegrationUserAsync(
				It.IsAny<string>(),
				It.IsAny<FrappeIntegrationUserRequest>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(integrationUser);

		await using var factory = BuildFactory(frappeClientMock, frappeSecretMock, verticalServiceMock);
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
		});
		client.DefaultRequestHeaders.Add("X-API-Key", AdminKey);

		var request = new CreateFrappeSiteRequest { SiteName = siteName, Plan = customPlan };

		// Act
		var response = await client.PostAsJsonAsync(
			$"/api/v1/verticals/{verticalId}/frappe-site",
			request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Created);

		frappeClientMock.Verify(
			s => s.CreateSiteAsync(siteName, customPlan, "en", It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	public async Task CreateFrappeSite_VerticalNotFound_Returns404()
	{
		// Arrange
		const string verticalId = "nonexistent-vertical";

		var verticalServiceMock = new Mock<IVerticalService>();
		verticalServiceMock
			.Setup(s => s.GetAsync(verticalId, It.IsAny<CancellationToken>()))
			.ReturnsAsync((VerticalResponse?)null);

		await using var factory = BuildFactory(null, null, verticalServiceMock);
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
		});
		client.DefaultRequestHeaders.Add("X-API-Key", AdminKey);

		var request = new CreateFrappeSiteRequest { SiteName = "mysite" };

		// Act
		var response = await client.PostAsJsonAsync(
			$"/api/v1/verticals/{verticalId}/frappe-site",
			request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.NotFound);
	}

	[Fact]
	public async Task CreateFrappeSite_EmptySiteName_Returns400()
	{
		// Arrange
		const string verticalId = "test-vertical";

		var verticalServiceMock = new Mock<IVerticalService>();
		verticalServiceMock
			.Setup(s => s.GetAsync(verticalId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(new VerticalResponse
			{
				Id = Guid.NewGuid(),
				Slug = verticalId,
				DisplayName = "Test Vertical",
				CloudProvider = "aws",
				SourceControl = "github",
				GitHubOrg = "test-org",
				Environments = new[] { "dev", "prod" },
				EnrolledAt = DateTimeOffset.UtcNow,
				ComponentPrefix = "test"
			});

		await using var factory = BuildFactory(null, null, verticalServiceMock);
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
		});
		client.DefaultRequestHeaders.Add("X-API-Key", AdminKey);

		var request = new CreateFrappeSiteRequest { SiteName = "" };

		// Act
		var response = await client.PostAsJsonAsync(
			$"/api/v1/verticals/{verticalId}/frappe-site",
			request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
	}

	[Fact]
	public async Task CreateFrappeSite_FrappeCloudApiError_Returns500()
	{
		// Arrange
		const string verticalId = "test-vertical";
		const string siteName = "mysite";

		var verticalServiceMock = new Mock<IVerticalService>();
		verticalServiceMock
			.Setup(s => s.GetAsync(verticalId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(new VerticalResponse
			{
				Id = Guid.NewGuid(),
				Slug = verticalId,
				DisplayName = "Test Vertical",
				CloudProvider = "aws",
				SourceControl = "github",
				GitHubOrg = "test-org",
				Environments = new[] { "dev", "prod" },
				EnrolledAt = DateTimeOffset.UtcNow,
				ComponentPrefix = "test"
			});

		var frappeClientMock = new Mock<IFrappeCloudClient>();
		frappeClientMock
			.Setup(s => s.CreateSiteAsync(
				siteName,
				"Frappe Cloud",
				"en",
				It.IsAny<CancellationToken>()))
			.ThrowsAsync(new FrappeCloudException("Frappe Cloud API error")
			{
				StatusCode = 500,
				ResponseContent = "Internal Server Error"
			});

		await using var factory = BuildFactory(frappeClientMock, null, verticalServiceMock);
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
		});
		client.DefaultRequestHeaders.Add("X-API-Key", AdminKey);

		var request = new CreateFrappeSiteRequest { SiteName = siteName };

		// Act
		var response = await client.PostAsJsonAsync(
			$"/api/v1/verticals/{verticalId}/frappe-site",
			request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
	}

	[Fact]
	public async Task CreateFrappeSite_Unauthenticated_Returns401()
	{
		// Arrange
		const string verticalId = "test-vertical";

		var verticalServiceMock = new Mock<IVerticalService>();
		verticalServiceMock
			.Setup(s => s.GetAsync(verticalId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(new VerticalResponse
			{
				Id = Guid.NewGuid(),
				Slug = verticalId,
				DisplayName = "Test Vertical",
				CloudProvider = "aws",
				SourceControl = "github",
				GitHubOrg = "test-org",
				Environments = new[] { "dev", "prod" },
				EnrolledAt = DateTimeOffset.UtcNow,
				ComponentPrefix = "test"
			});

		await using var factory = BuildFactory(null, null, verticalServiceMock);
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
		});
		// No API key provided

		var request = new CreateFrappeSiteRequest { SiteName = "mysite" };

		// Act
		var response = await client.PostAsJsonAsync(
			$"/api/v1/verticals/{verticalId}/frappe-site",
			request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
	}

	[Fact]
	public async Task CreateFrappeSite_CreateIntegrationUserFails_Returns500()
	{
		// Arrange
		const string verticalId = "test-vertical";
		const string siteName = "mysite";
		const string expectedSiteUrl = "https://mysite.frappe.cloud";

		var verticalServiceMock = new Mock<IVerticalService>();
		verticalServiceMock
			.Setup(s => s.GetAsync(verticalId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(new VerticalResponse
			{
				Id = Guid.NewGuid(),
				Slug = verticalId,
				DisplayName = "Test Vertical",
				CloudProvider = "aws",
				SourceControl = "github",
				GitHubOrg = "test-org",
				Environments = new[] { "dev", "prod" },
				EnrolledAt = DateTimeOffset.UtcNow,
				ComponentPrefix = "test"
			});

		var frappeClientMock = new Mock<IFrappeCloudClient>();
		frappeClientMock
			.Setup(s => s.CreateSiteAsync(siteName, "Frappe Cloud", "en", It.IsAny<CancellationToken>()))
			.ReturnsAsync(new FrappeCloudSite(
				Name: siteName,
				Status: "Active",
				Domain: expectedSiteUrl,
				CreatedAt: DateTime.UtcNow,
				ModifiedAt: null));

		frappeClientMock
			.Setup(s => s.CreateIntegrationUserAsync(
				It.IsAny<string>(),
				It.IsAny<FrappeIntegrationUserRequest>(),
				It.IsAny<CancellationToken>()))
			.ThrowsAsync(new FrappeCloudException("Failed to create integration user"));

		await using var factory = BuildFactory(frappeClientMock, null, verticalServiceMock);
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
		});
		client.DefaultRequestHeaders.Add("X-API-Key", AdminKey);

		var request = new CreateFrappeSiteRequest { SiteName = siteName };

		// Act
		var response = await client.PostAsJsonAsync(
			$"/api/v1/verticals/{verticalId}/frappe-site",
			request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
	}

	[Fact]
	public async Task CreateFrappeSite_StoreSecretsFails_Returns500()
	{
		// Arrange
		const string verticalId = "test-vertical";
		const string siteName = "mysite";
		const string expectedSiteUrl = "https://mysite.frappe.cloud";
		const string integrationEmail = $"integration-{verticalId}@forge.local";

		var verticalServiceMock = new Mock<IVerticalService>();
		verticalServiceMock
			.Setup(s => s.GetAsync(verticalId, It.IsAny<CancellationToken>()))
			.ReturnsAsync(new VerticalResponse
			{
				Id = Guid.NewGuid(),
				Slug = verticalId,
				DisplayName = "Test Vertical",
				CloudProvider = "aws",
				SourceControl = "github",
				GitHubOrg = "test-org",
				Environments = new[] { "dev", "prod" },
				EnrolledAt = DateTimeOffset.UtcNow,
				ComponentPrefix = "test"
			});

		var frappeClientMock = new Mock<IFrappeCloudClient>();
		frappeClientMock
			.Setup(s => s.CreateSiteAsync(siteName, "Frappe Cloud", "en", It.IsAny<CancellationToken>()))
			.ReturnsAsync(new FrappeCloudSite(
				Name: siteName,
				Status: "Active",
				Domain: expectedSiteUrl,
				CreatedAt: DateTime.UtcNow,
				ModifiedAt: null));

		var integrationUser = new FrappeIntegrationUser(
			Email: integrationEmail,
			ApiKey: "test-api-key-123",
			ApiSecret: "test-api-secret-456");

		frappeClientMock
			.Setup(s => s.CreateIntegrationUserAsync(
				expectedSiteUrl,
				It.IsAny<FrappeIntegrationUserRequest>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(integrationUser);

		var frappeSecretMock = new Mock<IFrappeSecretService>();
		frappeSecretMock
			.Setup(s => s.StoreAsync(
				verticalId,
				expectedSiteUrl,
				integrationUser.ApiKey,
				integrationUser.ApiSecret,
				It.IsAny<CancellationToken>()))
			.ThrowsAsync(new Exception("Secrets Manager error"));

		await using var factory = BuildFactory(frappeClientMock, frappeSecretMock, verticalServiceMock);
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost"),
		});
		client.DefaultRequestHeaders.Add("X-API-Key", AdminKey);

		var request = new CreateFrappeSiteRequest { SiteName = siteName };

		// Act
		var response = await client.PostAsJsonAsync(
			$"/api/v1/verticals/{verticalId}/frappe-site",
			request);

		// Assert
		response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
	}
}
