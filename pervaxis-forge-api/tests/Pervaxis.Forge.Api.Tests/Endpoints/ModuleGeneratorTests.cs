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
using System.IO.Compression;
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
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Contracts;
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Endpoints;

public sealed class ModuleGeneratorTests
{
    private static GenerateModuleRequest SampleRequest() => new()
    {
        ModuleName = "Invoice",
        Vertical = "test-vertical",
        Fields =
        [
            new ModuleField { Name = "description", Type = "string", IsRequired = true, MaxLength = 200 },
            new ModuleField { Name = "amount", Type = "decimal", IsRequired = true },
        ],
    };

    private static List<string> EntryNames(byte[] zip)
    {
        using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        return archive.Entries.Select(e => e.FullName).ToList();
    }

    [Fact]
    public async Task Bff_generation_returns_a_zip_with_the_module_files_and_caches_the_contract()
    {
        var contracts = new ModuleGeneratorContractService();
        var bff = new BffModuleGeneratorService(contracts);

        var zip = await bff.GenerateBffModuleAsync(SampleRequest());

        var names = EntryNames(zip);
        names.Should().NotBeEmpty();
        names.Should().Contain(n => n.EndsWith(".cs", StringComparison.Ordinal));
        contracts.GetContract("Invoice").Should().NotBeNull();
    }

    [Fact]
    public async Task Ui_generation_uses_the_cached_contract_and_returns_ui_files()
    {
        var contracts = new ModuleGeneratorContractService();
        var request = SampleRequest();
        await new BffModuleGeneratorService(contracts).GenerateBffModuleAsync(request);
        var contract = contracts.GetContract("Invoice")!;

        var zip = await new UiModuleGeneratorService().GenerateUiModuleAsync(
            request.ModuleName, request.Vertical, request.Fields, contract);

        var names = EntryNames(zip);
        names.Should().Contain("ui/domains/invoices/domain.json");
        names.Should().Contain("ui/domains/invoices/routes.ts");
        names.Should().Contain("ui/domains/invoices/invoice/api/invoice.api.ts");
        names.Should().Contain("ui/domains/invoices/invoice/state/invoice.state.ts");

        using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        foreach (var entry in archive.Entries)
        {
            using var reader = new StreamReader(entry.Open());
            var content = reader.ReadToEnd();
            content.Should().NotContain("{{ module_name", $"{entry.FullName} must not contain unrendered template tokens");
            content.Should().NotContain("__NG_", $"{entry.FullName} must not contain unrestored placeholders");
            content.Should().NotContain("@@", $"{entry.FullName} must not contain doubled @ (broken Angular imports)");
        }
    }

    [Fact]
    public async Task Bff_generation_rejects_a_request_with_no_fields()
    {
        var bff = new BffModuleGeneratorService(new ModuleGeneratorContractService());
        var request = SampleRequest() with { Fields = [] };

        var act = () => bff.GenerateBffModuleAsync(request);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    private static HttpClient AuthenticatedClient(string? key)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, cfg) =>
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Forge:Authentication:Scheme"] = "ApiKey",
                    ["Forge:Authentication:ApiKey"] = "module-generator-admin-key",
                    ["Forge:DataProtection:Enabled"] = "false",
                }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IAmazonSecretsManager>();
                services.AddSingleton(Mock.Of<IAmazonSecretsManager>());
            });
        });
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        if (key is not null)
        {
            client.DefaultRequestHeaders.Add("X-Api-Key", key);
        }

        return client;
    }

    [Fact]
    public async Task Generate_endpoint_returns_a_zip_with_bff_and_ui_files()
    {
        var client = AuthenticatedClient("module-generator-admin-key");

        var response = await client.PostAsJsonAsync("/api/v1/module-generator/generate", SampleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentDisposition?.FileName.Should().Be("module-invoice.zip");
        var names = EntryNames(await response.Content.ReadAsByteArrayAsync());
        names.Should().Contain(n => n.StartsWith("bff/", StringComparison.Ordinal));
        names.Should().Contain(n => n.StartsWith("ui/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Generate_endpoint_requires_authentication()
    {
        var client = AuthenticatedClient(null);

        var response = await client.PostAsJsonAsync("/api/v1/module-generator/generate", SampleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}