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
using System.Text.RegularExpressions;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;
namespace Pervaxis.Forge.Engine.Tests.Generation;
/// <summary>
/// The CRUDA skills are short entry points to each print's PLAYBOOK, listed in agent/INDEX.md with the prompt a
/// developer types. An INDEX row that names a missing skill would send agents to a file that does not exist.
/// </summary>
public sealed class CrudSkillGenerationTests
{
    private static readonly ForgeManifest BffManifest = new()
    {
        Product = "clarivolt", VerticalSlug = "clarivolt", ServiceName = "loan-service", ServiceType = ServiceType.RestApi,
        MultiTenancy = true, InitialTenantId = TestTenancy.InitialTenantId, Cognito = TestTenancy.Cognito,
        ComponentPrefix = "CLV", CloudProvider = "AWS", Database = new DatabaseConfig { Engine = "postgresql", Name = "loans" },
    };

    private static readonly ForgeManifest UiManifest = new()
    {
        Product = "loans", VerticalSlug = "lending", ServiceName = "lending-ui", ComponentPrefix = "len",
        ServiceType = ServiceType.Monolithic, CloudProvider = "AWS", UiTargets = ["web"], AngularAuth = TestTenancy.AngularAuth,
    };

    private static async Task<Dictionary<string, string>> AgentFilesAsync(ForgeManifest manifest)
    {
        using var zip = new ZipArchive(new MemoryStream(await new PrintGenerator(new FixedGenesisVersionResolver("3.8.0")).GenerateAsync(manifest, "AWS")));
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in zip.Entries)
        {
            var path = "/" + entry.FullName.Replace('\\', '/');
            var at = path.IndexOf("/agent/", StringComparison.Ordinal);
            if (at < 0 || string.IsNullOrEmpty(entry.Name)) continue;
            using var reader = new StreamReader(entry.Open());
            files[path[(at + "/agent/".Length)..]] = reader.ReadToEnd();
        }

        return files;
    }

    [Fact]
    public async Task Bff_print_gets_the_postgres_crud_pointer_skill()
    {
        var files = await AgentFilesAsync(BffManifest);

        var skill = files["skills/postgres-crud.md"];
        Assert.Contains("How to ask: `Build BFF CRUDA for <Entity>, stored in Postgres.", skill);
        Assert.Contains("`PLAYBOOK.md`", skill);
        Assert.Contains("skills/add-migration.md", skill);
        Assert.Contains("`clarivolt-ui`", skill);
        Assert.DoesNotContain("{{", skill);
        Assert.Contains("| `skills/postgres-crud.md` |", files["INDEX.md"]);
        Assert.Contains("How to ask: `Build BFF CRUDA for the Frappe DocType", files["skills/frappe-doctype-crud.md"]);
    }

    [Fact]
    public async Task Ui_print_gets_the_bff_crud_pointer_skill()
    {
        var files = await AgentFilesAsync(UiManifest);

        var skill = files["skills/bff-crud.md"];
        Assert.Contains("How to ask: `Build UI CRUDA screens for the <Entity> BFF endpoints.", skill);
        Assert.Contains("`PLAYBOOK.md`", skill);
        Assert.Contains("apps/lending-ui/src/app/domains/workspace/tasks", skill);
        Assert.Contains("`lending-bff`", skill);
        Assert.DoesNotContain("{{", skill);
        Assert.Contains("| `skills/bff-crud.md` |", files["INDEX.md"]);
        Assert.Contains("How to ask: `Build UI CRUDA screens for the Frappe DocType", files["skills/frappe-doctype-crud.md"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Every_skill_in_the_index_exists(bool bff)
    {
        var files = await AgentFilesAsync(bff ? BffManifest : UiManifest);

        var listed = Regex.Matches(files["INDEX.md"], @"`(skills/[a-z-]+\.md)`").Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.NotEmpty(listed);
        Assert.All(listed, skill => Assert.True(files.ContainsKey(skill), $"INDEX.md lists {skill}, which the print does not contain."));
    }
}
