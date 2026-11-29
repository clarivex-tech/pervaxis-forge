using FluentAssertions;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.Modules;
using Pervaxis.Forge.Engine.Validation;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>
/// Entitlements: the manifest declares the feature catalog, and a REST print that selects the module gets the
/// catalog, the EF Core mapping, the snapshot and the migration. Prints without the module get none of them.
/// </summary>
public class EntitlementsGenerationTests
{
    private static readonly EntitlementsConfig Catalog = new()
    {
        Modules = [new EntitlementModuleConfig("loans", "Loans"), new EntitlementModuleConfig("reports", "Reports")],
        Features = [new EntitlementFeatureConfig("loans.leads.view", "loans", "View leads")],
    };

    private static ForgeManifest Manifest(bool withEntitlements = true) => new()
    {
        Product = "clarivolt",
        VerticalSlug = "clarivolt",
        ServiceName = "billing-service",
        ServiceType = ServiceType.RestApi,
        MultiTenancy = true,
        InitialTenantId = TestTenancy.InitialTenantId,
        Cognito = TestTenancy.Cognito,
        ComponentPrefix = "CLV",
        CloudProvider = "AWS",
        Database = new DatabaseConfig { Engine = "postgresql", Name = "billing" },
        GenesisModules = withEntitlements ? ["entitlements"] : [],
        Entitlements = withEntitlements ? Catalog : null,
    };

