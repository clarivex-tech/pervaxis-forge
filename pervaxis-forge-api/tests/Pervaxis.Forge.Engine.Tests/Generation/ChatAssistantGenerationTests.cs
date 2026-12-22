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
using System.Diagnostics;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

public sealed class ChatAssistantGenerationTests
{
    [Fact]
    public async Task RestPrint_GeneratesChatFoundationWithStubInterfaces()
    {
        var manifest = new ForgeManifest
        {
            Product = "loans",
            VerticalSlug = "lending",
            ServiceName = "loan-api-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "loan",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = TestTenancy.InitialTenantId,
            Cognito = TestTenancy.Cognito,
            Database = new DatabaseConfig { Engine = "PostgreSQL", Name = "loans" },
        };

        using var zip = new ZipArchive(new MemoryStream(await new PrintGenerator().GenerateAsync(manifest, "AWS")));
        var files = new Dictionary<string, string>();
        foreach (var entry in zip.Entries.Where(entry => entry.Name.Length > 0))
        {
            using var reader = new StreamReader(entry.Open());
            files[entry.FullName] = await reader.ReadToEndAsync();
        }

        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/ChatModule.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Platform/Contracts/V1/ChatEnabledAttribute.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/IChatModelClient.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/IKnowledgeRetriever.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/StubChatModelClient.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/NothingFoundKnowledgeRetriever.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/GenesisChatUsageLedger.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/ChatUsageEstimator.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Controllers/ChatController.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/ChatUsageControllerTests.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/GenesisChatUsageLedgerTests.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/ChatUsageEstimatorTests.cs", StringComparison.Ordinal));

        var appSettings = files.Single(file => file.Key.EndsWith("/appsettings.json", StringComparison.Ordinal)).Value;
        Assert.Contains("\"Chat\"", appSettings, StringComparison.Ordinal);
        Assert.Contains("\"DefaultMonthlyTokenLimit\": 100000", appSettings, StringComparison.Ordinal);
        Assert.Contains("\"MaxOutputTokens\": 512", appSettings, StringComparison.Ordinal);
        Assert.Contains("\"ReclamationIntervalSeconds\": 300", appSettings, StringComparison.Ordinal);
        using (var appSettingsDocument = System.Text.Json.JsonDocument.Parse(appSettings))
        {
            // Chat is on by default; Press Infra grants the BFF this model (#428).
            var chat = appSettingsDocument.RootElement.GetProperty("Chat");
            Assert.True(chat.GetProperty("Enabled").GetBoolean());
            Assert.Equal("us.amazon.nova-micro-v1:0", chat.GetProperty("ModelId").GetString());
            var usage = appSettingsDocument.RootElement.GetProperty("Usage");
            Assert.Equal("pervaxis-tenant-usage", usage.GetProperty("TableName").GetString());
            Assert.Equal(100000, usage.GetProperty("MonthlyLimits").GetProperty("ai.chat.tokens").GetInt32());
        }

        var host = files.Single(file => file.Key.EndsWith("/Platform/Hosting/ForgeHost.cs", StringComparison.Ordinal)).Value;
        Assert.Contains("options.OperationFilter<ChatEnabledOperationFilter>()", host, StringComparison.Ordinal);
        Assert.Contains("AddAWSService<IAmazonDynamoDB>()", host, StringComparison.Ordinal);
        Assert.Contains("AddGenesisDynamoDbUsage(builder.Configuration.GetSection(\"Usage\"))", host, StringComparison.Ordinal);
        Assert.Contains("AddHostedService<UsageHoldReclaimerService>()", host, StringComparison.Ordinal);
        Assert.DoesNotContain(".Domains.Chat", host, StringComparison.Ordinal);
        var chatModuleSource = files.Single(file => file.Key.EndsWith("/Domains/Chat/ChatModule.cs", StringComparison.Ordinal)).Value;
        Assert.Contains("AddScoped<IChatUsageLedger, GenesisChatUsageLedger>()", chatModuleSource, StringComparison.Ordinal);
        Assert.Contains(files.Keys, path => path.EndsWith("/Platform/Infrastructure/Usage/UsageHoldReclaimerService.cs", StringComparison.Ordinal));

        var project = files.Single(file => file.Key.EndsWith(".csproj", StringComparison.Ordinal)
            && !file.Key.Contains("tests/", StringComparison.Ordinal)).Value;
        Assert.Contains("<PackageReference Include=\"Pervaxis.Genesis.Usage.AWS\" />", project, StringComparison.Ordinal);
        Assert.DoesNotContain("Pervaxis.Core.Abstractions", project, StringComparison.Ordinal);

        var packageVersions = files.Single(file => file.Key.EndsWith("Directory.Packages.props", StringComparison.Ordinal)).Value;
        Assert.Contains("PackageVersion Include=\"Pervaxis.Genesis.Usage.AWS\" Version=\"4.0.7\"", packageVersions, StringComparison.Ordinal);
        Assert.Contains("PackageVersion Include=\"Pervaxis.Core.Abstractions\" Version=\"1.9.0\"", packageVersions, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_ChatFoundationCompiles()
    {
        var manifest = new ForgeManifest
        {
            Product = "loans",
            VerticalSlug = "lending",
            ServiceName = "loan-api-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "loan",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = TestTenancy.InitialTenantId,
            Cognito = TestTenancy.Cognito,
            Database = new DatabaseConfig { Engine = "PostgreSQL", Name = "loans" },
        };

        var root = Path.Combine(Path.GetTempPath(), "forge-chat-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        try
        {
            using var zip = new ZipArchive(new MemoryStream(await new PrintGenerator().GenerateAsync(manifest, "AWS")));
            zip.ExtractToDirectory(root);
            await Run(root, "build", "--verbosity", "minimal");
            var testProject = Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories)
                .Single(path => Path.GetFileNameWithoutExtension(path).EndsWith(".Tests", StringComparison.Ordinal));
            await Run(root, "test", testProject, "--no-restore", "--filter", "FullyQualifiedName~ChatUsage|FullyQualifiedName~ChatToolLoopTests|FullyQualifiedName~ChatToolExecutorTests|FullyQualifiedName~WorkspaceTaskChatToolsTests", "--verbosity", "minimal");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task RestPrint_LambdaRequestScopeIsDisposedAsynchronously()
    {
        // Live 502 on /api/v1/workspace/tasks (#412): the Lambda adapter's synchronous scope.Dispose() threw on
        // Core's IAsyncDisposable-only TenantEfUnitOfWork. Builds the real tenant-ready BFF and runs its own tests.
        var manifest = new ForgeManifest
        {
            Product = "loans",
            VerticalSlug = "lending",
            ServiceName = "loan-api-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "loan",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = TestTenancy.InitialTenantId,
            Cognito = TestTenancy.Cognito,
            Database = new DatabaseConfig { Engine = "PostgreSQL", Name = "loans" },
        };

        var root = Path.Combine(Path.GetTempPath(), "forge-scope-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        try
        {
            using var zip = new ZipArchive(new MemoryStream(await new PrintGenerator().GenerateAsync(manifest, "AWS")));
            zip.ExtractToDirectory(root);
            var host = File.ReadAllText(Directory.GetFiles(root, "ForgeHost.cs", SearchOption.AllDirectories).Single());
            var lambda = host.IndexOf("UseMiddleware<LambdaAsyncScopeDisposalMiddleware>", StringComparison.Ordinal);
            Assert.True(lambda > 0, "the middleware is registered");
            Assert.True(lambda < host.IndexOf("UseMiddleware<CorrelationIdMiddleware>", StringComparison.Ordinal), "it is the outermost middleware");
            await Run(root, "build", "--verbosity", "minimal");
            var testProject = Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories)
                .Single(path => Path.GetFileNameWithoutExtension(path).EndsWith(".Tests", StringComparison.Ordinal));
            var result = await Run(root, "test", testProject, "--no-restore", "--filter", "FullyQualifiedName~LambdaAsyncScopeDisposalTests", "--verbosity", "minimal");
            // A filter that matches nothing also exits 0, so check the three tests really ran.
            Assert.Matches(@"Failed:\s+0, Passed:\s+3,", result);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task<string> Run(string directory, params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
        Assert.True(process.ExitCode == 0, await output + "\n" + await error);
        return await output;
    }
}
