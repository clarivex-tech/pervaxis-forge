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
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Endpoints;

public sealed class GenerationEndpointsTests
{
	[Fact]
	public async Task GenerateRoutes_RequireAuthentication()
	{
		var key = Guid.NewGuid().ToString();
		var mockService = new Mock<IGenerationService>();
		mockService
			.Setup(s => s.ValidateAsync(It.IsAny<GenerationRequest>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new KeyNotFoundException("vertical not found"));

		await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
		{
			builder.UseEnvironment("Testing");
			builder.ConfigureAppConfiguration((_, configuration) =>
				configuration.AddInMemoryCollection(new Dictionary<string, string?>
				{
					["Forge:Authentication:Scheme"] = "ApiKey",
					["Forge:Authentication:ApiKey"] = key,
					["Forge:DataProtection:Enabled"] = "false"
				}));
			builder.ConfigureServices(services =>
			{
				services.RemoveAll<IAmazonSecretsManager>();
				services.AddSingleton(Mock.Of<IAmazonSecretsManager>());
				services.RemoveAll<IGenerationService>();
				services.AddSingleton(mockService.Object);
			});
		});
		using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
		{
			BaseAddress = new Uri("https://localhost")
		});

		var body = new GenerationRequest
		{
			VerticalSlug = "test",
			Name = "test-service",
			DisplayName = "Test",
			Description = "Test",
			Version = "1.0.0",
			Type = "RestApi"
		};

		// Unauthenticated request is rejected before reaching the handler
		(await client.PostAsJsonAsync("/api/v1/generate/validate", body)).StatusCode
			.Should().Be(HttpStatusCode.Unauthorized);

		// Authorized request passes the auth layer; service mock throws KeyNotFoundException → 404
		client.DefaultRequestHeaders.Add("X-Api-Key", key);
		(await client.PostAsJsonAsync("/api/v1/generate/validate", body)).StatusCode
			.Should().NotBe(HttpStatusCode.Unauthorized);
	}
}
