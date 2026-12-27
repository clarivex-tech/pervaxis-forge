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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Perpaxis.Forge.Engine.Templating;
using Xunit;

namespace Perpaxis.Forge.Engine.Tests.Generation;

public class Phase5EndToEndValidation
{
    private const string TestOutputPath = "c:\\temp\\phase5-generated-bff";

    [Fact]
    public async Task GenerateSampleBFFWithDomainModule()
    {
        // Arrange: Create test manifest with one domain module (Product)
        var manifest = new ForgeManifest
        {
            Product = "SampleProduct",
            VerticalSlug = "sample-vertical",
            ServiceName = "SampleService",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "Sample",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = Guid.NewGuid(),
            Database = new DatabaseConfig { Engine = "postgresql" },
            Cognito = new CognitoConfig 
            { 
                UserPoolId = "us-east-1_xyz123abc",
                ClientIds = ["sampleclient"],
                AdminGroup = "admins",
                AllowApiKey = false,
            },
            DomainModules = new List<DomainModuleSpec>
            {
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Order = 0,
                    Description = "Sample product entity",
                    Fields = new List<FieldSpec>
                    {
                        new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 },
                        new FieldSpec { Name = "Name", CSharpType = "string", Required = true, MaxLength = 255 },
                        new FieldSpec { Name = "Price", CSharpType = "decimal", Required = true, Precision = 18, Scale = 2 },
                        new FieldSpec { Name = "Active", CSharpType = "bool", Required = true, Default = "true" },
                    },
                    Indexes = new List<IndexSpec>
                    {
                        new IndexSpec { Columns = new[] { "Sku" }.ToList(), IsUnique = true },
                    },
                }
            },
        };

        // Act: Build template model and generate files
        var templateModel = TemplateModelBuilder.Build(manifest, "AWS");
        var fileGenerator = new FileGenerator();
        var files = await fileGenerator.GenerateAsync("rest-api", templateModel);

        // Create output directory
        Directory.CreateDirectory(TestOutputPath);

        // Write all files
        int fileCount = 0;
        int migrationFileCount = 0;
        foreach (var file in files)
        {
            var fullPath = Path.Combine(TestOutputPath, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            File.WriteAllText(fullPath, file.Content);
            fileCount++;

            if (file.Path.Contains("Migrations") && file.Path.Contains("Add"))
            {
                migrationFileCount++;
                // Write summary
                File.AppendAllText(Path.Combine(TestOutputPath, "GENERATION_SUMMARY.txt"), 
                    $"Generated migration file: {Path.GetFileName(file.Path)}\n");
            }
        }

        // Assert
        Assert.True(fileCount > 0, "No files generated");
        Assert.True(migrationFileCount > 0, "No migration files generated");
        Assert.True(templateModel.DomainModules.Count > 0, "No domain modules in template model");

        var module = templateModel.DomainModules[0];
        Assert.NotNull(module.UpMethodCode);
        Assert.NotNull(module.DownMethodCode);
        Assert.NotNull(module.BuildTargetModelCode);

        // Write final summary
        var summary = $@"
=== PHASE 5 BFF GENERATION SUMMARY ===
Generated Path: {TestOutputPath}
Total Files Generated: {fileCount}
Migration Files: {migrationFileCount}

Domain Module:
  Name: {module.Name}
  Table: {module.TableName}
  Migration ID: {module.MigrationId}
  [Migration] Attribute: {module.MigrationIdForAttribute}

Generated Files Location: {TestOutputPath}
";
        File.WriteAllText(Path.Combine(TestOutputPath, "SUMMARY.txt"), summary);
    }
}
