using FluentAssertions;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>
/// Tenant-to-Company link: a tenant-ready REST print gets the link table, its platform-admin endpoints and the service
/// that writes it.
/// </summary>
public class TenantCompanyLinkGenerationTests
{
    private static ForgeManifest Manifest(bool tenantReady = true) => new()
    {
        Product = "clarivolt",
        VerticalSlug = "clarivolt",
        ServiceName = "loan-service",
        ServiceType = ServiceType.RestApi,
        MultiTenancy = tenantReady,
        InitialTenantId = tenantReady ? TestTenancy.InitialTenantId : null,
        Cognito = tenantReady ? TestTenancy.Cognito : null,
        ComponentPrefix = "CLV",
        CloudProvider = "AWS",
        Database = new DatabaseConfig { Engine = "postgresql", Name = "loans" },
    };

    private static async Task<Dictionary<string, string>> GenerateAsync(ForgeManifest manifest)
    {
        var bytes = await new PrintGenerator(new FixedGenesisVersionResolver("3.8.0")).GenerateAsync(manifest, "AWS");
        using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(bytes), System.IO.Compression.ZipArchiveMode.Read);
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in archive.Entries.Where(e => !string.IsNullOrEmpty(e.Name)))
        {
            using var reader = new StreamReader(entry.Open());
            files[entry.FullName.Replace('\\', '/')] = reader.ReadToEnd();
        }

        return files;
    }

    [Fact]
    public async Task TenantReadyPrint_GetsTheLinkEntityMigrationAndSnapshot()
    {
        var files = await GenerateAsync(Manifest());

        files.Keys.Should().Contain(key => key.EndsWith("TenantCompanyLink.cs", StringComparison.Ordinal));
        files.Keys.Should().Contain(key => key.EndsWith("TenantCompanyLinkConfiguration.cs", StringComparison.Ordinal));
        files.Single(file => file.Key.EndsWith("AddTenantCompanyLinks.cs", StringComparison.Ordinal)).Value
            .Should().Contain("[Migration(\"20261205000000_AddTenantCompanyLinks\")]");
        files.Single(file => file.Key.EndsWith("ModelSnapshot.cs", StringComparison.Ordinal)).Value
            .Should().Contain("tenant_company_links");
    }

    [Fact]
    public async Task TenantReadyPrint_ExposesThePlatformAdminEndpointAndRegistersTheService()
    {
        var files = await GenerateAsync(Manifest());

        var controller = files.Single(file => file.Key.EndsWith("TenantCompanyLinksController.cs", StringComparison.Ordinal)).Value;
        controller.Should().Contain("[Route(\"api/v1/tenants/{tenantId:guid}/company-link\")]");
        controller.Should().Contain("AuthorizationPolicyExtensions.PlatformAdminPolicy");
        controller.Should().Contain("[TenantExempt]");

        var host = files.Single(file => file.Key.EndsWith("Platform/Hosting/ForgeHost.cs", StringComparison.Ordinal)).Value;
        host.Should().Contain("AddScoped<ITenantCompanyLinkService, TenantCompanyLinkService>()");
    }

    [Fact]
    public async Task TenantReadyPrint_CreatesTheCompanyWhenATenantIsCreated()
    {
        var files = await GenerateAsync(Manifest());

        var tenants = files.Single(file => file.Key.EndsWith("TenantsController.cs", StringComparison.Ordinal)).Value;
        tenants.Should().Contain("await _companyLinks.SetCompanyAsync(result.Tenant!.Id, result.Tenant.Name, cancellationToken);");
    }

    [Fact]
    public async Task TenantReadyPrint_ExposesARetryEndpoint()
    {
        var files = await GenerateAsync(Manifest());

        var controller = files.Single(file => file.Key.EndsWith("TenantCompanyLinksController.cs", StringComparison.Ordinal)).Value;
        controller.Should().Contain("[HttpPost(\"retry\")]");
    }

    [Fact]
    public async Task FrappePrint_CreatesTheCompanyInIndiaWithInr()
    {
        var manifest = Manifest() with
        {
            GenesisModules = ["frappe"],
            Frappe = new FrappeConfig("https://acme.frappe.cloud", "arn:aws:secretsmanager:us-east-1:123456789012:secret:frappe-abc"),
        };
        var files = await GenerateAsync(manifest);

        var service = files.Single(file => file.Key.EndsWith("TenantCompanyLinkService.cs", StringComparison.Ordinal)).Value;
        service.Should().Contain("CreateDocumentAsync<object>(\"Company\"");
        service.Should().Contain("Currency = \"INR\"");
        service.Should().Contain("Country = \"India\"");
    }

    [Fact]
    public async Task PrintWithoutFrappe_MarksTheLinkAsNotConfigured()
    {
        var files = await GenerateAsync(Manifest());

        var service = files.Single(file => file.Key.EndsWith("TenantCompanyLinkService.cs", StringComparison.Ordinal)).Value;
        service.Should().Contain("Frappe is not configured for this service.");
        service.Should().NotContain("CreateDocumentAsync");
    }
}
