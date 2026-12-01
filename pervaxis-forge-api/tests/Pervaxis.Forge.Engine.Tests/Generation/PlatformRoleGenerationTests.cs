using FluentAssertions;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>
/// Platform roles: a tenant-ready REST print gets the role table, the platform-admin endpoints and the service that
/// creates the Cognito group and the Frappe Role together.
/// </summary>
public class PlatformRoleGenerationTests
{
    private static ForgeManifest Manifest(bool withFrappe = false) => new()
    {
        Product = "clarivolt",
        VerticalSlug = "clarivolt",
        ServiceName = "loan-service",
        ServiceType = ServiceType.RestApi,
        MultiTenancy = true,
        InitialTenantId = TestTenancy.InitialTenantId,
        Cognito = TestTenancy.Cognito,
        ComponentPrefix = "CLV",
        CloudProvider = "AWS",
        Database = new DatabaseConfig { Engine = "postgresql", Name = "loans" },
        GenesisModules = withFrappe ? ["frappe"] : [],
        Frappe = withFrappe ? new FrappeConfig("https://acme.frappe.cloud", "arn:aws:secretsmanager:us-east-1:123456789012:secret:frappe-abc") : null,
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
    public async Task TenantReadyPrint_GetsTheRoleTableMigrationAndSnapshot()
    {
        var files = await GenerateAsync(Manifest());

        files.Keys.Should().Contain(key => key.EndsWith("Platform/Tenancy/Data/PlatformRole.cs", StringComparison.Ordinal));
        files.Single(file => file.Key.EndsWith("AddPlatformRoles.cs", StringComparison.Ordinal)).Value
            .Should().Contain("[Migration(\"20261207000000_AddPlatformRoles\")]");
        files.Single(file => file.Key.EndsWith("ModelSnapshot.cs", StringComparison.Ordinal)).Value
            .Should().Contain("platform_roles");
    }

    [Fact]
    public async Task TenantReadyPrint_ExposesThePlatformAdminRoleEndpoints()
    {
        var files = await GenerateAsync(Manifest());

        var controller = files.Single(file => file.Key.EndsWith("PlatformRolesController.cs", StringComparison.Ordinal)).Value;
        controller.Should().Contain("[Route(\"api/v1/roles\")]");
        controller.Should().Contain("AuthorizationPolicyExtensions.PlatformAdminPolicy");
        controller.Should().Contain("[HttpPost(\"{name}/retry\")]");

        var host = files.Single(file => file.Key.EndsWith("Platform/Hosting/ForgeHost.cs", StringComparison.Ordinal)).Value;
        host.Should().Contain("AddScoped<IPlatformRoleService, PlatformRoleService>()");
    }

    [Fact]
    public async Task FrappePrint_CreatesTheFrappeRoleTogetherWithTheCognitoGroup()
    {
        var files = await GenerateAsync(Manifest(withFrappe: true));

        var service = files.Single(file => file.Key.EndsWith("PlatformRoleService.cs", StringComparison.Ordinal)).Value;
        service.Should().Contain("CreateGroupAsync(");
        service.Should().Contain("CreateDocumentAsync<object>(\"Role\"");
        service.Should().Contain("role_name = role.Name");
    }

    [Fact]
    public async Task PrintWithoutFrappe_MarksTheRoleAsNotConfiguredForFrappe()
    {
        var files = await GenerateAsync(Manifest());

        var service = files.Single(file => file.Key.EndsWith("PlatformRoleService.cs", StringComparison.Ordinal)).Value;
        service.Should().Contain("Frappe is not configured for this service.");
        service.Should().NotContain("CreateDocumentAsync");
    }
}
