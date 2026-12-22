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

using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using Amazon.SecretsManager;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Pervaxis.Forge.Engine.Capabilities;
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
        // Agents read this to learn what Press Infra provisions; keep it in step with pervaxis-forge-infra (#373).
        var pressInfra = registry.GetProperty("infrastructure").GetProperty("press_infra");
        string[] Strings(string name) => pressInfra.GetProperty(name).EnumerateArray().Select(item => item.GetString()!).ToArray();
        Strings("built").Should().Contain(new[] { "HostingStack", "IdentityStack", "ChatStack", "FoundationStack", "DatabaseStack", "IntegrationsStack" });
        Strings("not_built").Should().NotContain(new[] { "foundation/budget", "RDS data stack", "frappe secret", "observability", "network/VPC" });
        Strings("not_built").Should().Contain("bedrock knowledge base");
        Strings("not_planned").Should().Equal("network/VPC");
        Strings("wizard_selectable").Should().ContainSingle().Which.Should().StartWith("DatabaseStack");
        Strings("cdk_flag_only").Should().HaveCount(2).And.Contain(item => item.StartsWith("FoundationStack")).And.Contain(item => item.StartsWith("IntegrationsStack"));
        pressInfra.GetProperty("observability").GetString().Should().StartWith("basic:").And.Contain("alarms").And.Contain("saved Logs Insights queries");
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

        var rest = registry.GetProperty("rest_api_capabilities").EnumerateArray().ToArray();
        var reference = rest.Single(item => item.GetProperty("id").GetString() == "reference-crud");
        var ownership = reference.GetProperty("ownership").GetString();
        ownership.Should().Be("per-user-private");
        var groups = rest.Single(item => item.GetProperty("id").GetString() == "authorization-policies")
            .GetProperty("default_groups").EnumerateArray()
            .Select(item => (Policy: item.GetProperty("policy").GetString()!, Group: item.GetProperty("group").GetString()!))
            .ToArray();
        groups.Should().BeEquivalentTo(new[] { ("AdminOnly", "Admin"), ("PlatformAdmin", "PlatformAdmin") });

        var tenantAdminApi = rest.Single(item => item.GetProperty("id").GetString() == "tenant-admin-api");
        var tenantAdminApiPolicy = tenantAdminApi.GetProperty("authorization").GetString();
        tenantAdminApiPolicy.Should().Be(RestPrintCapabilities.PlatformAdminPolicy);

        await AssertGeneratedPrintMatchesRegistry(ownership!, groups, tenantAdminApiPolicy!);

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

    private static async Task AssertGeneratedPrintMatchesRegistry(string ownership, (string Policy, string Group)[] groups, string tenantAdminApiPolicy)
    {
        var manifest = new ForgeManifest
        {
            Product = "Example",
            VerticalSlug = "example",
            ServiceName = "registry-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "ex",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = Guid.Parse("a86e30a2-bc06-4ce0-a0da-8237815f6318"),
            Cognito = new CognitoConfig { UserPoolId = "us-east-1_AbC123xyz", ClientIds = ["1h57kf5cpq17m0eml12EXAMPLE"] },
            Database = new DatabaseConfig { Engine = "PostgreSQL", Name = "registry" }
        };
        var root = Path.Combine(Path.GetTempPath(), "forge-registry-drift-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using (var zip = new ZipArchive(new MemoryStream(await new PrintGenerator().GenerateAsync(manifest, "AWS"))))
                zip.ExtractToDirectory(root);

            var source = Path.Combine(Directory.GetDirectories(Path.Combine(root, "src")).Single(), "appsettings.json");
            using var settings = JsonDocument.Parse(await File.ReadAllTextAsync(source));
            var authorization = settings.RootElement.GetProperty("Forge").GetProperty("Authorization");
            authorization.GetProperty("AdminGroup").GetString().Should().Be(groups.Single(group => group.Policy == "AdminOnly").Group);
            authorization.GetProperty("PlatformAdminGroup").GetString().Should().Be(groups.Single(group => group.Policy == "PlatformAdmin").Group);

            using (var customZip = new ZipArchive(new MemoryStream(await new PrintGenerator().GenerateAsync(
                manifest with { Cognito = manifest.Cognito! with { AdminGroup = "CustomAdmin" } }, "AWS"))))
            {
                var appsettings = customZip.Entries.Single(entry => entry.FullName.EndsWith("/appsettings.json", StringComparison.Ordinal));
                using var customSettings = await JsonDocument.ParseAsync(appsettings.Open());
                customSettings.RootElement.GetProperty("Forge").GetProperty("Authorization")
                    .GetProperty("AdminGroup").GetString().Should().Be("CustomAdmin");
            }

            var pairs = string.Join(", ", groups.Select(group =>
                $"({JsonSerializer.Serialize(group.Policy)}, {JsonSerializer.Serialize(group.Group)})"));
            var generatedTest = $$"""
                using Microsoft.AspNetCore.Authorization;
                using Microsoft.AspNetCore.Authorization.Infrastructure;
                using Pervaxis.Example.Registry.Platform.Infrastructure.Extensions;
                using Pervaxis.Example.Registry.Platform.Models.Configuration;
                using Pervaxis.Forge.Reference.Domains.Workspace.Tasks.Data.Entities;
                using Xunit;

                public sealed class RegistryContractBehaviorTests
                {
                    [Fact]
                    public void GeneratedDefaultsMatchRegistry()
                    {
                        Assert.Equal({{JsonSerializer.Serialize(ownership)}}, WorkspaceTask.Ownership);
                        Assert.Equal({{JsonSerializer.Serialize(tenantAdminApiPolicy)}}, AuthorizationPolicyExtensions.PlatformAdminPolicy);
                        var settings = new ForgeAuthorizationOptions();
                        var options = new AuthorizationOptions();
                        options.AddForgePolicies(settings, "Cognito");
                        foreach (var (name, group) in new[] { {{pairs}} })
                        {
                            var policy = Assert.IsType<AuthorizationPolicy>(options.GetPolicy(name));
                            Assert.Contains(policy.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
                            var claim = Assert.Single(policy.Requirements.OfType<ClaimsAuthorizationRequirement>());
                            Assert.Equal("cognito:groups", claim.ClaimType);
                            Assert.Equal(new[] { group }, claim.AllowedValues);
                        }
                        Assert.Equal({{JsonSerializer.Serialize(groups.Single(group => group.Policy == "AdminOnly").Group)}}, settings.AdminGroup);
                        Assert.Equal({{JsonSerializer.Serialize(groups.Single(group => group.Policy == "PlatformAdmin").Group)}}, settings.PlatformAdminGroup);
                    }

                    [Fact]
                    public void GeneratedPoliciesHonorOverrides()
                    {
                        var options = new AuthorizationOptions();
                        options.AddForgePolicies(new ForgeAuthorizationOptions
                        {
                            AdminGroup = "CustomAdmin",
                            PlatformAdminGroup = "CustomPlatformAdmin"
                        }, "Cognito");
                        var admin = Assert.Single(options.GetPolicy(AuthorizationPolicyExtensions.AdminOnlyPolicy)!.Requirements.OfType<ClaimsAuthorizationRequirement>());
                        var platform = Assert.Single(options.GetPolicy(AuthorizationPolicyExtensions.PlatformAdminPolicy)!.Requirements.OfType<ClaimsAuthorizationRequirement>());
                        Assert.Equal(new[] { "CustomAdmin" }, admin.AllowedValues);
                        Assert.Equal(new[] { "CustomPlatformAdmin" }, platform.AllowedValues);

                        var fallback = new AuthorizationOptions();
                        fallback.AddForgePolicies(new ForgeAuthorizationOptions
                        {
                            AdminGroup = " ",
                            PlatformAdminGroup = " "
                        }, "Cognito");
                        var fallbackAdmin = Assert.Single(fallback.GetPolicy(AuthorizationPolicyExtensions.AdminOnlyPolicy)!.Requirements.OfType<ClaimsAuthorizationRequirement>());
                        var fallbackPlatform = Assert.Single(fallback.GetPolicy(AuthorizationPolicyExtensions.PlatformAdminPolicy)!.Requirements.OfType<ClaimsAuthorizationRequirement>());
                        Assert.Equal(new[] { {{JsonSerializer.Serialize(groups.Single(group => group.Policy == "AdminOnly").Group)}} }, fallbackAdmin.AllowedValues);
                        Assert.Equal(new[] { {{JsonSerializer.Serialize(groups.Single(group => group.Policy == "PlatformAdmin").Group)}} }, fallbackPlatform.AllowedValues);
                    }
                }
                """;
            var tests = Directory.GetDirectories(Path.Combine(root, "tests")).Single();
            await File.WriteAllTextAsync(Path.Combine(tests, "RegistryContractBehaviorTests.cs"), generatedTest);

            var start = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var argument in new[]
            {
                "test", "--verbosity", "minimal", "--results-directory", root, "--logger", "trx;LogFileName=registry-drift.trx",
                "--filter", "FullyQualifiedName~RegistryContractBehaviorTests|FullyQualifiedName~OtherUsersAndTenants_Are404_EvenAsPlatformAdmin|FullyQualifiedName~QueriesAndWrites_IncludeTenantOwnerAndConcurrencyPredicates|FullyQualifiedName~OwnerAndCreatedAt_CannotBeReassignedEvenThroughEfState"
            })
                start.ArgumentList.Add(argument);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start generated print tests.");
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
            try { await process.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException) { process.Kill(entireProcessTree: true); throw; }
            Assert.True(process.ExitCode == 0, await output + "\n" + await error);
            var results = XDocument.Load(Path.Combine(root, "registry-drift.trx"));
            var passed = results.Descendants()
                .Where(element => element.Name.LocalName == "UnitTestResult" && (string?)element.Attribute("outcome") == "Passed")
                .Select(element => (string?)element.Attribute("testName"))
                .ToArray();
            foreach (var name in new[]
            {
                "RegistryContractBehaviorTests.GeneratedDefaultsMatchRegistry",
                "RegistryContractBehaviorTests.GeneratedPoliciesHonorOverrides",
                "WorkspaceTaskHttpTests.OtherUsersAndTenants_Are404_EvenAsPlatformAdmin",
                "WorkspaceTaskRepositoryTests.QueriesAndWrites_IncludeTenantOwnerAndConcurrencyPredicates",
                "WorkspaceTaskRepositoryTests.OwnerAndCreatedAt_CannotBeReassignedEvenThroughEfState"
            })
                Assert.Contains(passed, result => result is not null && result.EndsWith(name, StringComparison.Ordinal));
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}
