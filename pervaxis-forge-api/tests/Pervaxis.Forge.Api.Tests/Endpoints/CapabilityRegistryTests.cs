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
using System.Text.Json;
using Amazon.SecretsManager;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.Modules;
using Xunit;
using Xunit.Sdk;

namespace Pervaxis.Forge.Api.Tests.Endpoints;

public sealed class CapabilityRegistryTests
{
    [Fact]
    public async Task Registry_UsesFallbackAuthorizationAndReturnsApexShape()
    {
        var key = Guid.NewGuid().ToString();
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
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        (await client.GetAsync("/api/v1/capability-registry")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        client.DefaultRequestHeaders.Add("X-Api-Key", key);
        using var response = await client.GetAsync("/api/v1/capability-registry");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var registry = await response.Content.ReadFromJsonAsync<JsonElement>();
        registry.GetProperty("meta").GetProperty("schema_version").GetString().Should().Be("1.0");
        foreach (var section in new[] { "service_types", "hard_rules", "rest_api_capabilities", "genesis_modules", "canvas_modules", "known_issues", "unverified_areas", "roadmap" })
            registry.GetProperty(section).ValueKind.Should().Be(JsonValueKind.Array);
        registry.GetProperty("infrastructure").GetProperty("press_infra").GetProperty("built").ValueKind.Should().Be(JsonValueKind.Array);
        registry.GetProperty("forge_api").GetProperty("endpoints").ValueKind.Should().Be(JsonValueKind.Array);
        registry.GetProperty("genesis_note").ValueKind.Should().Be(JsonValueKind.String);

        var serviceTypes = registry.GetProperty("service_types").EnumerateArray().ToArray();
        var types = serviceTypes.Where(item => item.TryGetProperty("forge_type", out _))
            .Select(item => item.GetProperty("forge_type").GetString()).ToArray();
        types.Should().BeEquivalentTo(Enum.GetValues<ServiceType>().Distinct().Select(type => type.ToString()));
        var generator = new PrintGenerator();
        foreach (var type in new[] { ServiceType.Worker, ServiceType.ScheduledJob, ServiceType.Library })
        {
            serviceTypes.Single(item => item.TryGetProperty("forge_type", out var name) && name.GetString() == type.ToString())
                .GetProperty("status").GetString().Should().Be("unsupported");
            var manifest = new ForgeManifest
            {
                Product = "Example",
                VerticalSlug = "example",
                ServiceName = "example",
                ServiceType = type,
                ComponentPrefix = "ex",
                CloudProvider = "AWS"
            };
            await generator.Invoking(instance => instance.GenerateAsync(manifest, "AWS"))
                .Should().ThrowAsync<InvalidOperationException>().WithMessage("*Unsupported service type*");
        }
        var genesis = registry.GetProperty("genesis_modules").EnumerateArray()
            .Select(item => item.GetProperty("id").GetString()).ToArray();
        AssertRegistryMatchesCatalog(genesis, GenesisModules.GetAll().Select(module => module.Id));
        var canvas = registry.GetProperty("canvas_modules").EnumerateArray().Select(item => item.GetString()).ToArray();
        AssertRegistryMatchesCatalog(canvas, CanvasModules.GetAll().Select(module => module.Id));

        var existing = await client.GetFromJsonAsync<JsonElement>("/api/v1/capabilities");
        existing.TryGetProperty("uiTargets", out _).Should().BeTrue();
        existing.TryGetProperty("meta", out _).Should().BeFalse();
    }

    [Fact]
    public void RegistryCatalogCheck_FailsForNewModuleWithoutEntry()
    {
        Action check = () => AssertRegistryMatchesCatalog(["existing"], ["existing", "new-module"]);

        check.Should().Throw<XunitException>().WithMessage("*new-module*");
        AssertRegistryMatchesCatalog(["existing", "new-module"], ["existing", "new-module"]);
    }

    private static void AssertRegistryMatchesCatalog(IEnumerable<string?> registry, IEnumerable<string> catalog) =>
        registry.Should().BeEquivalentTo(catalog);
}
