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
using Moq;
using Octokit;
using Pervaxis.Forge.Api.Services;
using Xunit;
using GitRepository = LibGit2Sharp.Repository;

namespace Pervaxis.Forge.Api.Tests.Services;

/// <summary>
/// The first push of a print, against a local bare repository (no network). GitHub never runs push-triggered workflows
/// in a repository whose first push creates several branches that already contain workflows, so each branch is pushed
/// on its own, main first (issue #385).
/// </summary>
public sealed class GitHubServicePushTests
{
    [Fact]
    public void Each_branch_has_its_own_refspec_in_the_given_order()
    {
        GitHubService.PushRefSpecs(["main", "develop"]).Should().Equal(
            "refs/heads/main:refs/heads/main",
            "refs/heads/develop:refs/heads/develop");
    }

    [Fact]
    public async Task Pushes_the_print_to_every_branch_on_one_commit()
    {
        var root = Path.Combine(Path.GetTempPath(), "forge-push-" + Guid.NewGuid().ToString("N"));
        var remote = Path.Combine(root, "print.git");
        try
        {
            GitRepository.Init(remote, isBare: true);
            var service = new GitHubService(_ => Mock.Of<IGitHubClient>());

            await service.PushInitialCommitAsync(remote, "unused-token", Zip(), "Pervaxis Forge", "forge@clarivex.tech", ["main", "develop"]);

            using var pushed = new GitRepository(remote);
            pushed.Branches.Select(branch => branch.FriendlyName).Should().BeEquivalentTo(["main", "develop"]);
            pushed.Branches["main"].Tip.Sha.Should().Be(pushed.Branches["develop"].Tip.Sha);
            pushed.Branches["main"].Tip[".github/workflows/ci.yml"].Should().NotBeNull("the workflow is part of the first commit");
        }
        finally
        {
            foreach (var file in Directory.Exists(root) ? Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories) : [])
                File.SetAttributes(file, FileAttributes.Normal);
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    private static byte[] Zip()
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "README.md", "# Print\n");
            Write(zip, ".github/workflows/ci.yml", "name: CI\non: push\njobs:\n  noop:\n    runs-on: ubuntu-latest\n    steps:\n      - run: echo ok\n");
        }
        return buffer.ToArray();
    }

    private static void Write(ZipArchive zip, string path, string content)
    {
        using var stream = zip.CreateEntry(path).Open();
        stream.Write(Encoding.UTF8.GetBytes(content));
    }
}
