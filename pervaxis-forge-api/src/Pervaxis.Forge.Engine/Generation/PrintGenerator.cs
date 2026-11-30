using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.NuGet;
using Pervaxis.Forge.Engine.Templating;
using Pervaxis.Forge.Engine.Validation;

namespace Pervaxis.Forge.Engine.Generation;

public sealed class PrintGenerator
{
    private static readonly string GenesisBasePackageId = "Pervaxis.Genesis.Base";

    private readonly FileGenerator fileGenerator;
    private readonly ZipPackager zipPackager;
    private readonly INuGetVersionResolver? nuGetVersionResolver;

    public PrintGenerator(INuGetVersionResolver nuGetVersionResolver)
        : this(null, null, nuGetVersionResolver)
    {
    }

    public PrintGenerator(
        FileGenerator? fileGenerator = null,
        ZipPackager? zipPackager = null,
        INuGetVersionResolver? nuGetVersionResolver = null)
    {
        this.fileGenerator = fileGenerator ?? new FileGenerator();
        this.zipPackager = zipPackager ?? new ZipPackager();
        this.nuGetVersionResolver = nuGetVersionResolver;
    }

    public async Task<byte[]> GenerateAsync(ForgeManifest manifest, string cloudProvider, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentException.ThrowIfNullOrWhiteSpace(cloudProvider);

        var validator = new ManifestValidator();
        var validationResult = validator.Validate(manifest);
        if (!validationResult.IsValid)
            throw new InvalidOperationException(string.Join("; ", validationResult.Errors));

        if (manifest.ServiceType == ServiceType.IdentityTokenEnrichment && cloudProvider != "AWS")
            throw new InvalidOperationException("Identity Token Enrichment requires the AWS cloud provider.");

        var genesisVersion = manifest.ServiceType == ServiceType.IdentityTokenEnrichment
            ? string.Empty
            : await ResolveGenesisVersionAsync(cancellationToken);
        if (manifest.GenesisModules.Any(module => string.Equals(module, "entitlements", StringComparison.OrdinalIgnoreCase)))
            EnsureGenesisAtLeast(genesisVersion, EntitlementsMinimumGenesisVersion, "The entitlements module");
        if (manifest.Frappe is not null)
            EnsureGenesisAtLeast(genesisVersion, FrappeSecretsMinimumGenesisVersion, "The Frappe connector with a Secrets Manager secret");

        var templateRoot = ResolveTemplateRoot(manifest.ServiceType);
        var model = TemplateModelBuilder.Build(manifest, cloudProvider, genesisVersion);
        var files = await fileGenerator.GenerateAsync(templateRoot, model, cancellationToken);
        return zipPackager.Package(files);
    }

    private async Task<string> ResolveGenesisVersionAsync(CancellationToken cancellationToken)
    {
        if (nuGetVersionResolver is null)
            return "3.2.0";

        return await nuGetVersionResolver.GetLatestVersionAsync(GenesisBasePackageId, cancellationToken);
    }

    /// <summary>
    /// The first Genesis release that ships the entitlements package. Older or unknown versions are refused,
    /// because the generated print would not compile against them.
    /// </summary>
    private static readonly Version EntitlementsMinimumGenesisVersion = new(3, 6, 0);

    /// <summary>
    /// The first Genesis release whose Frappe connector reads its API key and secret from Secrets Manager.
    /// </summary>
    private static readonly Version FrappeSecretsMinimumGenesisVersion = new(3, 8, 0);

    private static void EnsureGenesisAtLeast(string genesisVersion, Version minimum, string feature)
    {
        var numeric = genesisVersion.Split('-')[0];
        if (!Version.TryParse(numeric, out var version) || version < minimum)
        {
            throw new InvalidOperationException(
                $"{feature} requires Genesis {minimum} or later; the resolved version is '{genesisVersion}'.");
        }
    }

    private static string ResolveTemplateRoot(ServiceType serviceType) => serviceType switch
    {
        ServiceType.IdentityTokenEnrichment => "Templates/identity-token-enrichment",
        ServiceType.RestApi => "Templates/rest-api",
        ServiceType.AngularShell => "Templates/angular-shell",
        ServiceType.AngularMfe => "Templates/angular-microfrontend",
        ServiceType.Monolithic => "Templates/angular-monolith",
        ServiceType.Ionic => "Templates/ionic-mobile",
        ServiceType.GraphQL => "Templates/graphql",
        ServiceType.Grpc => "Templates/grpc",
        _ => throw new InvalidOperationException($"Unsupported service type: {serviceType}"),
    };
}
