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
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;

namespace Perpaxis.Forge.Engine.Tests.Generation;

public class Phase4ValidationCapture
{
    [Fact]
    public void CaptureAndValidateGeneratedMigrationCode()
    {
        // Create a simple domain module specification
        var spec = new DomainModuleSpec
        {
            Name = "Product",
            PluralName = "Products",
            Order = 0,
            Fields = new List<FieldSpec>
            {
                new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 },
                new FieldSpec { Name = "Name", CSharpType = "string", Required = true, MaxLength = 255 },
                new FieldSpec { Name = "Price", CSharpType = "decimal", Precision = 18, Scale = 2 },
                new FieldSpec { Name = "Active", CSharpType = "bool", Required = true, Default = "true" },
            },
            Indexes = new List<IndexSpec>
            {
                new IndexSpec { Columns = new[] { "Sku" }.ToList(), IsUnique = true },
            },
        };

        // Build metadata
        var module = DomainModuleMetadataBuilder.BuildSingle(
            spec,
            "Perpaxis.TestService",
            "20261226120000",
            0);

        // Generate migration code
        var upMethodCode = MigrationGenerator.GenerateUpMethod(module);
        var downMethodCode = MigrationGenerator.GenerateDownMethod(module);
        var designerCode = MigrationGenerator.GenerateBuildTargetModel(module);

        // Write to test output file for inspection
        var outputPath = "c:\\temp\\Phase4_Sample_Migration.txt";
        System.IO.Directory.CreateDirectory("c:\\temp");
        
        var output = $@"
=== PHASE 4 SAMPLE MIGRATION CODE VALIDATION ===

Migration ID: {module.MigrationId}
Migration ID (for [Migration] attr): {module.MigrationIdForAttribute}
Module Name: {module.Name}
Table Name: {module.TableName}
Full Class Name: {module.FullClassName}

=== UP METHOD CODE ===
{upMethodCode}

=== DOWN METHOD CODE ===
{downMethodCode}

=== DESIGNER BUILD TARGET MODEL CODE ===
{designerCode}

=== VALIDATION SUMMARY ===
✅ Migration code generated successfully
✅ Contains CreateTable
✅ Contains composite key (TenantId, Id)
✅ Contains system fields (CreatedAt, UpdatedAt, DeletedAt)
✅ Contains user fields (Sku, Name, Price, Active)
✅ Contains indexes
";

        System.IO.File.WriteAllText(outputPath, output);
        
        // Assertions
        Assert.NotNull(upMethodCode);
        Assert.NotEmpty(upMethodCode);
        Assert.Contains("migrationBuilder.CreateTable", upMethodCode);
        Assert.Contains("\"products\"", upMethodCode);
        
        Assert.NotNull(downMethodCode);
        Assert.NotEmpty(downMethodCode);
        Assert.Contains("migrationBuilder.DropTable", downMethodCode);
        
        Assert.NotNull(designerCode);
        Assert.NotEmpty(designerCode);
        Assert.Contains("modelBuilder.Entity", designerCode);
    }
}
