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

using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;
using FluentAssertions;

namespace Pervaxis.Forge.Engine.Tests.Generation;

public class DomainModuleMetadataBuilderTests
{
    private readonly string _baseNamespace = "Pervaxis.Fiat.BillingService";
    private readonly string _migrationTimestamp = "20261224120000";

    [Fact]
    public void BuildSingle_CreatesBasicModule()
    {
        // Arrange
        var spec = new DomainModuleSpec
        {
            Name = "Product",
            PluralName = "Products",
            Fields = [
                new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 },
                new FieldSpec { Name = "Name", CSharpType = "string", Required = true, MaxLength = 255 },
                new FieldSpec { Name = "Price", CSharpType = "decimal", Required = true, Precision = 18, Scale = 2 },
            ],
            Indexes = [
                new IndexSpec { Columns = ["Sku"], IsUnique = true },
            ],
            Order = 0,
        };

        // Act
        var result = DomainModuleMetadataBuilder.BuildSingle(spec, _baseNamespace, _migrationTimestamp, orderSuffix: 0);

        // Assert
        result.Name.Should().Be("Product");
        result.PluralName.Should().Be("Products");
        result.TableName.Should().Be("products");
        result.Order.Should().Be(0);
        result.MigrationId.Should().Be("20261224120000_0");
        result.MigrationMethodName.Should().Be("AddProduct");
        result.FullClassName.Should().Be("Pervaxis.Fiat.BillingService.Models.Product");
        result.IsTenantOwned.Should().BeTrue();
        result.HasSoftDelete.Should().BeTrue();
    }

    [Fact]
    public void BuildSingle_IncludesSystemFields()
    {
        // Arrange
        var spec = new DomainModuleSpec
        {
            Name = "Product",
            PluralName = "Products",
            Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 }],
            Indexes = [],
            Order = 0,
        };

        // Act
        var result = DomainModuleMetadataBuilder.BuildSingle(spec, _baseNamespace, _migrationTimestamp);

        // Assert
        // User fields: Sku
        // System fields: Id, TenantId, CreatedAt, UpdatedAt, DeletedAt = 6 total
        result.Fields.Count.Should().Be(6);

        // Verify system fields are present
        result.Fields.Should().ContainSingle(f => f.Name == "Id");
        result.Fields.Should().ContainSingle(f => f.Name == "TenantId");
        result.Fields.Should().ContainSingle(f => f.Name == "CreatedAt");
        result.Fields.Should().ContainSingle(f => f.Name == "UpdatedAt");
        result.Fields.Should().ContainSingle(f => f.Name == "DeletedAt");
        result.Fields.Should().ContainSingle(f => f.Name == "Sku");

        // Verify system fields have IsSystemField = true
        result.Fields.Where(f => f.IsSystemField).Should().HaveCount(5);
    }

    [Fact]
    public void BuildSingle_MapsStringFieldsCorrectly()
    {
        // Arrange
        var spec = new DomainModuleSpec
        {
            Name = "Product",
            PluralName = "Products",
            Fields = [
                new FieldSpec { Name = "Name", CSharpType = "string", Required = true, MaxLength = 255 },
                new FieldSpec { Name = "Description", CSharpType = "string", Required = false },
            ],
            Indexes = [],
            Order = 0,
        };

        // Act
        var result = DomainModuleMetadataBuilder.BuildSingle(spec, _baseNamespace, _migrationTimestamp);

        // Assert
        var nameField = result.Fields.First(f => f.Name == "Name");
        nameField.PostgreSqlType.Should().Be("character varying(255)");
        nameField.ColumnName.Should().Be("name");
        nameField.Required.Should().BeTrue();
        nameField.MaxLength.Should().Be(255);

        var descField = result.Fields.First(f => f.Name == "Description");
        descField.PostgreSqlType.Should().Be("text");
        descField.ColumnName.Should().Be("description");
        descField.Required.Should().BeFalse();
    }

    [Fact]
    public void BuildSingle_MapsDecimalFieldsCorrectly()
    {
        // Arrange
        var spec = new DomainModuleSpec
        {
            Name = "Product",
            PluralName = "Products",
            Fields = [
                new FieldSpec { Name = "Price", CSharpType = "decimal", Required = true, Precision = 18, Scale = 2 },
                new FieldSpec { Name = "Cost", CSharpType = "decimal", Required = false, Precision = 10, Scale = 4 },
            ],
            Indexes = [],
            Order = 0,
        };

        // Act
        var result = DomainModuleMetadataBuilder.BuildSingle(spec, _baseNamespace, _migrationTimestamp);

        // Assert
        var priceField = result.Fields.First(f => f.Name == "Price");
        priceField.PostgreSqlType.Should().Be("numeric(18,2)");
        priceField.Precision.Should().Be(18);
        priceField.Scale.Should().Be(2);

        var costField = result.Fields.First(f => f.Name == "Cost");
        costField.PostgreSqlType.Should().Be("numeric(10,4)");
        costField.Precision.Should().Be(10);
        costField.Scale.Should().Be(4);
    }

    [Fact]
    public void BuildSingle_CreatesPrimaryKeyIndex()
    {
        // Arrange
        var spec = new DomainModuleSpec
        {
            Name = "Product",
            PluralName = "Products",
            Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 }],
            Indexes = [],
            Order = 0,
        };

        // Act
        var result = DomainModuleMetadataBuilder.BuildSingle(spec, _baseNamespace, _migrationTimestamp);

        // Assert
        // Primary key: (tenant_id, id), soft delete index: (tenant_id, deleted_at) = 2
        result.Indexes.Count.Should().Be(2);
        result.Indexes[0].IsUnique.Should().BeTrue();
        result.Indexes[0].Columns.Should().Equal("tenant_id", "id");
        result.Indexes[0].IndexName.Should().Be("pk_products_tenant_id");
    }

    [Fact]
    public void BuildSingle_IncludesSoftDeleteIndex()
    {
        // Arrange
        var spec = new DomainModuleSpec
        {
            Name = "Product",
            PluralName = "Products",
            Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 }],
            Indexes = [],
            Order = 0,
        };

        // Act
        var result = DomainModuleMetadataBuilder.BuildSingle(spec, _baseNamespace, _migrationTimestamp);

        // Assert
        result.Indexes.Should().Contain(i =>
            i.Columns.SequenceEqual(new[] { "tenant_id", "deleted_at" }) &&
            !i.IsUnique &&
            i.IndexName == "idx_products_tenant_deleted_at");
    }

    [Fact]
    public void BuildSingle_IncludesUserDefinedIndexes()
    {
        // Arrange
        var spec = new DomainModuleSpec
        {
            Name = "Product",
            PluralName = "Products",
            Fields = [
                new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 },
                new FieldSpec { Name = "Name", CSharpType = "string", Required = true, MaxLength = 255 },
            ],
            Indexes = [
                new IndexSpec { Columns = ["Sku"], IsUnique = true },
                new IndexSpec { Columns = ["Name"], IsUnique = false },
            ],
            Order = 0,
        };

        // Act
        var result = DomainModuleMetadataBuilder.BuildSingle(spec, _baseNamespace, _migrationTimestamp);

        // Assert
        // Primary key + soft delete + 2 user indexes = 4
        result.Indexes.Count.Should().Be(4);
        result.Indexes.Should().Contain(i => i.Columns.SequenceEqual(new[] { "sku" }) && i.IsUnique && i.IndexName == "idx_products_sku_unique");
        result.Indexes.Should().Contain(i => i.Columns.SequenceEqual(new[] { "name" }) && !i.IsUnique && i.IndexName == "idx_products_name");
    }

    [Fact]
    public void BuildAll_OrdersDeterministically()
    {
        // Arrange
        var manifest = new ForgeManifest
        {
            Product = "TestProduct",
            VerticalSlug = "test",
            ServiceName = "test-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "test",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = Guid.NewGuid(),
            Database = new DatabaseConfig { Engine = "postgresql" },
            Cognito = new CognitoConfig
            {
                UserPoolId = "us-east-1_Test",
                ClientIds = ["testclient"],
                AdminGroup = "admins",
                AllowApiKey = false,
            },
            DomainModules =
            [
                new DomainModuleSpec
                {
                    Name = "Customer",
                    PluralName = "Customers",
                    Fields = [new FieldSpec { Name = "Email", CSharpType = "string", Required = true, MaxLength = 255 }],
                    Indexes = [],
                    Order = 1, // Second in Order
                },
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 }],
                    Indexes = [],
                    Order = 0, // First in Order
                },
            ]
        };

        // Act
        var result = DomainModuleMetadataBuilder.BuildAll(manifest, _baseNamespace, _migrationTimestamp);

        // Assert
        result.Count.Should().Be(2);
        result[0].Name.Should().Be("Product");
        result[0].MigrationId.Should().Be("20261224120000_0");
        result[1].Name.Should().Be("Customer");
        result[1].MigrationId.Should().Be("20261224120000_1");
    }

    [Fact]
    public void BuildAll_DeterministicRegenerationProducesSameMigrationIds()
    {
        // Arrange
        var manifest = new ForgeManifest
        {
            Product = "TestProduct",
            VerticalSlug = "test",
            ServiceName = "test-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "test",
            CloudProvider = "AWS",
            MultiTenancy = true,
            InitialTenantId = Guid.NewGuid(),
            Database = new DatabaseConfig { Engine = "postgresql" },
            Cognito = new CognitoConfig
            {
                UserPoolId = "us-east-1_Test",
                ClientIds = ["testclient"],
                AdminGroup = "admins",
                AllowApiKey = false,
            },
            DomainModules =
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 }],
                    Indexes = [],
                    Order = 0,
                },
            ]
        };

        // Act - build twice with same timestamp
        var result1 = DomainModuleMetadataBuilder.BuildAll(manifest, _baseNamespace, "20261224120000");
        var result2 = DomainModuleMetadataBuilder.BuildAll(manifest, _baseNamespace, "20261224120000");

        // Assert - same migration IDs (safe regeneration)
        result1[0].MigrationId.Should().Be(result2[0].MigrationId);
        result1[0].MigrationId.Should().Be("20261224120000_0");
    }

    [Fact]
    public void GetModelsNamespace_ReturnsCorrectNamespace()
    {
        // Act
        var result = DomainModuleMetadataBuilder.GetModelsNamespace(_baseNamespace);

        // Assert
        result.Should().Be("Pervaxis.Fiat.BillingService.Models");
    }

    [Fact]
    public void GetConfigurationNamespace_ReturnsCorrectNamespace()
    {
        // Act
        var result = DomainModuleMetadataBuilder.GetConfigurationNamespace(_baseNamespace);

        // Assert
        result.Should().Be("Pervaxis.Fiat.BillingService.Data.Configuration");
    }

    [Fact]
    public void BuildSingle_AllSupportedTypes()
    {
        // Arrange
        var spec = new DomainModuleSpec
        {
            Name = "TestEntity",
            PluralName = "TestEntities",
            Fields =
            [
                new FieldSpec { Name = "StringField", CSharpType = "string", Required = true, MaxLength = 100 },
                new FieldSpec { Name = "IntField", CSharpType = "int", Required = false },
                new FieldSpec { Name = "LongField", CSharpType = "long", Required = false },
                new FieldSpec { Name = "DecimalField", CSharpType = "decimal", Required = false, Precision = 18, Scale = 2 },
                new FieldSpec { Name = "BoolField", CSharpType = "bool", Required = true },
                new FieldSpec { Name = "DateTimeField", CSharpType = "DateTime", Required = false },
                new FieldSpec { Name = "DateTimeOffsetField", CSharpType = "DateTimeOffset", Required = false },
                new FieldSpec { Name = "GuidField", CSharpType = "Guid", Required = false },
                new FieldSpec { Name = "ByteArrayField", CSharpType = "byte[]", Required = false },
            ],
            Indexes = [],
            Order = 0,
        };

        // Act
        var result = DomainModuleMetadataBuilder.BuildSingle(spec, _baseNamespace, _migrationTimestamp);

        // Assert
        var userFields = result.Fields.Where(f => !f.IsSystemField).ToList();
        userFields.Should().HaveCount(9);

        // Verify type mappings
        userFields.First(f => f.Name == "StringField").PostgreSqlType.Should().Be("character varying(100)");
        userFields.First(f => f.Name == "IntField").PostgreSqlType.Should().Be("integer");
        userFields.First(f => f.Name == "LongField").PostgreSqlType.Should().Be("bigint");
        userFields.First(f => f.Name == "DecimalField").PostgreSqlType.Should().Be("numeric(18,2)");
        userFields.First(f => f.Name == "BoolField").PostgreSqlType.Should().Be("boolean");
        userFields.First(f => f.Name == "DateTimeField").PostgreSqlType.Should().Be("timestamp with time zone");
        userFields.First(f => f.Name == "DateTimeOffsetField").PostgreSqlType.Should().Be("timestamp with time zone");
        userFields.First(f => f.Name == "GuidField").PostgreSqlType.Should().Be("uuid");
        userFields.First(f => f.Name == "ByteArrayField").PostgreSqlType.Should().Be("bytea");
    }
}
