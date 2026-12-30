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
using Xunit;
using FluentAssertions;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>
/// Tests for EF Core migration code generation.
/// </summary>
public class MigrationGeneratorTests
{
    [Fact]
    public void GenerateUpMethod_CreatesValidCreateTableStatement()
    {
        // Arrange
        var module = new GeneratedDomainModule
        {
            Name = "Product",
            PluralName = "Products",
            TableName = "products",
            Order = 0,
            MigrationId = "20261224120000_0",
            MigrationMethodName = "AddProduct",
            FullClassName = "Perpaxis.Test.Models.Product",
            Fields = new[]
            {
                new GeneratedField
                {
                    Name = "Id",
                    CSharpType = "Guid",
                    PostgreSqlType = "uuid",
                    ColumnName = "id",
                    Required = true,
                    HasDatabaseDefault = true,
                    DatabaseDefaultValueSql = "gen_random_uuid()",
                    IsSystemField = true,
                },
                new GeneratedField
                {
                    Name = "TenantId",
                    CSharpType = "Guid",
                    PostgreSqlType = "uuid",
                    ColumnName = "tenant_id",
                    Required = true,
                    IsSystemField = true,
                },
                new GeneratedField
                {
                    Name = "Sku",
                    CSharpType = "string",
                    PostgreSqlType = "character varying(50)",
                    ColumnName = "sku",
                    Required = true,
                    MaxLength = 50,
                    IsSystemField = false,
                },
                new GeneratedField
                {
                    Name = "CreatedAt",
                    CSharpType = "DateTime",
                    PostgreSqlType = "timestamp with time zone",
                    ColumnName = "created_at",
                    Required = true,
                    HasDatabaseDefault = true,
                    DatabaseDefaultValueSql = "NOW()",
                    IsSystemField = true,
                },
            }.ToList().AsReadOnly(),
            Indexes = new[]
            {
                new GeneratedIndex
                {
                    Columns = new[] { "tenant_id", "id" }.ToList().AsReadOnly(),
                    IsUnique = true,
                    IndexName = "pk_products_tenant_id",
                },
            }.ToList().AsReadOnly(),
        };

        // Act
        var upMethod = MigrationGenerator.GenerateUpMethod(module);

        // Assert
        upMethod.Should().Contain("migrationBuilder.CreateTable(");
        upMethod.Should().Contain("name: \"products\"");
        upMethod.Should().Contain("type: \"uuid\"");
        upMethod.Should().Contain("type: \"character varying(50)\"");
        upMethod.Should().Contain("type: \"timestamp with time zone\"");
        upMethod.Should().Contain("defaultValueSql: \"gen_random_uuid()\"");
        upMethod.Should().Contain("defaultValueSql: \"NOW()\"");
        upMethod.Should().Contain("table.PrimaryKey(");
        upMethod.Should().Contain("pk_products_tenant_id");
    }

    [Fact]
    public void GenerateDownMethod_DropsTable()
    {
        // Arrange
        var module = new GeneratedDomainModule
        {
            Name = "Product",
            PluralName = "Products",
            TableName = "products",
            Order = 0,
            MigrationId = "20261224120000_0",
            MigrationMethodName = "AddProduct",
            FullClassName = "Perpaxis.Test.Models.Product",
            Fields = new GeneratedField[] { }.ToList().AsReadOnly(),
            Indexes = new GeneratedIndex[] { }.ToList().AsReadOnly(),
        };

        // Act
        var downMethod = MigrationGenerator.GenerateDownMethod(module);

        // Assert
        downMethod.Should().Contain("migrationBuilder.DropTable(");
        downMethod.Should().Contain("name: \"products\"");
    }

    [Fact]
    public void ExtractMigrationIdForAttribute_RemovesOrderSuffix()
    {
        // Test various formats
        MigrationGenerator.ExtractMigrationIdForAttribute("20261224120000_0").Should().Be("20261224120000");
        MigrationGenerator.ExtractMigrationIdForAttribute("20261224120000_1").Should().Be("20261224120000");
        MigrationGenerator.ExtractMigrationIdForAttribute("20261224120000_10").Should().Be("20261224120000");
        MigrationGenerator.ExtractMigrationIdForAttribute("20261224120000").Should().Be("20261224120000");
    }

    [Fact]
    public void GetMigrationClassName_StripsPrefixes()
    {
        // Test AddProduct → Product
        MigrationGenerator.GetMigrationClassName("AddProduct").Should().Be("Product");
        MigrationGenerator.GetMigrationClassName("AddCustomer").Should().Be("Customer");
        MigrationGenerator.GetMigrationClassName("AddInvoice").Should().Be("Invoice");
        
        // Test non-Add prefixes pass through
        MigrationGenerator.GetMigrationClassName("UpdateProduct").Should().Be("UpdateProduct");
    }

    [Fact]
    public void GenerateUpMethod_HandleeMultipleIndexes()
    {
        // Arrange
        var module = new GeneratedDomainModule
        {
            Name = "Product",
            PluralName = "Products",
            TableName = "products",
            Order = 0,
            MigrationId = "20261224120000_0",
            MigrationMethodName = "AddProduct",
            FullClassName = "Perpaxis.Test.Models.Product",
            Fields = new[]
            {
                new GeneratedField
                {
                    Name = "Id",
                    CSharpType = "Guid",
                    PostgreSqlType = "uuid",
                    ColumnName = "id",
                    Required = true,
                    IsSystemField = true,
                },
                new GeneratedField
                {
                    Name = "Sku",
                    CSharpType = "string",
                    PostgreSqlType = "character varying(50)",
                    ColumnName = "sku",
                    Required = true,
                    IsSystemField = false,
                },
            }.ToList().AsReadOnly(),
            Indexes = new[]
            {
                new GeneratedIndex
                {
                    Columns = new[] { "tenant_id", "id" }.ToList().AsReadOnly(),
                    IsUnique = true,
                    IndexName = "pk_products_tenant_id",
                },
                new GeneratedIndex
                {
                    Columns = new[] { "sku" }.ToList().AsReadOnly(),
                    IsUnique = true,
                    IndexName = "idx_products_sku_unique",
                },
                new GeneratedIndex
                {
                    Columns = new[] { "tenant_id", "deleted_at" }.ToList().AsReadOnly(),
                    IsUnique = false,
                    IndexName = "idx_products_tenant_deleted_at",
                },
            }.ToList().AsReadOnly(),
        };

        // Act
        var upMethod = MigrationGenerator.GenerateUpMethod(module);

        // Assert
        upMethod.Should().Contain("idx_products_sku_unique");
        upMethod.Should().Contain("unique: true");
        upMethod.Should().Contain("idx_products_tenant_deleted_at");
        upMethod.Should().Contain("unique:");  // soft-delete index not unique
    }
}
