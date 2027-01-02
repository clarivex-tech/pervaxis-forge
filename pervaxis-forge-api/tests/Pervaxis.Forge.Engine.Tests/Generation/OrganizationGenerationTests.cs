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
using FluentAssertions;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>
/// Organization Management: a tenant-ready REST print gets the Platform/Organization code, the read contract, the
/// <c>AddOrganization</c> migration with its snapshot entries and the print's own tests. The generator builds only tenant-ready prints today, and every Organization template is guarded by the same condition as the other tenancy code.
/// </summary>
public class OrganizationGenerationTests
{
    private static readonly string[] Tables =
    [
        "organization_locations", "organization_departments", "organization_teams",
        "organization_designations", "organization_employees", "organization_counters",
    ];

    private static ForgeManifest Manifest() => new()
    {
        Product = "clarivolt",
        VerticalSlug = "clarivolt",
        ServiceName = "loan-service",
        ServiceType = ServiceType.RestApi,
        MultiTenancy = true,
        InitialTenantId = TestTenancy.InitialTenantId,
        Cognito = TestTenancy.Cognito,
        ComponentPrefix = "CLV",
        CloudProvider = "AWS",
        Database = new DatabaseConfig { Engine = "postgresql", Name = "loans" },
        GenesisModules = [],
    };

