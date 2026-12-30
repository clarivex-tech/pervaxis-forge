using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.Validation;
using Xunit;
using FluentAssertions;

namespace Pervaxis.Forge.Engine.Tests.Validation;

public class ManifestValidator_DomainModulesTests
{
    private readonly ManifestValidator validator = new();

    private ForgeManifest CreateValidRestApiManifest(IReadOnlyList<DomainModuleSpec>? domainModules = null) =>
        new()
        {
            Product = "TestProduct",
            VerticalSlug = "test-vertical",
            ServiceName = "test-service",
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
            DomainModules = domainModules ?? [],
        };

    // --- Empty domain modules (backward compatibility) ---

    [Fact]
    public void Validate_EmptyDomainModules_IsValid()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest();

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    // --- Domain modules scope restrictions ---

    [Fact]
    public void Validate_DomainModulesWithGraphQL_ReturnsError()
    {
        // Arrange
        var manifest = new ForgeManifest
        {
            Product = "TestProduct",
            VerticalSlug = "test-vertical",
            ServiceName = "test-service",
            ServiceType = ServiceType.GraphQL,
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
            DomainModules = [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                }
            ],
        };

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("DomainModules are only supported for REST API prints"));
    }

    [Fact]
    public void Validate_DomainModulesWithoutMultiTenancy_ReturnsError()
    {
        // Arrange
        var manifest = new ForgeManifest
        {
            Product = "TestProduct",
            VerticalSlug = "test-vertical",
            ServiceName = "test-service",
            ServiceType = ServiceType.RestApi,
            ComponentPrefix = "Test",
            CloudProvider = "AWS",
            MultiTenancy = false,
            Database = new DatabaseConfig { Engine = "postgresql" },
            Cognito = new CognitoConfig 
            { 
                UserPoolId = "us-east-1_AbC123xyz",
                ClientIds = ["testclient"],
                AdminGroup = "admins",
                AllowApiKey = false,
            },
            DomainModules = [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                }
            ],
        };

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("DomainModules require MultiTenancy=true"));
    }

    [Fact]
    public void Validate_DomainModulesWithoutPostgres_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                }
            ]
        );
        manifest = manifest with { Database = new DatabaseConfig { Engine = "sqlserver" } };

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("DomainModules require a PostgreSQL database"));
    }

    // --- Module naming ---

    [Fact]
    public void Validate_DomainModuleNameNotPascalCase_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "product", // lowercase
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("must be PascalCase"));
    }

    [Fact]
    public void Validate_DomainModuleNameMissing_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("DomainModule name is required"));
    }

    [Fact]
    public void Validate_DomainModulePluralNameNotPascalCase_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "products", // lowercase
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("must be PascalCase"));
    }

    [Fact]
    public void Validate_DuplicateModuleNames_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                },
                new DomainModuleSpec
                {
                    Name = "Product", // duplicate
                    PluralName = "ProductList",
                    Fields = [new FieldSpec { Name = "Name", CSharpType = "string", Required = true }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("declared more than once"));
    }

    // --- Field validation ---

    [Fact]
    public void Validate_ModuleWithNoFields_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("must have at least one field"));
    }

    [Fact]
    public void Validate_FieldNameNotPascalCase_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "sku", CSharpType = "string", Required = true }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("must be PascalCase"));
    }

    [Fact]
    public void Validate_FieldNameReserved_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Id", CSharpType = "string", Required = true }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("is reserved"));
    }

    [Fact]
    public void Validate_UnsupportedCSharpType_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Data", CSharpType = "DataSet", Required = true }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("not supported"));
    }

    [Fact]
    public void Validate_StringFieldWithNegativeMaxLength_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = -1 }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("MaxLength must be positive"));
    }

    [Fact]
    public void Validate_StringFieldWithExcessiveMaxLength_ReturnsWarning()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Description", CSharpType = "string", Required = true, MaxLength = 5000 }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("should not exceed 4000"));
    }

    [Fact]
    public void Validate_DecimalWithoutPrecision_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Price", CSharpType = "decimal", Required = true, Scale = 2 }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("must specify both Precision and Scale"));
    }

    [Fact]
    public void Validate_DecimalScaleExceedsPrecision_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Price", CSharpType = "decimal", Required = true, Precision = 10, Scale = 20 }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("Scale") && e.Contains("cannot exceed Precision"));
    }

    // --- Index validation ---

    [Fact]
    public void Validate_IndexReferencesUndefinedField_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                    Indexes = [new IndexSpec { Columns = ["UndefinedField"], IsUnique = true }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("references undefined field"));
    }

    [Fact]
    public void Validate_IndexWithNoColumns_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                    Indexes = [new IndexSpec { Columns = [], IsUnique = true }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("no columns"));
    }

    // --- Order validation ---

    [Fact]
    public void Validate_NegativeOrder_ReturnsError()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true }],
                    Order = -1,
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.Contains("Order must be non-negative"));
    }

    // --- Valid scenarios ---

    [Fact]
    public void Validate_SingleDomainModuleWithSingleField_IsValid()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 }],
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_MultipleDomainModules_IsValid()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [
                        new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 },
                        new FieldSpec { Name = "Name", CSharpType = "string", Required = true, MaxLength = 200 },
                        new FieldSpec { Name = "Price", CSharpType = "decimal", Required = false, Precision = 18, Scale = 2 },
                    ],
                    Indexes = [new IndexSpec { Columns = ["Sku"], IsUnique = true }],
                    Order = 0,
                },
                new DomainModuleSpec
                {
                    Name = "Customer",
                    PluralName = "Customers",
                    Fields = [
                        new FieldSpec { Name = "Email", CSharpType = "string", Required = true, MaxLength = 255 },
                        new FieldSpec { Name = "Active", CSharpType = "bool", Required = true, Default = "true" },
                    ],
                    Order = 1,
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_AllSupportedFieldTypes_IsValid()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "TestEntity",
                    PluralName = "TestEntities",
                    Fields = [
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
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_DomainModuleWithDescription_IsValid()
    {
        // Arrange
        var manifest = CreateValidRestApiManifest(
            [
                new DomainModuleSpec
                {
                    Name = "Product",
                    PluralName = "Products",
                    Fields = [new FieldSpec { Name = "Sku", CSharpType = "string", Required = true, MaxLength = 50 }],
                    Description = "Product catalog entity",
                }
            ]
        );

        // Act
        var result = validator.Validate(manifest);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
