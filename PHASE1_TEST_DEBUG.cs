// Debug script to see what validation errors we're getting
using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.Validation;

var manifest = new ForgeManifest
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
        ClientIds = ["test-client"],
        AdminGroup = "admins",
    },
    DomainModules = [],
};

var validator = new ManifestValidator();
var result = validator.Validate(manifest);

Console.WriteLine("Is valid: " + result.IsValid);
Console.WriteLine("Errors:");
foreach (var error in result.Errors)
{
    Console.WriteLine("  - " + error);
}