    private static async Task<Dictionary<string, string>> GenerateAsync(ForgeManifest manifest)
    {
        var bytes = await new PrintGenerator(new FixedGenesisVersionResolver("3.8.0")).GenerateAsync(manifest, "AWS");
        using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(bytes), System.IO.Compression.ZipArchiveMode.Read);
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in archive.Entries.Where(e => !string.IsNullOrEmpty(e.Name)))
        {
            using var reader = new StreamReader(entry.Open());
            files[entry.FullName.Replace('\\', '/')] = reader.ReadToEnd();
        }
        return files;
    }

    private static string Single(Dictionary<string, string> files, string suffix) =>
        files.Single(file => file.Key.EndsWith(suffix, StringComparison.Ordinal)).Value;

    [Fact]
    public async Task TenantReadyPrint_GetsTheOrganizationCodeInThePlatformFolder()
    {
        var files = await GenerateAsync(Manifest());

        string[] expected =
        [
            "Platform/Organization/Data/Location.cs", "Platform/Organization/Data/Department.cs", "Platform/Organization/Data/Team.cs",
            "Platform/Organization/Data/Designation.cs", "Platform/Organization/Data/Employee.cs", "Platform/Organization/Data/OrganizationCounter.cs",
            "Platform/Organization/Services/LocationService.cs", "Platform/Organization/Services/DepartmentService.cs",
            "Platform/Organization/Services/TeamService.cs", "Platform/Organization/Services/DesignationService.cs",
            "Platform/Organization/Services/EmployeeService.cs", "Platform/Organization/Services/OrganizationQueries.cs",
            "Platform/Organization/Controllers/LocationsController.cs", "Platform/Organization/Controllers/DepartmentsController.cs",
            "Platform/Organization/Controllers/TeamsController.cs", "Platform/Organization/Controllers/DesignationsController.cs",
            "Platform/Organization/Controllers/EmployeesController.cs", "Platform/Contracts/V1/IOrganizationQueries.cs",
        ];
        foreach (var path in expected)
            files.Keys.Should().Contain(key => key.EndsWith(path, StringComparison.Ordinal), path);
        files.Keys.Where(key => key.Contains("/Platform/Organization/", StringComparison.Ordinal))
            .Should().OnlyContain(key => key.EndsWith(".cs", StringComparison.Ordinal));
        Single(files, "Platform/Hosting/ForgeHost.cs").Should().Contain("builder.Services.AddOrganizationManagement();");
        files.Keys.Should().Contain(key => key.EndsWith("Organization/OrganizationServiceTests.cs", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TenantReadyPrint_AppendsTheOrganizationMigrationAndSnapshotEntries()
    {
        var files = await GenerateAsync(Manifest());

        var migration = Single(files, "AddOrganization.cs");
        migration.Should().Contain("[Migration(\"20270102000000_AddOrganization\")]");
        Tables.Should().OnlyContain(table => migration.Contains($"name: \"{table}\"", StringComparison.Ordinal));
        var snapshot = Single(files, "ModelSnapshot.cs");
        Tables.Should().OnlyContain(table => snapshot.Contains($"\"{table}\"", StringComparison.Ordinal));
        // The chain is preserved: the older migrations are still there and the new one sorts after the last platform one.
        files.Keys.Should().Contain(key => key.EndsWith("20261208000000_AddPlatformUserLinks.cs", StringComparison.Ordinal));
        string.CompareOrdinal("20270102000000", "20261208000000").Should().BePositive();
    }

    [Fact]
    public async Task Migration_IsAdditiveOnly()
    {
        var files = await GenerateAsync(Manifest());

        var migration = Single(files, "AddOrganization.cs");
        migration.Should().NotContain("DropColumn").And.NotContain("RenameColumn").And.NotContain("RenameTable").And.NotContain("AlterColumn");
        var up = migration[..migration.IndexOf("protected override void Down", StringComparison.Ordinal)];
        up.Should().NotContain("DropTable");
    }

    [Fact]
    public async Task Controllers_ReadWithASignedInUser_AndWriteWithTheTenantAdminPolicy()
    {
        var files = await GenerateAsync(Manifest());

        var baseController = Single(files, "Organization/Controllers/OrganizationControllerBase.cs");
        baseController.Should().Contain("AuthorizationPolicyExtensions.AdminOnlyPolicy");
        baseController.Should().NotContain("PlatformAdminPolicy");
        baseController.Should().Contain("If-Match");
        foreach (var (file, route) in new[]
        {
            ("LocationsController.cs", "api/v1/organization/locations"), ("DepartmentsController.cs", "api/v1/organization/departments"),
            ("TeamsController.cs", "api/v1/organization/teams"), ("DesignationsController.cs", "api/v1/organization/designations"),
            ("EmployeesController.cs", "api/v1/organization/employees"),
        })
        {
            var controller = Single(files, "Organization/Controllers/" + file);
            controller.Should().Contain($"\"{route}\"");
            // POST, PUT and DELETE each carry the admin policy; the two GET actions do not.
            controller.Split("[Authorize(Policy = AdminPolicy)]").Length.Should().Be(4, file);
        }
    }

    [Fact]
    public async Task EmployeeService_TakesTheNextNumberInOneAtomicStatementInsideTheTransaction()
    {
        var files = await GenerateAsync(Manifest());

        var service = Single(files, "Organization/Services/EmployeeService.cs");
        service.Should().Contain("ON CONFLICT").And.Contain("RETURNING").And.Contain("BeginTransactionAsync");
        service.Should().Contain("EMP-{value:D6}");
        service.Should().Contain("CreateExecutionStrategy");
        service.Should().NotContain("MaxAsync");
    }

    [Fact]
    public async Task Entities_AreTenantOwned_AndForeignKeysIncludeTheTenant()
    {
        var files = await GenerateAsync(Manifest());

        Single(files, "Organization/Data/OrganizationRecord.cs").Should().Contain("TenantEntity<Guid>");
        Single(files, "Organization/Data/OrganizationCounter.cs").Should().Contain("[SharedEntity]");
        foreach (var file in new[] { "DepartmentConfiguration.cs", "TeamConfiguration.cs", "EmployeeConfiguration.cs" })
        {
            var configuration = Single(files, "Organization/Data/Configurations/" + file);
            configuration.Should().Contain("HasForeignKey(\"TenantId\"");
            configuration.Should().Contain("DeleteBehavior.Restrict");
        }
        foreach (var file in new[] { "LocationConfiguration.cs", "DepartmentConfiguration.cs", "TeamConfiguration.cs", "DesignationConfiguration.cs" })
            Single(files, "Organization/Data/Configurations/" + file).Should().Contain(".IsUnique()");
    }

    [Fact]
    public async Task ReadContract_ExposesNoOrganizationEntity()
    {
        var files = await GenerateAsync(Manifest());

        var contract = Single(files, "Platform/Contracts/V1/IOrganizationQueries.cs");
        contract.Should().Contain("namespace Pervaxis.Forge.Contracts.V1;");
        contract.Should().Contain("FindEmployeeByUsernameAsync").And.Contain("ListDepartmentsAsync");
        contract.Should().NotContain(".Platform.Organization");
        Single(files, "Platform/Organization/OrganizationServiceCollectionExtensions.cs")
            .Should().Contain("AddScoped<IOrganizationQueries, OrganizationQueries>()");
    }
}
