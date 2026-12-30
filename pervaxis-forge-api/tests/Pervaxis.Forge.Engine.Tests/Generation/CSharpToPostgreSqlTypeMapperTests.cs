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

public class CSharpToPostgreSqlTypeMapperTests
{
    [Theory]
    [InlineData("string", null, "text")]
    [InlineData("string", 50, "character varying(50)")]
    [InlineData("string", 255, "character varying(255)")]
    [InlineData("string", 4000, "character varying(4000)")]
    public void MapToDatabaseType_StringTypes(string csharpType, int? maxLength, string expected)
    {
        // Act
        var result = CSharpToPostgreSqlTypeMapper.MapToDatabaseType(csharpType, maxLength);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("int", "integer")]
    [InlineData("long", "bigint")]
    [InlineData("bool", "boolean")]
    [InlineData("Guid", "uuid")]
    [InlineData("DateTime", "timestamp with time zone")]
    [InlineData("DateTimeOffset", "timestamp with time zone")]
    [InlineData("byte[]", "bytea")]
    public void MapToDatabaseType_CommonTypes(string csharpType, string expected)
    {
        // Act
        var result = CSharpToPostgreSqlTypeMapper.MapToDatabaseType(csharpType);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("decimal", null, null, "numeric(18,2)")]
    [InlineData("decimal", 10, 2, "numeric(10,2)")]
    [InlineData("decimal", 18, 4, "numeric(18,4)")]
    [InlineData("decimal", 28, 2, "numeric(28,2)")]
    public void MapToDatabaseType_DecimalTypes(string csharpType, int? precision, int? scale, string expected)
    {
        // Act
        var result = CSharpToPostgreSqlTypeMapper.MapToDatabaseType(csharpType, precision: precision, scale: scale);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void MapToDatabaseType_UnsupportedType_ThrowsException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            CSharpToPostgreSqlTypeMapper.MapToDatabaseType("DataSet"));
        ex.Message.Should().Contain("not supported");
    }

    [Theory]
    [InlineData("string")]
    [InlineData("byte[]")]
    public void IsReferenceType_ReturnsTrue(string csharpType)
    {
        // Act
        var result = CSharpToPostgreSqlTypeMapper.IsReferenceType(csharpType);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("int")]
    [InlineData("long")]
    [InlineData("decimal")]
    [InlineData("bool")]
    [InlineData("Guid")]
    [InlineData("DateTime")]
    public void IsReferenceType_ReturnsFalse(string csharpType)
    {
        // Act
        var result = CSharpToPostgreSqlTypeMapper.IsReferenceType(csharpType);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("ProductName", "product_name")]
    [InlineData("SKU", "s_k_u")]
    [InlineData("Id", "id")]
    [InlineData("CompanyId", "company_id")]
    [InlineData("IsActive", "is_active")]
    public void PropertyNameToColumnName_ConvertsPascalToSnakeCase(string propertyName, string expected)
    {
        // Act
        var result = CSharpToPostgreSqlTypeMapper.PropertyNameToColumnName(propertyName);

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("Products", "products")]
    [InlineData("CustomerOrders", "customer_orders")]
    [InlineData("CompanyMetadata", "company_metadata")]
    public void ToSnakeCase_ConvertsPascalToSnakeCase(string name, string expected)
    {
        // Act
        var result = CSharpToPostgreSqlTypeMapper.ToSnakeCase(name);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void GetEfCoreColumnType_ReturnsCorrectType()
    {
        // Act & Assert
        CSharpToPostgreSqlTypeMapper.GetEfCoreColumnType("string").Should().Be("string");
        CSharpToPostgreSqlTypeMapper.GetEfCoreColumnType("int").Should().Be("int");
        CSharpToPostgreSqlTypeMapper.GetEfCoreColumnType("Guid").Should().Be("Guid");
    }

    [Fact]
    public void GetStandardDatabaseDefault_IdFieldGetsUuidGeneration()
    {
        // Act
        var result = CSharpToPostgreSqlTypeMapper.GetStandardDatabaseDefault("Guid", isIdField: true);

        // Assert
        result.Should().Be("gen_random_uuid()");
    }

    [Fact]
    public void GetStandardDatabaseDefault_NonIdFieldReturnsNull()
    {
        // Act
        var result = CSharpToPostgreSqlTypeMapper.GetStandardDatabaseDefault("Guid", isIdField: false);

        // Assert
        result.Should().BeNull();
    }
}
