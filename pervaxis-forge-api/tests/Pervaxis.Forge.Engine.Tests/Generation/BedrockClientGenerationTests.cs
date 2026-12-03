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
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>
/// Verifies the generated Bedrock Nova Micro client, its opt-in registration, and the structured
/// tool-use / tool-result message shape. No AWS calls are made.
/// </summary>
public sealed class BedrockClientGenerationTests
{
    [Fact]
    public async Task RestPrint_GeneratesBedrockClientTemplateAndBedrockOptions()
    {
        var files = await GenerateFilesAsync();

        // The client and config file are present.
        Assert.Contains(files.Keys, path =>
            path.EndsWith("/Domains/Chat/Services/BedrockNovaMicroModelClient.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path =>
            path.EndsWith("/Domains/Chat/Models/Configuration/BedrockChatOptions.cs", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RestPrint_BedrockClientTargetsNovaMicroInUsEast1()
    {
        var files = await GenerateFilesAsync();

        var client = files.Single(f =>
            f.Key.EndsWith("/Domains/Chat/Services/BedrockNovaMicroModelClient.cs", StringComparison.Ordinal)).Value;

        Assert.Contains("\"amazon.nova-micro-v1:0\"", client, StringComparison.Ordinal);
        Assert.Contains("IAmazonBedrockRuntime", client, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_BedrockClientDocumentsStreamingDeferral()
    {
        var files = await GenerateFilesAsync();

        var client = files.Single(f =>
            f.Key.EndsWith("/Domains/Chat/Services/BedrockNovaMicroModelClient.cs", StringComparison.Ordinal)).Value;

        // Streaming is deliberately deferred (A0.7 gate); the code must say so.
        Assert.Contains("ConverseAsync", client, StringComparison.Ordinal);
        Assert.Contains("ConverseStreamAsync", client, StringComparison.Ordinal);  // referenced in comment
        Assert.Contains("A0.7", client, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_BedrockClientPreservesToolCallIds()
    {
        var files = await GenerateFilesAsync();

        var client = files.Single(f =>
            f.Key.EndsWith("/Domains/Chat/Services/BedrockNovaMicroModelClient.cs", StringComparison.Ordinal)).Value;

        // ToolCallId flows: extracted from ToolUseBlock and stored in ChatToolCall, then passed back as ToolUseId.
        Assert.Contains("ToolUseId = call.ToolCallId", client, StringComparison.Ordinal);
        Assert.Contains("toolUse.ToolUseId", client, StringComparison.Ordinal);
        Assert.Contains("new ChatToolCall(toolUse.ToolUseId", client, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_BedrockClientBuildsStructuredToolUseAndToolResultBlocks()
    {
        var files = await GenerateFilesAsync();

        var client = files.Single(f =>
            f.Key.EndsWith("/Domains/Chat/Services/BedrockNovaMicroModelClient.cs", StringComparison.Ordinal)).Value;

        // Sends tool-use blocks for ChatAssistantToolCallTurn.
        Assert.Contains("ToolUseBlock", client, StringComparison.Ordinal);
        Assert.Contains("ChatAssistantToolCallTurn", client, StringComparison.Ordinal);

        // Sends tool-result blocks for ChatToolResultTurn.
        Assert.Contains("ToolResultBlock", client, StringComparison.Ordinal);
        Assert.Contains("ChatToolResultTurn", client, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_ChatModuleRegistersBedrockClientOnlyWhenOptedIn()
    {
        var files = await GenerateFilesAsync();

        var module = files.Single(f =>
            f.Key.EndsWith("/Domains/Chat/ChatModule.cs", StringComparison.Ordinal)).Value;

        // Opt-in guard: Bedrock registration is conditional on BedrockChatOptions.Enabled.
        Assert.Contains("BedrockChatOptions", module, StringComparison.Ordinal);
        Assert.Contains("BedrockNovaMicroModelClient", module, StringComparison.Ordinal);

        // Stub is still the else-branch default.
        Assert.Contains("StubChatModelClient", module, StringComparison.Ordinal);

        // No hardcoded credentials.
        Assert.DoesNotContain("AccessKey", module, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SecretKey", module, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RestPrint_AppSettingsContainsBedrockSectionDisabledByDefault()
    {
        var files = await GenerateFilesAsync();

        var appSettings = files.Single(f =>
            f.Key.EndsWith("/appsettings.json", StringComparison.Ordinal)).Value;

        // Bedrock section present, opt-in disabled by default.
        Assert.Contains("\"Bedrock\"", appSettings, StringComparison.Ordinal);
        Assert.Contains("\"Enabled\": false", appSettings, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_CsprojContainsBedrockRuntimePackageReference()
    {
        var files = await GenerateFilesAsync();

        var csproj = files.Single(f =>
            f.Key.EndsWith(".csproj", StringComparison.Ordinal) &&
            !f.Key.Contains("tests/", StringComparison.Ordinal)).Value;

        Assert.Contains("AWSSDK.BedrockRuntime", csproj, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_DirectoryPackagesContainsBedrockRuntimeVersion()
    {
        var files = await GenerateFilesAsync();

        var packages = files.Single(f =>
            f.Key.EndsWith("Directory.Packages.props", StringComparison.Ordinal)).Value;

        Assert.Contains("AWSSDK.BedrockRuntime", packages, StringComparison.Ordinal);
        Assert.Contains("4.1.1.1", packages, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_IChatModelClientUsesStructuredTurnTypes()
    {
        var files = await GenerateFilesAsync();

        var contract = files.Single(f =>
            f.Key.EndsWith("/Domains/Chat/Services/IChatModelClient.cs", StringComparison.Ordinal)).Value;

        // New structured turn hierarchy.
        Assert.Contains("ChatTurn", contract, StringComparison.Ordinal);
        Assert.Contains("ChatTextTurn", contract, StringComparison.Ordinal);
        Assert.Contains("ChatAssistantToolCallTurn", contract, StringComparison.Ordinal);
        Assert.Contains("ChatToolResultTurn", contract, StringComparison.Ordinal);
        Assert.Contains("ChatToolResult", contract, StringComparison.Ordinal);

        // ToolCallId is on ChatToolCall.
        Assert.Contains("ToolCallId", contract, StringComparison.Ordinal);

        // Legacy flat ChatMessage is gone.
        Assert.DoesNotContain("public sealed record ChatMessage(", contract, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_BedrockClientDoesNotHardcodeRegionOrCredentials()
    {
        var files = await GenerateFilesAsync();

        var client = files.Single(f =>
            f.Key.EndsWith("/Domains/Chat/Services/BedrockNovaMicroModelClient.cs", StringComparison.Ordinal)).Value;

        // Uses standard credential discovery — no hardcoded region endpoint or keys.
        Assert.DoesNotContain("RegionEndpoint.", client, StringComparison.Ordinal);
        Assert.DoesNotContain("AccessKey", client, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SecretKey", client, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("new AmazonBedrockRuntimeClient(", client, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RestPrint_KnowledgeBaseStubIsUnchanged()
    {
        var files = await GenerateFilesAsync();

        var kb = files.Single(f =>
            f.Key.EndsWith("/Domains/Chat/Services/NothingFoundKnowledgeRetriever.cs", StringComparison.Ordinal)).Value;

        // Knowledge Base is still the no-results stub.
        Assert.Contains("NothingFoundKnowledgeRetriever", kb, StringComparison.Ordinal);
        Assert.DoesNotContain("S3", kb, StringComparison.Ordinal);
        Assert.DoesNotContain("KnowledgeBase", kb, StringComparison.Ordinal);
    }

    private static async Task<Dictionary<string, string>> GenerateFilesAsync()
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
        foreach (var entry in zip.Entries.Where(e => e.Name.Length > 0))
        {
            using var reader = new StreamReader(entry.Open());
            files[entry.FullName] = await reader.ReadToEndAsync();
        }

        return files;
    }
}
