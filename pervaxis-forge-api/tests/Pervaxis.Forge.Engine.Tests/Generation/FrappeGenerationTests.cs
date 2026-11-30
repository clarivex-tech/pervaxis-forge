using FluentAssertions;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.Validation;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>
/// Frappe: a REST print that selects the frappe module gets the connector registration, the site URL and the
/// Secrets Manager secret reference in appsettings. The API key and secret never appear in the print.
/// </summary>
public class FrappeGenerationTests
{
    private const string SecretArn = "arn:aws:secretsmanager:us-east-1:123456789012:secret:frappe-abc";

    private static ForgeManifest Manifest(bool withFrappe = true) => new()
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
        Frappe = withFrappe ? new FrappeConfig("https://acme.frappe.cloud", SecretArn) : null,
    };

    private static async Task<Dictionary<string, string>> GenerateAsync(ForgeManifest manifest, string genesisVersion = "3.8.0")
    {
        var bytes = await new PrintGenerator(new FixedGenesisVersionResolver(genesisVersion)).GenerateAsync(manifest, "AWS");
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
        files.Single(f => f.Key.EndsWith(suffix, StringComparison.Ordinal) && !f.Key.Contains("tests/", StringComparison.Ordinal)).Value;

    [Fact]
    public async Task SelectedModule_RegistersTheConnectorFromTheFrappeSection()
    {
        var files = await GenerateAsync(Manifest());

        var host = Single(files, "Platform/Hosting/ForgeHost.cs");
        host.Should().Contain("using Pervaxis.Genesis.Integrations.Frappe.Extensions;");
        host.Should().Contain("AddGenesisFrappe(");
        host.Should().Contain("GetSection(\"Frappe\")");
    }

    [Fact]
    public async Task SelectedModule_WritesTheSiteUrlAndSecretReferenceToAppSettings()
    {
        var files = await GenerateAsync(Manifest());

        var appSettings = Single(files, "appsettings.json");
        appSettings.Should().Contain("\"Frappe\": {");
        appSettings.Should().Contain("\"BaseUrl\": \"https://acme.frappe.cloud\"");
        appSettings.Should().Contain($"\"SecretId\": \"{SecretArn}\"");
    }

    [Fact]
    public async Task SelectedModule_HasOneFrappeSection()
    {
        // A second "Frappe" key (for example an empty placeholder from the generic module list) would replace the real one.
        var files = await GenerateAsync(Manifest());

        Single(files, "appsettings.json").Split("\"Frappe\":").Length.Should().Be(2);
    }

    [Fact]
    public async Task SelectedModule_AddsThePackage()
    {
        var files = await GenerateAsync(Manifest());

        Single(files, ".csproj").Should().Contain("Pervaxis.Genesis.Integrations.Frappe");
    }

    [Fact]
    public async Task SelectedModule_HostTestsStubTheSecretReadAtStartup()
    {
        var files = await GenerateAsync(Manifest());

        // The host test fixture uses a strict mock. Without this stub the startup read fails the test host.
        files.Single(file => file.Key.EndsWith("Platform/HostEntryPointTests.cs", StringComparison.Ordinal))
            .Value.Should().Contain("GetSecretValueAsync").And.Contain("Times.Once");
    }

    [Fact]
    public async Task PrintWithoutTheModule_GetsNoFrappeCode()
    {
        var files = await GenerateAsync(Manifest(withFrappe: false));

        Single(files, "Platform/Hosting/ForgeHost.cs").Should().NotContain("AddGenesisFrappe");
        Single(files, "appsettings.json").Should().NotContain("\"Frappe\"");
        Single(files, "appsettings.json").Should().NotContain("\"BaseUrl\": \"https://acme.frappe.cloud\"");
    }

    [Theory]
    [InlineData("3.7.0")]
    [InlineData("3.2.0")]
    public async Task Generation_RefusesGenesisVersionsWithoutSecretSupport(string version)
    {
        var generate = () => new PrintGenerator(new FixedGenesisVersionResolver(version)).GenerateAsync(Manifest(), "AWS");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(generate);
        error.Message.Should().Contain("requires Genesis 3.8.0 or later");
    }

    [Fact]
    public void Validator_RequiresTheFrappeSectionWhenTheModuleIsSelected()
    {
        var result = new ManifestValidator().Validate(Manifest() with { Frappe = null });

        result.Errors.Should().Contain(error => error.Contains("requires a Frappe section"));
    }

    [Fact]
    public void Validator_RequiresTheModuleWhenTheSectionIsPresent()
    {
        var result = new ManifestValidator().Validate(Manifest() with { GenesisModules = [] });

        result.Errors.Should().Contain(error => error.Contains("require the 'frappe' Genesis module"));
    }

    [Theory]
    [InlineData("http://acme.frappe.cloud")]
    [InlineData("acme.frappe.cloud")]
    [InlineData("")]
    public void Validator_RequiresAnHttpsSiteUrl(string cloudUrl)
    {
        var result = new ManifestValidator().Validate(Manifest() with { Frappe = new FrappeConfig(cloudUrl, SecretArn) });

        result.Errors.Should().Contain(error => error.Contains("must be an absolute HTTPS URL"));
    }

    [Theory]
    [InlineData("frappe-abc")]
    [InlineData("arn:aws:secretsmanager:us-east-1:12345:secret:frappe-abc")]
    [InlineData("arn:aws:ssm:us-east-1:123456789012:parameter/frappe")]
    public void Validator_RequiresASecretsManagerArn(string secretArn)
    {
        var result = new ManifestValidator().Validate(Manifest() with { Frappe = new FrappeConfig("https://acme.frappe.cloud", secretArn) });

        result.Errors.Should().Contain(error => error.Contains("must be a Secrets Manager secret ARN"));
    }

    [Fact]
    public void Validator_RejectsFrappeOnAnAngularMonolith()
    {
        var result = new ManifestValidator().Validate(Manifest() with
        {
            ServiceType = ServiceType.Monolithic,
            MultiTenancy = false,
            Cognito = null,
        });

        result.Errors.Should().Contain(error => error.Contains("available for REST API prints only"));
    }

    [Fact]
    public void Validator_AcceptsAValidFrappeSection()
    {
        var result = new ManifestValidator().Validate(Manifest());

        result.Errors.Should().NotContain(error => error.Contains("Frappe", StringComparison.Ordinal));
    }
}
