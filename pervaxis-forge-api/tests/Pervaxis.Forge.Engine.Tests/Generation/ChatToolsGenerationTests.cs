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

/// <summary>Checks the read-only chat tool catalog is generated, and that it exposes only allowlisted read operations.</summary>
public sealed class ChatToolsGenerationTests
{
    [Fact]
    public async Task RestPrint_GeneratesToolCatalogWithOnlyReadOnlyWorkspaceTools()
    {
        var files = await GenerateAsync(includeWorkspaceTasks: null);

        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Tools/ChatToolExecutor.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Platform/Contracts/V1/IChatTool.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Platform/Contracts/V1/ChatToolArguments.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Workspace/Tasks/Chat/WorkspaceTaskChatTools.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Tools/ChatToolExecutorTests.cs", StringComparison.Ordinal));

        var tools = files.Single(file => file.Key.EndsWith("/Domains/Workspace/Tasks/Chat/WorkspaceTaskChatTools.cs", StringComparison.Ordinal)).Value;
        Assert.Contains("\"ListWorkspaceTasks\"", tools, StringComparison.Ordinal);
        Assert.Contains("\"GetWorkspaceTask\"", tools, StringComparison.Ordinal);
        var chatModule = files.Single(file => file.Key.EndsWith("/Domains/Workspace/WorkspaceModule.cs", StringComparison.Ordinal)).Value;
        Assert.Contains("ServiceDescriptor.Scoped<IChatTool, WorkspaceTaskChatTools.ListWorkspaceTasks>()", chatModule, StringComparison.Ordinal);
        Assert.DoesNotContain("CreateAsync", tools, StringComparison.Ordinal);
        Assert.DoesNotContain("UpdateAsync", tools, StringComparison.Ordinal);
        Assert.DoesNotContain("DeleteAsync", tools, StringComparison.Ordinal);
        Assert.DoesNotContain("tenantId", tools, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("userId", tools, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RestPrintWithoutWorkspaceTasks_GeneratesCatalogWithoutWorkspaceTools()
    {
        var files = await GenerateAsync(includeWorkspaceTasks: false);

        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Tools/ChatToolExecutor.cs", StringComparison.Ordinal));
        Assert.DoesNotContain(files.Keys, path => path.EndsWith("/Domains/Workspace/Tasks/Chat/WorkspaceTaskChatTools.cs", StringComparison.Ordinal));
        Assert.DoesNotContain(files.Keys, path => path.EndsWith("/Domains/Chat/Tools/WorkspaceTaskChatToolsTests.cs", StringComparison.Ordinal));
    }

    private static async Task<Dictionary<string, string>> GenerateAsync(bool? includeWorkspaceTasks)
    {
        var manifest = new ForgeManifest
        {
            Product = "loans",
            VerticalSlug = "lending",
            ServiceName = "loan-tools-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "loan",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = TestTenancy.InitialTenantId,
            Cognito = TestTenancy.Cognito,
            Database = new DatabaseConfig { Engine = "PostgreSQL", Name = "loans" },
            IncludeWorkspaceTasks = includeWorkspaceTasks,
        };

        using var zip = new ZipArchive(new MemoryStream(await new PrintGenerator().GenerateAsync(manifest, "AWS")));
        var files = new Dictionary<string, string>();
        foreach (var entry in zip.Entries.Where(entry => entry.Name.Length > 0))
        {
            using var reader = new StreamReader(entry.Open());
            files[entry.FullName] = await reader.ReadToEndAsync();
        }

        return files;
    }
}
