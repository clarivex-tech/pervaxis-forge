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
using System.Text.RegularExpressions;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>
/// Generated prints deploy to the AWS hosting that Press Infra creates (issue #292): the BFF to its Lambda, the UI to
/// S3 and CloudFront, with GitHub OIDC and no stored AWS keys.
/// </summary>
public sealed class DeployWorkflowGenerationTests
{
    private const string Workflow = ".github/workflows/deploy.yml";

    private static ForgeManifest RestManifest() => new()
    {
        Product = "clarivolt",
        VerticalSlug = "clarivolt",
        ServiceName = "intake-service",
        ServiceType = ServiceType.RestApi,
        MultiTenancy = true,
        InitialTenantId = TestTenancy.InitialTenantId,
        Cognito = TestTenancy.Cognito,
        ComponentPrefix = "clv",
        CloudProvider = "AWS",
        Database = new DatabaseConfig { Engine = "postgresql", Name = "intake_db" },
    };

    private static ForgeManifest UiManifest() => new()
    {
        Product = "portability",
        VerticalSlug = "verify",
        ServiceName = "domain-host",
        ComponentPrefix = "dh",
        ServiceType = ServiceType.Monolithic,
        CloudProvider = "AWS",
        AngularAuth = TestTenancy.AngularAuth,
    };

    private static async Task<Dictionary<string, string>> GenerateAsync(ForgeManifest manifest)
    {
        using var zip = new ZipArchive(new MemoryStream(await new PrintGenerator().GenerateAsync(manifest, "AWS")));
        return zip.Entries
            .Where(entry => !entry.FullName.EndsWith('/'))
            .ToDictionary(entry => entry.FullName, entry =>
            {
                using var reader = new StreamReader(entry.Open());
                return reader.ReadToEnd();
            }, StringComparer.Ordinal);
    }

    private static void AssertNoStoredAwsAccess(string workflow)
    {
        Assert.Contains("id-token: write", workflow);
        Assert.Contains("role-to-assume:", workflow);
        Assert.DoesNotContain("AWS_ACCESS_KEY_ID", workflow);
        Assert.DoesNotContain("AWS_SECRET_ACCESS_KEY", workflow);
        Assert.DoesNotContain("secrets.AWS", workflow);
        // The account ID comes from a GitHub variable, never from the file (the Forge repository is public).
        Assert.DoesNotMatch(new Regex(@"\b\d{12}\b"), workflow);
        Assert.Contains("${{ vars.AWS_ACCOUNT_ID }}", workflow);
        Assert.Contains("environment: ${{ vars.MAIN_ENVIRONMENT }}", workflow);
        // Settings are checked before anything is built or deployed, with a message that says what to set.
        Assert.Contains("The repository variable MAIN_ENVIRONMENT is not set", workflow);
        Assert.Contains("needs: [settings,", workflow);
    }

    private static void AssertDeploymentConfirmation(string workflow)
    {
        const string gate = "if: ${{ vars.DEPLOY_FROM_MAIN == 'true' && github.ref == 'refs/heads/main' }}";
        Assert.Equal(2, workflow.Split(gate, StringSplitOptions.None).Length - 1);
        Assert.Contains("dev|stage|prod)", workflow);
        Assert.Contains("MAIN_ENVIRONMENT must be dev, stage or prod.", workflow);
        Assert.Contains(">> \"$GITHUB_STEP_SUMMARY\"", workflow);
    }

    [Fact]
    public async Task RestPrint_DeploysTheBffToItsLambdaOnPushToMain()
    {
        var files = await GenerateAsync(RestManifest());
        var workflow = files[Workflow];

        Assert.Contains("branches: [main]", workflow);
        Assert.Contains("DOMAIN: clarivolt", workflow);
        Assert.Contains("PROJECT: src/Pervaxis.Clarivolt.Intake/Pervaxis.Clarivolt.Intake.csproj", workflow);
        // Fixed so Press Infra can set the Lambda handler before the print exists (issue #382).
        Assert.Contains("HANDLER: Pervaxis.Bff", workflow);
        Assert.Contains("dotnet test Pervaxis.Clarivolt.Intake.slnx", workflow);
        Assert.Contains("--runtime linux-arm64 --self-contained false", workflow);
        Assert.Contains("-bff-deploy", workflow);
        Assert.Contains("bff-function-name", workflow);
        Assert.Contains("aws lambda update-function-code", workflow);
        Assert.DoesNotContain("update-function-configuration", workflow);
        Assert.Contains("get-function-configuration", workflow);
        Assert.Contains("The published BFF function name is missing.", workflow);
        Assert.Contains("The published BFF URL is missing.", workflow);
        Assert.Contains("Unable to read the existing BFF Lambda configuration.", workflow);
        Assert.Contains("ConnectionStrings__Default", workflow);
        Assert.Contains("Forge__Database__SecretId", workflow);
        Assert.Contains("if ! jq -e '.DatabaseSecretConfigured'", workflow);
        Assert.Contains("Forge__Cors__AllowedOrigins__0", workflow);
        Assert.Contains("OpenTelemetry__OtlpEndpoint", workflow);
        Assert.Contains("Lambda handler must be", workflow);
        Assert.True(workflow.IndexOf("get-function-configuration", StringComparison.Ordinal) <
                    workflow.IndexOf("update-function-code", StringComparison.Ordinal));
        Assert.True(workflow.IndexOf("get bff-url", StringComparison.Ordinal) <
                    workflow.IndexOf("update-function-code", StringComparison.Ordinal));
        AssertNoStoredAwsAccess(workflow);
        AssertDeploymentConfirmation(workflow);
    }

