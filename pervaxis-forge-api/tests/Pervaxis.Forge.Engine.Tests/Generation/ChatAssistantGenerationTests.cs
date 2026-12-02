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
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/ChatEnabledAttribute.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/IChatModelClient.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/IKnowledgeRetriever.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/StubChatModelClient.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Services/NothingFoundKnowledgeRetriever.cs", StringComparison.Ordinal));
        Assert.Contains(files.Keys, path => path.EndsWith("/Domains/Chat/Controllers/ChatController.cs", StringComparison.Ordinal));

        var appSettings = files.Single(file => file.Key.EndsWith("/appsettings.json", StringComparison.Ordinal)).Value;
        Assert.Contains("\"Chat\"", appSettings, StringComparison.Ordinal);
        Assert.Contains("\"Enabled\": false", appSettings, StringComparison.Ordinal);
        Assert.Contains("\"DefaultMonthlyTokenLimit\": 1", appSettings, StringComparison.Ordinal);

        var host = files.Single(file => file.Key.EndsWith("/Platform/Hosting/ForgeHost.cs", StringComparison.Ordinal)).Value;
        Assert.Contains("options.OperationFilter<ChatEnabledOperationFilter>()", host, StringComparison.Ordinal);
    }
}
