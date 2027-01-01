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
    private const string Bff = "bff/Domains/Invoices/";
    private const string Ui = "ui/domains/invoices/";

    private static GenerateModuleRequest SampleRequest(bool includeStatus = true) => new()
    {
        ModuleName = "Invoice",
        Vertical = "fit",
        IncludeStatus = includeStatus,
        Fields =
        [
            new ModuleField { Name = "invoiceNumber", Type = "string", IsRequired = true, MaxLength = 50 },
            new ModuleField { Name = "customerName", Type = "string", IsRequired = true, MaxLength = 150 },
            new ModuleField { Name = "amount", Type = "decimal", IsRequired = true, MinValue = 0.01m },
            new ModuleField { Name = "dueDate", Type = "date", IsRequired = true },
            new ModuleField { Name = "notes", Type = "string", MaxLength = 500 },
        ],
    };

    /// <summary>Every field type, required and optional, so each template branch is exercised.</summary>
    private static GenerateModuleRequest AllTypesRequest() => new()
    {
        ModuleName = "Widget",
        Vertical = "fit",
        Fields =
        [
            new ModuleField { Name = "code", Type = "string", IsRequired = true, MaxLength = 20 },
            new ModuleField { Name = "note", Type = "string" },
            new ModuleField { Name = "quantity", Type = "int", IsRequired = true, MinValue = 1, MaxValue = 99 },
            new ModuleField { Name = "weight", Type = "decimal" },
            new ModuleField { Name = "active", Type = "boolean", IsRequired = true },
            new ModuleField { Name = "releasedOn", Type = "date", IsRequired = true },
            new ModuleField { Name = "retiredOn", Type = "date" },
            new ModuleField { Name = "startsAt", Type = "datetime", IsRequired = true },
            new ModuleField { Name = "endsAt", Type = "datetime" },
            new ModuleField { Name = "kind", Type = "enum", IsRequired = true, EnumValues = "Small,Large" },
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
    public async Task Entered_fields_reach_the_entity_requests_validators_sql_and_ui()
    {
        var files = await GenerateAsync(SampleRequest());

        files[Bff + "Data/Entities/Invoice.cs"]
            .Should().Contain("public sealed class Invoice : TenantEntity<Guid>")
            .And.Contain("string InvoiceNumber { get; private set; } = string.Empty;")
            .And.Contain("decimal Amount { get; private set; }")
            .And.Contain("DateTime DueDate { get; private set; }")
            .And.Contain("string? Notes { get; private set; }");
        files[Bff + "Contracts/Requests/CreateInvoiceRequest.cs"]
            .Should().Contain("required string CustomerName")
            .And.Contain("string? Notes");
        files[Bff + "Validators/CreateInvoiceValidator.cs"]
            .Should().Contain("RuleFor(request => request.InvoiceNumber)")
            .And.Contain("MaximumLength(50)")
            .And.Contain("GreaterThanOrEqualTo(0.01m)");
        files[Bff + "Sql/001_create_invoices.sql"]
            .Should().Contain("\"InvoiceNumber\" varchar(50) NOT NULL")
            .And.Contain("\"Amount\" numeric(18,2) NOT NULL")
            .And.Contain("\"DueDate\" date NOT NULL")
            .And.Contain("PRIMARY KEY (\"TenantId\", \"Id\")");
        files[Ui + "invoice/contracts/invoice.model.ts"]
            .Should().Contain("readonly invoiceNumber: string;")
            .And.Contain("readonly notes: string | null;");
        files[Ui + "invoice/pages/invoice-list/invoice-list.component.html"].Should().Contain("item.customerName");
    }

    [Fact]
    public async Task Bff_follows_the_intake_domain_contract()
    {
        var files = await GenerateAsync(SampleRequest());

        files.Keys.Should().Contain(Bff + "InvoicesModule.cs");
        files[Bff + "InvoicesModule.cs"].Should().Contain("IDomainModule").And.Contain("namespace Pervaxis.Fit.Domains.Invoices;");
        files[Bff + "Data/Repositories/InvoiceRepository.cs"].Should().Contain("IDomainSession").And.Contain("ITenantContext");
        files[Bff + "Services/InvoiceService.cs"].Should().Contain("IUnitOfWork").And.Contain("CommitAsync");
        files[Bff + "Controllers/InvoicesController.cs"]
            .Should().Contain("[Route(InvoiceConstants.Route)]")
            .And.Contain("If-Match")
            .And.Contain("[Authorize]");
        files[Bff + "Constants/InvoiceConstants.cs"].Should().Contain("\"api/v1/invoices\"");
        files[Bff + "Data/Configurations/InvoiceConfiguration.cs"].Should().Contain("ToTable(\"invoices\")").And.Contain("IsConcurrencyToken");
        files.Keys.Should().Contain(Bff + "Sql/001_rollback_invoices.sql");
        files["bff/Domains/Invoices/api-contract.json"].Should().Contain("\"invoiceNumber\"");
    }

    [Fact]
    public async Task Ui_follows_the_intake_ui_contract()
    {
        var files = await GenerateAsync(SampleRequest());

        files[Ui + "domain.json"].Should().Contain("\"contractVersion\": 1").And.Contain("\"security\": \"cognito-tenant\"");
        files[Ui + "domain.config.json"].Should().Contain("\"apiPath\": \"/api/v1/invoices\"");
        files[Ui + "routes.ts"].Should().Contain("export const DOMAIN_ROUTES").And.Contain("providers: [InvoiceApi, InvoiceState]");
        files[Ui + "invoice/api/invoice.api.ts"].Should().Contain("DOMAIN_HTTP").And.Contain("If-Match").And.Contain("DOMAIN_OPTIONS");
        files[Ui + "invoice/state/invoice.state.ts"].Should().Contain("DOMAIN_SESSION_STATE");
        files.Keys.Count(k => k.StartsWith("ui/", StringComparison.Ordinal)).Should().Be(17);
    }

    [Fact]
    public async Task Every_field_type_renders_the_right_handling()
    {
        var files = await GenerateAsync(AllTypesRequest());
        var root = "bff/Domains/Widgets/";

        var service = files[root + "Services/WidgetService.cs"];
        service.Should().Contain("request.Code.Trim()")
            .And.Contain("Normalize(request.Note)")
            .And.Contain("request.ReleasedOn.Date")
            .And.Contain("request.RetiredOn?.Date")
            .And.Contain("AsUtc(request.StartsAt)")
            .And.Contain("private static string? Normalize")
            .And.Contain("private static DateTime AsUtc");
        files[root + "Validators/CreateWidgetValidator.cs"]
            .Should().Contain("GreaterThanOrEqualTo(1)")
            .And.Contain("LessThanOrEqualTo(99)")
            .And.Contain("PrecisionScale(18, 2, false)")
            .And.Contain("\"Small\", \"Large\"");
        files[root + "Data/Entities/Widget.cs"].Should().Contain("DateTime? EndsAt").And.Contain("bool Active");
        files[root + "Sql/001_create_widgets.sql"]
            .Should().Contain("\"StartsAt\" timestamp with time zone NOT NULL")
            .And.Contain("\"Kind\" varchar(50) NOT NULL")
            .And.Contain("\"Weight\" numeric(18,2),");
        var form = files["ui/domains/widgets/widget/components/widget-form/widget-form.component.ts"];
        form.Should().Contain("this.record?.retiredOn ? this.record.retiredOn.slice(0, 10) : ''")
            .And.Contain("this.record?.endsAt ? this.record.endsAt.slice(0, 16) : ''")
            .And.Contain("value.quantity as number");
        files["ui/domains/widgets/widget/components/widget-form/widget-form.component.html"]
            .Should().Contain("type=\"datetime-local\"").And.Contain("type=\"checkbox\"").And.Contain("kindOptions");
    }

    [Fact]
    public async Task Output_has_no_leftover_template_tokens_or_old_namespace()
    {
        foreach (var request in new[] { SampleRequest(), SampleRequest(includeStatus: false), AllTypesRequest() })
        {
            var files = await GenerateAsync(request);
            foreach (var (path, content) in files)
            {
                content.Should().NotContain("Perpaxis", $"{path} must not contain the old misspelled namespace");
                // Angular interpolations legitimately contain braces; only unrendered generator variables are a problem.
                System.Text.RegularExpressions.Regex.IsMatch(content, @"\{\{\s*(module_name|f\.|namespace|table_name|api_version|page_size|timestamp|vertical|description)")
                    .Should().BeFalse($"{path} must not contain unrendered generator variables");
                content.Should().NotContain("{%", $"{path} must not contain unrendered tags");
                content.Should().NotContain("__NG_", $"{path} must not contain unrestored placeholders");
                content.Should().NotContain("@@", $"{path} must not contain doubled @");
            }
        }
    }

    [Fact]
    public async Task Without_status_no_status_field_or_filter_is_generated()
    {
        var files = await GenerateAsync(SampleRequest(includeStatus: false));

        files[Bff + "Data/Entities/Invoice.cs"].Should().NotContain("Status");
        files[Bff + "Contracts/Requests/CreateInvoiceRequest.cs"].Should().NotContain("Status");
        files[Ui + "invoice/contracts/invoice.model.ts"].Should().NotContain("Status");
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
    public void Duplicate_reserved_and_keyword_field_names_are_rejected()
    {
        var duplicate = SampleRequest() with { Fields = [new ModuleField { Name = "a", Type = "string" }, new ModuleField { Name = "A", Type = "string" }] };
        var reserved = SampleRequest() with { Fields = [new ModuleField { Name = "status", Type = "string" }] };
        var keyword = SampleRequest() with { Fields = [new ModuleField { Name = "class", Type = "string" }] };

        ((Action)(() => new TemplateModelBuilder().Build(duplicate))).Should().Throw<ArgumentException>();
        ((Action)(() => new TemplateModelBuilder().Build(reserved))).Should().Throw<ArgumentException>();
        ((Action)(() => new TemplateModelBuilder().Build(keyword))).Should().Throw<ArgumentException>().WithMessage("*keyword*");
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

        results.Select(r => r[Bff + "Data/Entities/Invoice.cs"]).Distinct().Should().HaveCount(1);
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
