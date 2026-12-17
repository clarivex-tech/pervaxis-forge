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

/// <summary>Checks the domain CRUD standard is generated and linked from the developer reference.</summary>
public sealed class DomainCrudDocumentationTests
{
    [Fact]
    public async Task DomainCrudStandardIsGeneratedAndLinked()
    {
        var manifest = new ForgeManifest
        {
            Product = "example", VerticalSlug = "example", ServiceName = "domain-crud-service",
            ComponentPrefix = "exm", CloudProvider = "AWS", ServiceType = ServiceType.RestApi,
            InitialTenantId = TestTenancy.InitialTenantId, MultiTenancy = true,
            Cognito = TestTenancy.Cognito,
            Database = new DatabaseConfig { Engine = "postgresql", Name = "example" },
        };
        using var zip = new ZipArchive(new MemoryStream(await new PrintGenerator().GenerateAsync(manifest, "AWS")));
        var files = new Dictionary<string, string>();
        foreach (var entry in zip.Entries.Where(entry => entry.Name.Length > 0))
        {
            using var reader = new StreamReader(entry.Open());
            files[entry.FullName] = await reader.ReadToEndAsync();
        }

        var guide = files["legacy_documents/DeveloperReference/DomainCrud.md"];
        Assert.Contains("/api/v1/{name}", guide);
        Assert.Contains("Frappe", guide);
        Assert.DoesNotContain("{{", guide);
        Assert.Contains("(DomainCrud.md)", files["legacy_documents/DeveloperReference/README.md"]);
    }
}
