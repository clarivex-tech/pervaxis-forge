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
using System.Text;
using FluentAssertions;
using Octokit;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Services;

/// <summary>
/// Runs against the real GitHub organization. Skipped unless FORGE_GITHUB_LIVE_TOKEN is set. Creates a temporary
/// repository and always deletes it.
/// </summary>
[Trait("Category", "Integration")]
public sealed class GitHubServiceLiveTests
{
    private const string Org = "clarivex-studio";

    [Fact]
    public async Task CreatePushBranchesDefaultAndProtect_AgainstTheRealOrganization()
    {
        var token = Environment.GetEnvironmentVariable("FORGE_GITHUB_LIVE_TOKEN");
        if (string.IsNullOrWhiteSpace(token))
            return;

        IGitHubClient Client(string t) => new GitHubClient(new ProductHeaderValue("pervaxis-forge-tests")) { Credentials = new Credentials(t) };
        var service = new GitHubService(Client);
        var name = $"forge-livetest-{Guid.NewGuid():N}"[..23];

        (await service.RepositoryExistsAsync(token, Org, name)).Should().BeFalse();
        var url = await service.CreateRepositoryAsync(token, Org, name, "Temporary Forge test repository", isPrivate: true);
        try
        {
            await service.PushInitialCommitAsync(url, token, Zip(), "Pervaxis Forge", "forge@clarivex.tech", ["main", "develop"]);
            await service.SetDefaultBranchAsync(token, Org, name, "develop");
            var protection = await service.ConfigureBranchProtectionAsync(token, Org, name, "main");

            var repo = await Client(token).Repository.Get(Org, name);
            repo.Private.Should().BeTrue();
            repo.DefaultBranch.Should().Be("develop");
            var branches = await Client(token).Repository.Branch.GetAll(Org, name);
            branches.Select(b => b.Name).Should().BeEquivalentTo(["main", "develop"]);
            branches.Select(b => b.Commit.Sha).Distinct().Should().ContainSingle("both branches start from the same commit");
            protection.Should().NotBe(BranchProtectionOutcome.Failed);
        }
        finally
        {
            await service.DeleteRepositoryAsync(token, Org, name);
        }

        (await service.RepositoryExistsAsync(token, Org, name)).Should().BeFalse();
    }

    private static byte[] Zip()
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "README.md", "# Forge live test\n");
            // Workflow files need the token's Workflows permission.
            Write(zip, ".github/workflows/ci.yml", "name: CI\non: workflow_dispatch\njobs:\n  noop:\n    runs-on: ubuntu-latest\n    steps:\n      - run: echo ok\n");
        }
        return buffer.ToArray();
    }

    private static void Write(ZipArchive zip, string path, string content)
    {
        using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false));
        writer.Write(content);
    }
}