    private static async Task<Dictionary<string, string>> GenerateAsync(ForgeManifest manifest)
    {
        var bytes = await new PrintGenerator(new FixedGenesisVersionResolver("3.6.0")).GenerateAsync(manifest, "AWS");
        using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(bytes), System.IO.Compression.ZipArchiveMode.Read);
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in archive.Entries.Where(e => !string.IsNullOrEmpty(e.Name)))
        {
            using var reader = new StreamReader(entry.Open());
            files[entry.FullName.Replace('\\', '/')] = reader.ReadToEnd();
        }

        return files;
    }

    private static string Single(Dictionary<string, string> files, string suffix) =>
        files.Single(f => f.Key.EndsWith(suffix, StringComparison.Ordinal)).Value;

    [Fact]
    public async Task SelectedModule_RegistersTheCatalogFromTheManifest()
    {
        var files = await GenerateAsync(Manifest());

        var host = Single(files, "Platform/Hosting/ForgeHost.cs");
        host.Should().Contain("using Pervaxis.Genesis.Entitlements;");
        host.Should().Contain("builder.Services.AddGenesisEntitlements<BillingServiceDbContext>(catalog =>");
        host.Should().Contain("catalog.AddModule(\"loans\", \"Loans\");");
        host.Should().Contain("catalog.AddModule(\"reports\", \"Reports\");");
        host.Should().Contain("catalog.AddFeature(\"loans.leads.view\", \"loans\", \"View leads\");");
    }

    [Fact]
    public async Task SelectedModule_IsNotRegisteredWithTheGenericModuleCall()
    {
        var files = await GenerateAsync(Manifest());

        Single(files, "Platform/Hosting/ForgeHost.cs").Should().NotContain("AddGenesisEntitlements(builder.Configuration");
        Single(files, "Platform/Hosting/ForgeHost.cs").Should().NotContain("GetSection(\"Entitlements\")");
    }

    [Fact]
    public async Task SelectedModule_MapsTheTablesAndAddsThePackage()
    {
        var files = await GenerateAsync(Manifest());

        Single(files, "Platform/Data/BillingServiceDbContext.cs").Should().Contain("modelBuilder.ConfigureGenesisEntitlements();");
        files.Single(file => file.Key.EndsWith(".csproj", StringComparison.Ordinal) && !file.Key.Contains("tests/", StringComparison.Ordinal))
            .Value.Should().Contain("Pervaxis.Genesis.Entitlements");
    }

    [Fact]
    public async Task SelectedModule_EmitsSnapshotAndMigration()
    {
        var files = await GenerateAsync(Manifest());

        var snapshot = Single(files, "ModelSnapshot.cs");
        snapshot.Should().Contain("entitlement_tenant_modules");
        snapshot.Should().Contain("entitlement_role_features");

        var migration = Single(files, "AddEntitlements.cs").Replace("\r\n", "\n");
        // EF Core only discovers migrations that carry these attributes.
        migration.Should().Contain("[Migration(\"20261201000000_AddEntitlements\")]");
        migration.Should().Contain("[DbContext(typeof(BillingServiceDbContext))]");
        migration.Should().Contain("CreateTable(\n                name: \"entitlement_tenant_modules\"");
        migration.Should().Contain("DropTable(\n                name: \"entitlement_role_features\"");
    }

    [Fact]
    public async Task PrintWithoutTheModule_GetsNoEntitlementCode()
    {
        var files = await GenerateAsync(Manifest(withEntitlements: false));

        files.Keys.Should().NotContain(key => key.EndsWith("AddEntitlements.cs", StringComparison.Ordinal));
        Single(files, "Platform/Hosting/ForgeHost.cs").Should().NotContain("AddGenesisEntitlements");
        Single(files, "Platform/Data/BillingServiceDbContext.cs").Should().NotContain("ConfigureGenesisEntitlements");
        Single(files, "ModelSnapshot.cs").Should().NotContain("entitlement_tenant_modules");
    }

    [Fact]
    public void Validator_RequiresTheManifestSectionWhenTheModuleIsSelected()
    {
        var result = new ManifestValidator().Validate(Manifest() with { Entitlements = null });

        result.Errors.Should().Contain(error => error.Contains("requires an Entitlements section"));
    }

    [Fact]
    public void Validator_RequiresAPostgresRestPrintWithTheModule()
    {
        var result = new ManifestValidator().Validate(Manifest() with { GenesisModules = [] });

        result.Errors.Should().Contain(error => error.Contains("require the entitlements Genesis module"));
    }

    [Fact]
    public void Validator_RejectsFeatureForUndeclaredModule()
    {
        var bad = Manifest() with
        {
            Entitlements = Catalog with { Features = [new EntitlementFeatureConfig("ops.run", "ops", "Run")] },
        };

        var result = new ManifestValidator().Validate(bad);

        result.Errors.Should().Contain(error => error.Contains("undeclared module \"ops\""));
    }

    [Fact]
    public void Validator_RejectsKeysThatAreNotLowercase()
    {
        var bad = Manifest() with
        {
            Entitlements = new EntitlementsConfig
            {
                Modules = [new EntitlementModuleConfig("Loans", "Loans")],
                Features = [],
            },
        };

        var result = new ManifestValidator().Validate(bad);

        result.Errors.Should().Contain(error => error.Contains("lowercase letters, digits and hyphens"));
    }

    [Fact]
    public void Validator_RejectsDuplicateModuleKeys()
    {
        var bad = Manifest() with
        {
            Entitlements = new EntitlementsConfig
            {
                Modules = [new EntitlementModuleConfig("loans", "Loans"), new EntitlementModuleConfig("loans", "Again")],
                Features = [],
            },
        };

        var result = new ManifestValidator().Validate(bad);

        result.Errors.Should().Contain(error => error.Contains("declared more than once"));
    }

    [Fact]
    public void Validator_AcceptsAValidCatalog()
    {
        var result = new ManifestValidator().Validate(Manifest());

        result.Errors.Should().NotContain(error => error.Contains("Entitlement"));
    }

    [Theory]
    [InlineData("3.5.0")]
    [InlineData("3.2.0")]
    public async Task Generation_RefusesGenesisVersionsBeforeEntitlementsShipped(string version)
    {
        var generate = () => new PrintGenerator(new FixedGenesisVersionResolver(version)).GenerateAsync(Manifest(), "AWS");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(generate);
        error.Message.Should().Contain("requires Genesis 3.6.0 or later");
    }

    [Fact]
    public async Task Generation_AcceptsPreReleaseOfTheFirstSupportedVersion()
    {
        var bytes = await new PrintGenerator(new FixedGenesisVersionResolver("3.6.0-rc.1")).GenerateAsync(Manifest(), "AWS");

        bytes.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Generation_RefusesEntitlementsWhenTheVersionCannotBeResolved()
    {
        var generate = () => new PrintGenerator().GenerateAsync(Manifest(), "AWS");

        await Assert.ThrowsAsync<InvalidOperationException>(generate);
    }

    [Fact]
    public async Task SelectedModule_EmitsTenantAndPlatformControllers()
    {
        var files = await GenerateAsync(Manifest());

        var tenantAdmin = Single(files, "Platform/Entitlements/Controllers/EntitlementsController.cs");
        tenantAdmin.Should().Contain("[Route(\"api/v1/entitlements\")]");
        tenantAdmin.Should().Contain("AuthorizationPolicyExtensions.AdminOnlyPolicy");
        tenantAdmin.Should().Contain("[HttpPut(\"roles/{roleName}/features/{featureKey}\")]");

        var platformAdmin = Single(files, "Platform/Entitlements/Controllers/TenantEntitlementsController.cs");
        platformAdmin.Should().Contain("[Route(\"api/v1/tenants/{tenantId:guid}/entitlements\")]");
        platformAdmin.Should().Contain("AuthorizationPolicyExtensions.PlatformAdminPolicy");
        platformAdmin.Should().Contain("[TenantExempt]");
        platformAdmin.Should().Contain("[HttpPut(\"modules/{moduleKey}\")]");
    }

    [Fact]
    public async Task PrintWithoutTheModule_GetsNoEntitlementControllers()
    {
        var files = await GenerateAsync(Manifest(withEntitlements: false));

        files.Keys.Should().NotContain(key => key.Contains("/Entitlements/Controllers/", StringComparison.Ordinal)
            && key.EndsWith(".cs", StringComparison.Ordinal) && files[key].Contains("class ", StringComparison.Ordinal));
    }
}
