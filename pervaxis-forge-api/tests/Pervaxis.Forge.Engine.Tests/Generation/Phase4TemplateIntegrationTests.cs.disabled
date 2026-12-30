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
using Xunit;
using FluentAssertions;

namespace Pervaxis.Forge.Engine.Tests.Generation;

public class Phase4TemplateIntegrationTests
{
    private ForgeManifest CreateValidManifestWithDomainModules(int moduleCount = 1)
    {
        var specs = new List<DomainModuleSpec>();
        for (int i = 0; i < moduleCount; i++)
        {
            specs.Add(new DomainModuleSpec
            {
                Name = $"Entity{i}",
                PluralName = $"Entities{i}",
                Order = i,
                Description = $"Test entity {i}",
                Fields = new List<FieldSpec>
                {
                    new FieldSpec
                    {
                        Name = "Name",
                        CSharpType = "string",
                        Required = true,
                        MaxLength = 100,
                    },
                    new FieldSpec
                    {
                        Name = "Value",
                        CSharpType = "decimal",
                        Precision = 18,
                        Scale = 2,
                    },
                },
                Indexes = new List<IndexSpec>
                {
                    new IndexSpec
                    {
                        Columns = new[] { "Name" }.ToList(),
                        IsUnique = true,
                    },
                },
            });
        }

        return new ForgeManifest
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
            DomainModules = specs,
        };
    }

    [Fact]
    public void MigrationGenerator_WithSingleModule_GeneratesUpMethod()
    {
        // Arrange
        var manifest = CreateValidManifestWithDomainModules(1);
        var module = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[0],
            "Pervaxis.Test.Service",
            "20261224120000",
            0);

        // Act
        var upMethod = MigrationGenerator.GenerateUpMethod(module);

        // Assert
        upMethod.Should().NotBeNullOrEmpty();
        upMethod.Should().Contain("migrationBuilder.CreateTable");
        upMethod.Should().Contain("\"entities0\"");
        upMethod.Should().Contain("TenantId");
        upMethod.Should().Contain("Id");
    }

    [Fact]
    public void MigrationGenerator_WithSingleModule_GeneratesDownMethod()
    {
        // Arrange
        var manifest = CreateValidManifestWithDomainModules(1);
        var module = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[0],
            "Pervaxis.Test.Service",
            "20261224120000",
            0);

        // Act
        var downMethod = MigrationGenerator.GenerateDownMethod(module);

        // Assert
        downMethod.Should().NotBeNullOrEmpty();
        downMethod.Should().Contain("migrationBuilder.DropTable");
        downMethod.Should().Contain("\"entities0\"");
    }

    [Fact]
    public void MigrationGenerator_WithSingleModule_GeneratesBuildTargetModel()
    {
        // Arrange
        var manifest = CreateValidManifestWithDomainModules(1);
        var module = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[0],
            "Pervaxis.Test.Service",
            "20261224120000",
            0);

        // Act
        var buildTargetModel = MigrationGenerator.GenerateBuildTargetModel(module);

        // Assert
        buildTargetModel.Should().NotBeNullOrEmpty();
        buildTargetModel.Should().Contain("modelBuilder.Entity");
        buildTargetModel.Should().Contain("\"entities0\"");
        buildTargetModel.Should().Contain("HasKey");
    }

    [Fact]
    public void GeneratedDomainModule_WithUpDownCode_PropertiesPopulated()
    {
        // Arrange
        var manifest = CreateValidManifestWithDomainModules(1);
        var module = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[0],
            "Pervaxis.Test.Service",
            "20261224120000",
            0);

        var upMethodCode = MigrationGenerator.GenerateUpMethod(module);
        var downMethodCode = MigrationGenerator.GenerateDownMethod(module);
        var buildTargetModelCode = MigrationGenerator.GenerateBuildTargetModel(module);

        // Act
        var moduleWithCode = module with
        {
            UpMethodCode = upMethodCode,
            DownMethodCode = downMethodCode,
            BuildTargetModelCode = buildTargetModelCode,
        };

        // Assert
        moduleWithCode.UpMethodCode.Should().NotBeNullOrEmpty();
        moduleWithCode.DownMethodCode.Should().NotBeNullOrEmpty();
        moduleWithCode.BuildTargetModelCode.Should().NotBeNullOrEmpty();
        moduleWithCode.UpMethodCode.Should().Be(upMethodCode);
        moduleWithCode.DownMethodCode.Should().Be(downMethodCode);
        moduleWithCode.BuildTargetModelCode.Should().Be(buildTargetModelCode);
    }

    [Fact]
    public void MigrationGenerator_MultipleModules_GenerateSeparateCodes()
    {
        // Arrange
        var manifest = CreateValidManifestWithDomainModules(2);
        var module0 = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[0],
            "Pervaxis.Test.Service",
            "20261224120000",
            0);
        var module1 = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[1],
            "Pervaxis.Test.Service",
            "20261224120000",
            1);

        // Act
        var upMethod0 = MigrationGenerator.GenerateUpMethod(module0);
        var upMethod1 = MigrationGenerator.GenerateUpMethod(module1);

        // Assert
        upMethod0.Should().NotBeNullOrEmpty();
        upMethod1.Should().NotBeNullOrEmpty();
        upMethod0.Should().NotBe(upMethod1);
        upMethod0.Should().Contain("\"entities0\"");
        upMethod1.Should().Contain("\"entities1\"");
    }

    [Fact]
    public void ExtractMigrationIdForAttribute_WithOrderSuffix_RemovesSuffix()
    {
        // Arrange
        var fullMigrationId = "20261224120000_0_AddProduct";

        // Act
        var attributeId = MigrationGenerator.ExtractMigrationIdForAttribute(fullMigrationId);

        // Assert
        attributeId.Should().Be("20261224120000");
    }

    [Fact]
    public void GetMigrationClassName_WithAddPrefix_RemovesPrefix()
    {
        // Arrange
        var methodName = "AddProduct";

        // Act
        var className = MigrationGenerator.GetMigrationClassName(methodName);

        // Assert
        className.Should().Be("Product");
    }

    [Fact]
    public void GeneratedDomainModule_MigrationIdForAttribute_ReturnsExtractedId()
    {
        // Arrange
        var manifest = CreateValidManifestWithDomainModules(1);
        var module = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[0],
            "Pervaxis.Test.Service",
            "20261224120000",
            0);

        // Act
        var attributeId = module.MigrationIdForAttribute;

        // Assert
        attributeId.Should().Be("20261224120000");
    }

    [Fact]
    public void GeneratedDomainModule_MigrationClassName_ReturnsNameWithoutAdd()
    {
        // Arrange
        var manifest = CreateValidManifestWithDomainModules(1);
        var module = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[0],
            "Pervaxis.Test.Service",
            "20261224120000",
            0);

        // Act
        var className = module.MigrationClassName;

        // Assert
        className.Should().NotStartWith("Add");
        module.MigrationMethodName.Should().StartWith("Add");
    }

    [Fact]
    public void MigrationGenerator_WithSystemFields_IncludesAuditColumns()
    {
        // Arrange
        var manifest = CreateValidManifestWithDomainModules(1);
        var module = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[0],
            "Pervaxis.Test.Service",
            "20261224120000",
            0);

        // Act
        var upMethod = MigrationGenerator.GenerateUpMethod(module);

        // Assert
        upMethod.Should().Contain("CreatedAt");
        upMethod.Should().Contain("UpdatedAt");
        upMethod.Should().Contain("DeletedAt");
    }

    [Fact]
    public void MigrationGenerator_WithCompositePK_GeneratesCorrectKey()
    {
        // Arrange
        var manifest = CreateValidManifestWithDomainModules(1);
        var module = DomainModuleMetadataBuilder.BuildSingle(
            manifest.DomainModules[0],
            "Pervaxis.Test.Service",
            "20261224120000",
            0);

        // Act
        var upMethod = MigrationGenerator.GenerateUpMethod(module);

        // Assert
        upMethod.Should().Contain("table.PrimaryKey");
        upMethod.Should().Contain("TenantId");
        upMethod.Should().Contain("Id");
    }
}
