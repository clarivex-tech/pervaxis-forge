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
using System.Linq;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.Naming;
using Pervaxis.Forge.Engine.Templating;
using Xunit;
using FluentAssertions;

namespace Pervaxis.Forge.Engine.Tests.Generation;

public class Phase4SampleMigrationGenerationTests
{
    [Fact]
    public async Task FileGenerator_WithDomainModules_GeneratesMigrationFiles()
    {
        // Arrange: Create a test manifest with one domain module
        var manifest = new ForgeManifest
        {
            Product = "TestProduct",
            VerticalSlug = "test-vertical",
            ServiceName = "TestService",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "Test",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = Guid.NewGuid(),
            Database = new DatabaseConfig { Engine = "postgresql" },
            Cognito = new CognitoConfig 
            { 
                UserPoolId = "us-east-1_AbC123xyz",
                ClientIds = ["testclient"],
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
                    Fields = new List<FieldSpec>
                    {
                        new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 },
                        new FieldSpec { Name = "Name", CSharpType = "string", Required = true, MaxLength = 255 },
                        new FieldSpec { Name = "Price", CSharpType = "decimal", Precision = 18, Scale = 2 },
                    },
                    Indexes = new List<IndexSpec>
                    {
                        new IndexSpec { Columns = new[] { "Sku" }.ToList(), IsUnique = true },
                    },
                }
            },
        };

        // Act: Build template model (simulates what PrintGenerator does)
        var templateModel = TemplateModelBuilder.Build(manifest, "AWS");
        
        // Assert: Verify domain modules were processed with migration code
        templateModel.DomainModules.Should().HaveCount(1);
        var module = templateModel.DomainModules[0];
        
        // Check basic properties
        module.Name.Should().Be("Product");
        module.PluralName.Should().Be("Products");
        module.TableName.Should().Be("products");
        
        // Check migration code was generated
        module.UpMethodCode.Should().NotBeNullOrEmpty();
        module.DownMethodCode.Should().NotBeNullOrEmpty();
        module.BuildTargetModelCode.Should().NotBeNullOrEmpty();
        
        // Check Up method contains CreateTable
        module.UpMethodCode.Should().Contain("migrationBuilder.CreateTable");
        module.UpMethodCode.Should().Contain("\"products\"");
        module.UpMethodCode.Should().Contain("Sku");
        module.UpMethodCode.Should().Contain("Name");
        module.UpMethodCode.Should().Contain("Price");
        module.UpMethodCode.Should().Contain("TenantId");
        module.UpMethodCode.Should().Contain("Id");
        module.UpMethodCode.Should().Contain("CreatedAt");
        module.UpMethodCode.Should().Contain("UpdatedAt");
        module.UpMethodCode.Should().Contain("DeletedAt");
        
        // Check Down method contains DropTable
        module.DownMethodCode.Should().Contain("migrationBuilder.DropTable");
        module.DownMethodCode.Should().Contain("\"products\"");
        
        // Check Designer code contains BuildTargetModel
        module.BuildTargetModelCode.Should().Contain("modelBuilder.Entity");
        module.BuildTargetModelCode.Should().Contain("\"products\"");
        
        // Check computed properties
        module.MigrationIdForAttribute.Should().NotBeNullOrEmpty();
        module.MigrationIdForAttribute.Should().Match("2026*");  // Starts with current year
        module.MigrationClassName.Should().Be("Product");
    }

    [Fact]
    public async Task MigrationGenerator_ProducesValidCSharpSyntax()
    {
        // Arrange
        var manifest = new ForgeManifest
        {
            Product = "OrderService",
            VerticalSlug = "order-vertical",
            ServiceName = "OrderService",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "Order",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = Guid.NewGuid(),
            Database = new DatabaseConfig { Engine = "postgresql" },
            Cognito = new CognitoConfig 
            { 
                UserPoolId = "us-east-1_xyz123",
                ClientIds = ["orderclient"],
                AdminGroup = "admins",
                AllowApiKey = false,
            },
            DomainModules = new List<DomainModuleSpec>
            {
                new DomainModuleSpec
                {
                    Name = "Order",
                    PluralName = "Orders",
                    Order = 0,
                    Fields = new List<FieldSpec>
                    {
                        new FieldSpec { Name = "OrderNumber", CSharpType = "string", Required = true, MaxLength = 50 },
                        new FieldSpec { Name = "Total", CSharpType = "decimal", Precision = 18, Scale = 2 },
                    },
                }
            },
        };

        // Act
        var templateModel = TemplateModelBuilder.Build(manifest, "AWS");
        var module = templateModel.DomainModules[0];

        // Assert: Verify code contains valid C# syntax
        module.UpMethodCode.Should().Contain("table.Column<Guid>");
        module.UpMethodCode.Should().Contain("table.Column<string>");
        module.UpMethodCode.Should().Contain("table.Column<decimal>");
        module.UpMethodCode.Should().Contain("table.Column<DateTime>");
        
        // Should not have obviously broken syntax
        module.UpMethodCode.Should().NotContain("<<");
        module.UpMethodCode.Should().NotContain(">>");
        
        // Should have proper attribute and class structure indicators
        module.BuildTargetModelCode.Should().Contain("b.ToTable");
        module.BuildTargetModelCode.Should().Contain("b.HasKey");
    }
}
