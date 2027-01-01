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
using Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Endpoints;

public sealed class ModuleGeneratorTests
{
    private const string ApiKey = "module-generator-admin-key";

    private static GenerateModuleRequest SampleRequest(bool includeStatus = true) => new()
    {
        ModuleName = "Invoice",
        Vertical = "test-vertical",
        IncludeStatus = includeStatus,
        Fields =
        [
            new ModuleField { Name = "invoiceNumber", Type = "string", IsRequired = true, MaxLength = 50 },
            new ModuleField { Name = "customerName", Type = "string", IsRequired = true, MaxLength = 150 },
            new ModuleField { Name = "amount", Type = "decimal", IsRequired = true, MinValue = 0.01m },
            new ModuleField { Name = "dueDate", Type = "date", IsRequired = false },
            new ModuleField { Name = "notes", Type = "string", MaxLength = 500 },
        ],
    };

    private static async Task<Dictionary<string, string>> GenerateAsync(GenerateModuleRequest request)
    {
        var model = new TemplateModelBuilder().Build(request);
        var bff = new BffModuleGeneratorService();
        var contract = bff.BuildContract(model);
        var bffZip = await bff.GenerateBffModuleAsync(model, contract);
        var uiZip = await new UiModuleGeneratorService().GenerateUiModuleAsync(model, contract);
        return Read(bffZip).Concat(Read(uiZip)).ToDictionary(e => e.Key, e => e.Value);
    }

    private static Dictionary<string, string> Read(byte[] zip)
    {
        using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        return archive.Entries.ToDictionary(e => e.FullName, e =>
        {
            using var reader = new StreamReader(e.Open());
            return reader.ReadToEnd();
        });
    }

    [Fact]
    public async Task Entered_fields_reach_the_model_dtos_validators_sql_and_ui()
    {
        var files = await GenerateAsync(SampleRequest());

        var entity = files["bff/domains/invoices/Models/Invoice.cs"];
        entity.Should().Contain("required string InvoiceNumber");
        entity.Should().Contain("required decimal Amount");
        entity.Should().Contain("DateTime? DueDate");
        entity.Should().Contain("string? Notes");

        files["bff/domains/invoices/Contracts/CreateInvoiceDto.cs"].Should().Contain("CustomerName");
        files["bff/domains/invoices/Validators/CreateInvoiceValidator.cs"]
            .Should().Contain("RuleFor(x => x.InvoiceNumber)")
            .And.Contain("MaximumLength(50)")
            .And.Contain("GreaterThanOrEqualTo(0.01m)");
        files["bff/domains/invoices/Sql/001_create_invoices.sql"]
            .Should().Contain("invoice_number varchar(50) NOT NULL")
            .And.Contain("amount numeric(18,2) NOT NULL")
            .And.Contain("due_date date,");
        files["ui/domains/invoices/invoice/contracts/invoice.model.ts"]
            .Should().Contain("invoiceNumber: string;")
            .And.Contain("dueDate: string | null;");
        files["ui/domains/invoices/invoice/pages/invoice-list/invoice-list.component.html"].Should().Contain("item.customerName");
    }

    [Fact]
    public async Task Output_uses_a_vertical_namespace_and_no_leftover_template_tokens()
    {
        var files = await GenerateAsync(SampleRequest());

        files["bff/domains/invoices/Models/Invoice.cs"].Should().Contain("namespace Pervaxis.TestVertical.Domains.Invoices.Models;");
        foreach (var (path, content) in files)
        {
            content.Should().NotContain("Perpaxis", $"{path} must not contain the old misspelled namespace");
            content.Should().NotContain("{{ module_name", $"{path} must not contain unrendered tokens");
            content.Should().NotContain("{%", $"{path} must not contain unrendered tags");
            content.Should().NotContain("__NG_", $"{path} must not contain unrestored placeholders");
            content.Should().NotContain("@@", $"{path} must not contain doubled @");
        }
    }

