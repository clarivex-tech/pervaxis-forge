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

/// <summary>
/// End-to-end integration tests for Phase 1 (Validation) + Phase 2 (Metadata Generation).
/// </summary>
public class Phase2IntegrationTests
{
    [Fact]
    public void ValidManifestWithDomainModules_ProducesCompleteMetadata()
    {
        // Arrange: Create a valid manifest with domain modules
        var manifest = new ForgeManifest
        {
            Product = "Fiat",
            VerticalSlug = "fiat",
            ServiceName = "billing-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "fiat",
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
                    Name = "Invoice",
                    PluralName = "Invoices",
                    Description = "Customer invoice entity",
                    Fields =
                    [
                        new FieldSpec { Name = "InvoiceNumber", CSharpType = "string", Required = true, MaxLength = 50 },
                        new FieldSpec { Name = "Amount", CSharpType = "decimal", Required = true, Precision = 18, Scale = 2 },
                        new FieldSpec { Name = "DueDate", CSharpType = "DateTime", Required = true },
                        new FieldSpec { Name = "Status", CSharpType = "string", Required = true, MaxLength = 20, Default = "'pending'" },
                    ],
                    Indexes =
                    [
                        new IndexSpec { Columns = ["InvoiceNumber"], IsUnique = true },
                    ],
                    Order = 0,
                },
                new DomainModuleSpec
                {
                    Name = "Payment",
                    PluralName = "Payments",
                    Description = "Payment records for invoices",
                    Fields =
                    [
                        new FieldSpec { Name = "ReferenceNumber", CSharpType = "string", Required = true, MaxLength = 50 },
                        new FieldSpec { Name = "Amount", CSharpType = "decimal", Required = true, Precision = 18, Scale = 2 },
                        new FieldSpec { Name = "PaidDate", CSharpType = "DateTime", Required = true },
                    ],
                    Indexes = [],
                    Order = 1,
                },
            ]
        };

        var baseNamespace = "Pervaxis.Fiat.BillingService";
        var timestamp = "20261224120000";

        // Act: Build metadata
        var modules = DomainModuleMetadataBuilder.BuildAll(manifest, baseNamespace, timestamp);

        // Assert: Verify complete metadata
        modules.Should().HaveCount(2);

        // First module: Invoice
        var invoice = modules[0];
        invoice.Name.Should().Be("Invoice");
        invoice.PluralName.Should().Be("Invoices");
        invoice.TableName.Should().Be("invoices");
        invoice.Order.Should().Be(0);
        invoice.MigrationId.Should().Be("20261224120000_0");
        invoice.MigrationMethodName.Should().Be("AddInvoice");
        invoice.Description.Should().Be("Customer invoice entity");
        invoice.FullClassName.Should().Be("Pervaxis.Fiat.BillingService.Models.Invoice");
        invoice.IsTenantOwned.Should().BeTrue();
        invoice.HasSoftDelete.Should().BeTrue();

        // User fields + system fields
        invoice.Fields.Count.Should().Be(9); // 4 user + 5 system (Id, TenantId, CreatedAt, UpdatedAt, DeletedAt)

        // Verify specific fields
        invoice.Fields.Should().Contain(f => f.Name == "InvoiceNumber" && f.PostgreSqlType == "character varying(50)");
        invoice.Fields.Should().Contain(f => f.Name == "Amount" && f.PostgreSqlType == "numeric(18,2)");
        invoice.Fields.Should().Contain(f => f.Name == "DueDate" && f.PostgreSqlType == "timestamp with time zone");
        invoice.Fields.Should().Contain(f => f.Name == "Status" && f.Default == "'pending'");

        // Verify indexes: PK + unique sku + soft-delete
        invoice.Indexes.Count.Should().Be(3);
        invoice.Indexes[0].IsUnique.Should().BeTrue(); // Primary key
        invoice.Indexes[1].Columns.Should().Equal("invoice_number"); // Unique index
        invoice.Indexes[1].IsUnique.Should().BeTrue();
        invoice.Indexes[2].Columns.Should().Equal("tenant_id", "deleted_at"); // Soft-delete index

        // Second module: Payment
        var payment = modules[1];
        payment.Name.Should().Be("Payment");
        payment.Order.Should().Be(1);
        payment.MigrationId.Should().Be("20261224120000_1");
        payment.Fields.Count.Should().Be(8); // 3 user + 5 system

        // Verify DbSet property
        invoice.DbSetProperty.Should().Be("public DbSet<Invoice> Invoices { get; set; } = null!;");
        payment.DbSetProperty.Should().Be("public DbSet<Payment> Payments { get; set; } = null!;");

        // Verify namespace helpers
        DomainModuleMetadataBuilder.GetModelsNamespace(baseNamespace).Should().Be("Pervaxis.Fiat.BillingService.Models");
        DomainModuleMetadataBuilder.GetConfigurationNamespace(baseNamespace).Should().Be("Pervaxis.Fiat.BillingService.Data.Configuration");
    }

    [Fact]
    public void DeterministicRegenerationProducesSameResults()
    {
        // Arrange
        var manifest = new ForgeManifest
        {
            Product = "Fiat",
            VerticalSlug = "fiat",
            ServiceName = "billing-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "fiat",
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
                }
            ]
        };

        // Act: Build twice with same timestamp (simulating regeneration)
        var result1 = DomainModuleMetadataBuilder.BuildAll(manifest, "Perpaxis.Test.Service", "20261224120000");
        var result2 = DomainModuleMetadataBuilder.BuildAll(manifest, "Perpaxis.Test.Service", "20261224120000");

        // Assert: Identical results (safe regeneration)
        result1.Count.Should().Be(result2.Count);
        result1[0].MigrationId.Should().Be(result2[0].MigrationId);
        result1[0].TableName.Should().Be(result2[0].TableName);
        result1[0].Fields.Count.Should().Be(result2[0].Fields.Count);
        result1[0].Indexes.Count.Should().Be(result2[0].Indexes.Count);

        // Verify no random elements
        for (int i = 0; i < result1[0].Fields.Count; i++)
        {
            result1[0].Fields[i].ColumnName.Should().Be(result2[0].Fields[i].ColumnName);
            result1[0].Fields[i].PostgreSqlType.Should().Be(result2[0].Fields[i].PostgreSqlType);
        }
    }

    [Fact]
    public void AllSupportedTypesGenerateCorrectMetadata()
    {
        // Arrange: Manifest with all supported field types
        var manifest = new ForgeManifest
        {
            Product = "Test",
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
                    Name = "AllTypes",
                    PluralName = "AllTypesSet",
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
                }
            ]
        };

        // Act
        var modules = DomainModuleMetadataBuilder.BuildAll(manifest, "Perpaxis.Test.Service", "20261224120000");

        // Assert: All types mapped correctly
        var userFields = modules[0].Fields.Where(f => !f.IsSystemField).ToList();
        userFields.Should().HaveCount(9);

        userFields[0].CSharpType.Should().Be("string");
        userFields[0].PostgreSqlType.Should().Be("character varying(100)");

        userFields[1].CSharpType.Should().Be("int");
        userFields[1].PostgreSqlType.Should().Be("integer");

        userFields[2].CSharpType.Should().Be("long");
        userFields[2].PostgreSqlType.Should().Be("bigint");

        userFields[3].CSharpType.Should().Be("decimal");
        userFields[3].PostgreSqlType.Should().Be("numeric(18,2)");

        userFields[4].CSharpType.Should().Be("bool");
        userFields[4].PostgreSqlType.Should().Be("boolean");

        userFields[5].CSharpType.Should().Be("DateTime");
        userFields[5].PostgreSqlType.Should().Be("timestamp with time zone");

        userFields[6].CSharpType.Should().Be("DateTimeOffset");
        userFields[6].PostgreSqlType.Should().Be("timestamp with time zone");

        userFields[7].CSharpType.Should().Be("Guid");
        userFields[7].PostgreSqlType.Should().Be("uuid");

        userFields[8].CSharpType.Should().Be("byte[]");
        userFields[8].PostgreSqlType.Should().Be("bytea");
    }

    [Fact]
    public void MultipleModulesOrderedDeterministically()
    {
        // Arrange: Three modules with specific Order values
        var manifest = new ForgeManifest
        {
            Product = "Test",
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
                new DomainModuleSpec { Name = "C", PluralName = "Cs", Fields = [new FieldSpec { Name = "F", CSharpType = "string", Required = true }], Indexes = [], Order = 2 },
                new DomainModuleSpec { Name = "A", PluralName = "As", Fields = [new FieldSpec { Name = "F", CSharpType = "string", Required = true }], Indexes = [], Order = 0 },
                new DomainModuleSpec { Name = "B", PluralName = "Bs", Fields = [new FieldSpec { Name = "F", CSharpType = "string", Required = true }], Indexes = [], Order = 1 },
            ]
        };

        // Act
        var modules = DomainModuleMetadataBuilder.BuildAll(manifest, "Perpaxis.Test.Service", "20261224120000");

        // Assert: Sorted by Order, not by input order
        modules[0].Name.Should().Be("A");
        modules[0].MigrationId.Should().Be("20261224120000_0");

        modules[1].Name.Should().Be("B");
        modules[1].MigrationId.Should().Be("20261224120000_1");

        modules[2].Name.Should().Be("C");
        modules[2].MigrationId.Should().Be("20261224120000_2");
    }
}
