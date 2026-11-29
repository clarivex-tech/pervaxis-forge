using System.IO.Compression;
using FluentAssertions;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>
/// The Angular monolith gets the entitlements screen when the manifest declares a catalog, and gets nothing otherwise.
/// </summary>
public class EntitlementsScreenGenerationTests
{
    private static readonly EntitlementsConfig Catalog = new()
    {
        Modules = [new EntitlementModuleConfig("loans", "Loans")],
        Features = [new EntitlementFeatureConfig("loans.leads.view", "loans", "View leads")],
    };

    private static ForgeManifest Monolith(bool withCatalog) => new()
    {
        Product = "clarivolt",
        VerticalSlug = "clarivolt",
        ServiceName = "claims-web",
        ServiceType = ServiceType.Monolithic,
        AngularAuth = TestTenancy.AngularAuth,
        ComponentPrefix = "clv",
        CloudProvider = "AWS",
        UiTargets = ["web"],
        Entitlements = withCatalog ? Catalog : null,
    };

    private static async Task<Dictionary<string, string>> GenerateAsync(ForgeManifest manifest)
    {
        var bytes = await new PrintGenerator().GenerateAsync(manifest, "AWS");
        using var archive = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in archive.Entries.Where(e => !string.IsNullOrEmpty(e.Name)))
        {
            using var reader = new StreamReader(entry.Open());
            files[entry.FullName.Replace('\\', '/')] = reader.ReadToEnd();
        }

        return files;
    }

    [Fact]
    public async Task CatalogDeclared_EmitsTheScreenServiceAndComponent()
    {
        var files = await GenerateAsync(Monolith(withCatalog: true));

        var component = files.Single(f => f.Key.EndsWith("features/entitlements/entitlements.component.ts", StringComparison.Ordinal)).Value;
        component.Should().Contain("selector: 'clv-entitlements'");
        component.Should().Contain("export class EntitlementsComponent");

        var service = files.Single(f => f.Key.EndsWith("features/entitlements/entitlements.service.ts", StringComparison.Ordinal)).Value;
        service.Should().Contain("/api/v1/entitlements/catalog");
        service.Should().Contain("/api/v1/tenants/");
    }

    [Fact]
    public async Task CatalogDeclared_AddsTheAdminRoute()
    {
        var files = await GenerateAsync(Monolith(withCatalog: true));

        var routes = files.Single(f => f.Key.EndsWith("platform/platform.routes.ts", StringComparison.Ordinal)).Value;
        routes.Should().Contain("path: 'admin/entitlements'");
        routes.Should().Contain("features/entitlements/entitlements.component");
    }

    [Fact]
    public async Task NoCatalog_EmitsNoScreen()
    {
        var files = await GenerateAsync(Monolith(withCatalog: false));

        files.Keys.Should().NotContain(key => key.Contains("/features/entitlements/", StringComparison.Ordinal));
        files.Single(f => f.Key.EndsWith("platform/platform.routes.ts", StringComparison.Ordinal)).Value
            .Should().NotContain("admin/entitlements");
    }
}