    [Fact]
    public async Task RestPrint_DoesNotRequireTelemetrySettingsWhenOmitted()
    {
        var manifest = RestManifest() with
        {
            Observability = new ObservabilityConfig { OpenTelemetryEnabled = false },
        };
        var workflow = (await GenerateAsync(manifest))[Workflow];

        Assert.Contains("if ! jq -e '.DatabaseConfigured'", workflow);
        Assert.DoesNotContain("case \"${telemetry,,}\"", workflow);
        Assert.DoesNotContain("update-function-configuration", workflow);
    }

    [Fact]
    public async Task RestPrint_ReplacesTheCopiesOfForgesOwnWorkflows()
    {
        var files = await GenerateAsync(RestManifest());

        Assert.Contains(".github/workflows/build-test.yml", files.Keys);
        Assert.DoesNotContain(".github/workflows/forge-deploy.yml", files.Keys);
        Assert.DoesNotContain(".github/workflows/forge-pr-check.yml", files.Keys);
        foreach (var (path, content) in files.Where(file => file.Key.StartsWith(".github/", StringComparison.Ordinal)))
        {
            Assert.DoesNotContain("pervaxis-forge-api", content);
            Assert.DoesNotContain("Pervaxis.Forge.slnx", content);
            Assert.True(content.Length > 0, path);
        }
    }

    [Fact]
    public async Task RestPrint_HostTestNeedsNoAwsCredentials()
    {
        // A CI runner has no AWS credentials; the real-host test must not create real AWS clients (issue #376).
        var files = await GenerateAsync(RestManifest());
        var test = files["tests/Pervaxis.Clarivolt.Intake.Tests/Platform/HostEntryPointTests.cs"];

        Assert.Contains("services.RemoveAll<Amazon.DynamoDBv2.IAmazonDynamoDB>();", test);
        Assert.Contains("typeof(Pervaxis.Clarivolt.Intake.Platform.Infrastructure.Usage.UsageHoldReclaimerService)", test);
        Assert.Contains("services.Remove(reclaimer);", test);
    }

    [Fact]
    public async Task UiPrint_WorkflowsInstallWithoutALockFile()
    {
        // Generated prints have no package-lock.json, and setup-node's npm cache fails without one (issue #376).
        var files = await GenerateAsync(UiManifest());

        foreach (var path in new[] { Workflow, ".github/workflows/ci.yml" })
        {
            Assert.DoesNotContain("cache: 'npm'", files[path]);
            Assert.Contains("if [ -f package-lock.json ]; then npm ci; else npm install; fi", files[path]);
        }
    }

    [Fact]
    public async Task UiPrint_ChatComponentsFollowTheLintRules()
    {
        // A fresh print failed its own lint step, so it could not deploy (issue #378).
        var files = await GenerateAsync(UiManifest());
        var panel = files.Single(file => file.Key.EndsWith("/platform/chat/chat-panel.component.ts", StringComparison.Ordinal)).Value;
        var launcher = files.Single(file => file.Key.EndsWith("/platform/chat/chat-launcher.component.ts", StringComparison.Ordinal)).Value;

        foreach (var component in new[] { panel, launcher })
        {
            Assert.Contains("private readonly chatApi = inject(ChatApiService);", component);
            Assert.DoesNotContain("constructor(private readonly chatApi", component);
        }
        Assert.Contains("@Output() readonly closed = new EventEmitter<void>();", panel);
        Assert.DoesNotContain("@Output() readonly close ", panel);
        Assert.Contains("interface PageContext {", panel);
        Assert.Contains("(closed)=\"close()\"", launcher);
    }

