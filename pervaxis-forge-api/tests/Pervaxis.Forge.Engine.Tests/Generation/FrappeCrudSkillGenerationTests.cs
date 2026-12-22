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
using System.IO.Compression;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;
namespace Pervaxis.Forge.Engine.Tests.Generation;
/// <summary>
/// Agents read the print, not Forge, so each BFF and UI print carries its own Frappe DocType CRUDA skill. A BFF
/// without a Frappe client gets a stop notice instead of instructions it cannot follow.
/// </summary>
public sealed class FrappeCrudSkillGenerationTests
{
    private const string SkillSuffix = "/agent/skills/frappe-doctype-crud.md";

    private static ForgeManifest Bff(bool withFrappe) => new()
    {
        Product = "clarivolt", VerticalSlug = "clarivolt", ServiceName = "loan-service", ServiceType = ServiceType.RestApi,
        MultiTenancy = true, InitialTenantId = TestTenancy.InitialTenantId, Cognito = TestTenancy.Cognito,
        ComponentPrefix = "CLV", CloudProvider = "AWS", Database = new DatabaseConfig { Engine = "postgresql", Name = "loans" },
        GenesisModules = withFrappe ? ["frappe"] : [],
        Frappe = withFrappe ? new FrappeConfig("https://acme.frappe.cloud", "arn:aws:secretsmanager:us-east-1:123456789012:secret:frappe-abc") : null,
    };

    private static async Task<(string Skill, string Index)> ReadAsync(ForgeManifest manifest)
    {
        using var zip = new ZipArchive(new MemoryStream(await new PrintGenerator(new FixedGenesisVersionResolver("3.8.0")).GenerateAsync(manifest, "AWS")));
        string Read(string suffix)
        {
            var entry = Assert.Single(zip.Entries, e => ("/" + e.FullName.Replace('\\', '/')).EndsWith(suffix, StringComparison.Ordinal));
            using var reader = new StreamReader(entry.Open());
            return reader.ReadToEnd();
        }

        return (Read(SkillSuffix), Read("/agent/INDEX.md"));
    }

    [Fact]
    public async Task Bff_with_frappe_gets_the_full_skill()
    {
        var (skill, index) = await ReadAsync(Bff(withFrappe: true));

        Assert.Contains("# Skill: CRUDA for a Frappe DocType (BFF)", skill);
        Assert.Contains("## 3. Tenant isolation", skill);
        Assert.Contains("IFrappeClient", skill);
        Assert.Contains("`clarivolt-ui`", skill);
        Assert.DoesNotContain("## Stop: this print has no Frappe client", skill);
        Assert.DoesNotContain("{{", skill);
        Assert.Contains("`skills/frappe-doctype-crud.md`", index);
    }

    [Fact]
    public async Task Bff_without_frappe_gets_the_stop_notice()
    {
        var (skill, _) = await ReadAsync(Bff(withFrappe: false));

        Assert.Contains("## Stop: this print has no Frappe client", skill);
        Assert.DoesNotContain("## 3. Tenant isolation", skill);
        Assert.DoesNotContain("{{", skill);
    }

    [Fact]
    public async Task Ui_print_gets_its_skill()
    {
        var manifest = new ForgeManifest
        {
            Product = "loans", VerticalSlug = "lending", ServiceName = "lending-ui", ComponentPrefix = "len",
            ServiceType = ServiceType.Monolithic, CloudProvider = "AWS", UiTargets = ["web"], AngularAuth = TestTenancy.AngularAuth,
        };
        var (skill, index) = await ReadAsync(manifest);

        Assert.Contains("# Skill: CRUDA screens for a Frappe DocType (UI)", skill);
        Assert.Contains("`lending-bff`", skill);
        Assert.Contains("apps/lending-ui/src/app/domains/workspace/tasks", skill);
        Assert.DoesNotContain("{{", skill);
        Assert.Contains("`skills/frappe-doctype-crud.md`", index);
    }
}