    [Fact]
    public async Task Ui_output_is_the_twenty_file_blueprint_and_eighteen_without_status()
    {
        var withStatus = await GenerateAsync(SampleRequest());
        withStatus.Keys.Count(k => k.StartsWith("ui/", StringComparison.Ordinal)).Should().Be(20);

        var withoutStatus = await GenerateAsync(SampleRequest(includeStatus: false));
        withoutStatus.Keys.Count(k => k.StartsWith("ui/", StringComparison.Ordinal)).Should().Be(18);
        withoutStatus["bff/domains/invoices/Models/Invoice.cs"].Should().NotContain("Status");
        withoutStatus.Keys.Should().NotContain(k => k.Contains("InvoiceStatus", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Bff_output_includes_controller_module_and_sql_scripts()
    {
        var files = await GenerateAsync(SampleRequest());

        files.Keys.Should().Contain("bff/domains/invoices/Controllers/InvoiceController.cs");
        files.Keys.Should().Contain("bff/domains/invoices/InvoiceModule.cs");
        files.Keys.Should().Contain("bff/domains/invoices/Sql/001_rollback_invoices.sql");
        files["bff/domains/invoices/api-contract.json"].Should().Contain("\"invoiceNumber\"");
    }

    [Theory]
    [InlineData("../evil")]
    [InlineData("Bad Name")]
    [InlineData("1Invoice")]
    public void Unsafe_module_names_are_rejected(string name)
    {
        var act = () => new TemplateModelBuilder().Build(SampleRequest() with { ModuleName = name });

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Duplicate_and_reserved_field_names_are_rejected()
    {
        var duplicate = SampleRequest() with { Fields = [new ModuleField { Name = "a", Type = "string" }, new ModuleField { Name = "A", Type = "string" }] };
        var reserved = SampleRequest() with { Fields = [new ModuleField { Name = "status", Type = "string" }] };

        ((Action)(() => new TemplateModelBuilder().Build(duplicate))).Should().Throw<ArgumentException>();
        ((Action)(() => new TemplateModelBuilder().Build(reserved))).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Free_text_is_stripped_of_characters_that_could_escape_a_comment_or_string()
    {
        var request = SampleRequest() with
        {
            Fields = [new ModuleField { Name = "notes", Type = "string", DisplayLabel = "Notes\"; Evil();//", Description = "line1\nline2 */ x" }],
        };

        var field = new TemplateModelBuilder().Build(request).Fields.Single();

        field.Label.Should().NotContainAny("\"", ";", "/", "\n");
        field.Description.Should().NotContainAny("\n", "*", "/");
    }

    [Fact]
    public async Task Concurrent_requests_for_the_same_module_name_do_not_interfere()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => GenerateAsync(SampleRequest())));

        results.Select(r => r["bff/domains/invoices/api-contract.json"]).Distinct().Should().HaveCount(1);
    }

    private static HttpClient Client(string? key)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, cfg) =>
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Forge:Authentication:Scheme"] = "ApiKey",
                    ["Forge:Authentication:ApiKey"] = ApiKey,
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
        var response = await Client(ApiKey).PostAsJsonAsync("/api/v1/module-generator/generate", SampleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentDisposition?.FileName.Should().Be("module-invoice.zip");
        var names = Read(await response.Content.ReadAsByteArrayAsync()).Keys;
        names.Should().Contain(n => n.StartsWith("bff/", StringComparison.Ordinal));
        names.Should().Contain(n => n.StartsWith("ui/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Generate_endpoint_returns_400_for_an_invalid_module_name()
    {
        var response = await Client(ApiKey).PostAsJsonAsync("/api/v1/module-generator/generate", SampleRequest() with { ModuleName = "../evil" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Generate_endpoint_requires_authentication()
    {
        var response = await Client(null).PostAsJsonAsync("/api/v1/module-generator/generate", SampleRequest());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