    [Fact]
    public async Task UiPrint_SpecsProvideWhatThePagesNeed()
    {
        // A fresh print failed 12 of its own unit tests (issue #378).
        var files = await GenerateAsync(UiManifest());
        string Spec(string suffix) => files.Single(file => file.Key.EndsWith(suffix, StringComparison.Ordinal)).Value;

        Assert.Contains("providers: [provideRouter([]), { provide: AdministrationService", Spec("/administration/administration.component.spec.ts"));
        Assert.Contains("imports: [SettingsComponent], providers: [provideRouter([]),", Spec("/settings/settings.component.spec.ts"));
        Assert.Contains("section: 'appearance'", Spec("/settings/settings.component.spec.ts"));
        Assert.Contains("environment.chatPreview = true;", Spec("/chat/chat-launcher.component.spec.ts"));
        Assert.DoesNotContain("a[href=\"/admin/tenants\"]", Spec("/shell/app.component.spec.ts"));
        Assert.Contains("a[href=\"/admin/tenants\"]", Spec("/settings/settings-navigation.component.spec.ts"));
    }

    [Fact]
    public async Task RestPrint_HasAStableLambdaEntryAndOwnsItsMigrations()
    {
        // Press Infra sets the handler (the assembly name) and turns on startup migrations (issue #382).
        var files = await GenerateAsync(RestManifest());
        var project = files["src/Pervaxis.Clarivolt.Intake/Pervaxis.Clarivolt.Intake.csproj"];
        var host = files["src/Pervaxis.Clarivolt.Intake/Platform/Hosting/ForgeHost.cs"];

        Assert.Contains("<AssemblyName>Pervaxis.Bff</AssemblyName>", project);
        Assert.Contains("<RootNamespace>Pervaxis.Clarivolt.Intake</RootNamespace>", project);
        Assert.Contains("ENTRYPOINT [\"dotnet\", \"Pervaxis.Bff.dll\"]", files["Dockerfile"]);
        Assert.Contains("public bool MigrateOnStartup { get; init; }",
            files["src/Pervaxis.Clarivolt.Intake/Platform/Models/Configuration/ForgeDatabaseOptions.cs"]);
        Assert.Contains("GetRequiredService<IntakeServiceDbContext>().Database.MigrateAsync()", host);
        // Migrations run after the host is built and before it serves requests.
        Assert.True(host.IndexOf("Database.MigrateAsync()", StringComparison.Ordinal)
            < host.IndexOf("await app.RunAsync();", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RestPrint_ArchitectureTestToleratesCodeCoverage()
    {
        // build-test.yml collects coverage, which injects Coverlet types into the service assembly (issue #389).
        var files = await GenerateAsync(RestManifest());

        Assert.Contains("--collect:\"XPlat Code Coverage\"", files[".github/workflows/build-test.yml"]);
        Assert.Contains("!ns.StartsWith(\"Coverlet.\", StringComparison.Ordinal)",
            files["tests/Pervaxis.Clarivolt.Intake.Tests/Platform/SliceArchitectureTests.cs"]);
    }

    [Fact]
    public async Task RestPrint_RunsOnLambdaWithAPinnedPackage()
    {
        var files = await GenerateAsync(RestManifest());
        var project = files["src/Pervaxis.Clarivolt.Intake/Pervaxis.Clarivolt.Intake.csproj"];
        var packages = files["Directory.Packages.props"];
        var host = files["src/Pervaxis.Clarivolt.Intake/Platform/Hosting/ForgeHost.cs"];

        Assert.Contains("<PackageReference Include=\"Amazon.Lambda.AspNetCoreServer.Hosting\" />", project);
        Assert.Matches(new Regex("<PackageVersion Include=\"Amazon.Lambda.AspNetCoreServer.Hosting\" Version=\"\\d+\\.\\d+\\.\\d+\" />"), packages);
        Assert.Contains("using Amazon.Lambda.AspNetCoreServer.Hosting;", host);
        Assert.Contains("builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);", host);
    }

    [Fact]
    public async Task UiPrint_DeploysTheBuildToS3AndCloudFrontOnPushToMain()
    {
        var files = await GenerateAsync(UiManifest());
        var workflow = files[Workflow];

        Assert.Contains("branches: [main]", workflow);
        Assert.Contains("DOMAIN: verify", workflow);
        Assert.Contains("BUILD_OUTPUT: dist/domain-host/browser", workflow);
        Assert.Contains("-ui-deploy", workflow);
        Assert.Contains("ui-bucket", workflow);
        Assert.Contains("ui-distribution-id", workflow);
        Assert.Contains("aws s3 sync", workflow);
        Assert.Contains("aws cloudfront create-invalidation", workflow);
        Assert.Contains("/assets/app-config.json", workflow);
        Assert.Contains("npm run build:prod", workflow);
        AssertNoStoredAwsAccess(workflow);

        // One build serves every environment: the Cognito and API settings are written at deploy time.
        Assert.Contains(".auth.clientId = $client", workflow);
        Assert.Contains("cognito/ui-client-id", workflow);
        Assert.Contains(".apiUrl = $api", workflow);
    }
}
