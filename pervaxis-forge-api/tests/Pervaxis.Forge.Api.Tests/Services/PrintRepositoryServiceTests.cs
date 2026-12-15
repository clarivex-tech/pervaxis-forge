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
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Services;

public sealed class PrintRepositoryServiceTests
{
    private const string Org = "clarivex-studio";
    private const string Token = "github_pat_test";
    private static readonly byte[] Zip = [1, 2, 3];

    [Theory]
    [InlineData("RestApi", "loanlytic-bff")]
    [InlineData("GraphQL", "loanlytic-bff")]
    [InlineData("Grpc", "loanlytic-bff")]
    [InlineData("AngularShell", "loanlytic-ui")]
    [InlineData("AngularMfe", "loanlytic-ui")]
    [InlineData("Monolithic", "loanlytic-ui")]
    [InlineData("IdentityTokenEnrichment", "loanlytic-token-enrichment")]
    public void DefaultName_FollowsTheBuildType(string type, string expected) =>
        PrintRepositoryService.DefaultName("loanlytic", type).Should().Be(expected);

    [Theory]
    [InlineData("loanlytic-bff", true)]
    [InlineData("Loan_lytic.v2", true)]
    [InlineData("", false)]
    [InlineData("has space", false)]
    [InlineData("slash/name", false)]
    [InlineData("..", false)]
    [InlineData("repo.git", false)]
    public void NameProblem_FollowsGitHubRules(string name, bool valid) =>
        (PrintRepositoryService.NameProblem(name) is null).Should().Be(valid);

    [Fact]
    public void NameProblem_RejectsMoreThan100Characters() =>
        PrintRepositoryService.NameProblem(new string('a', 101)).Should().NotBeNull();

    [Fact]
    public async Task Availability_ReportsATakenName()
    {
        var gitHub = new Mock<IGitHubService>(MockBehavior.Strict);
        gitHub.Setup(g => g.RepositoryExistsAsync(Token, Org, "loanlytic-bff", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await CreateService(gitHub).CheckAvailabilityAsync("loanlytic-bff");

        result.Valid.Should().BeTrue();
        result.Available.Should().BeFalse();
        result.Url.Should().Be("https://github.com/clarivex-studio/loanlytic-bff");
    }

    [Fact]
    public async Task Availability_OfAnInvalidName_DoesNotCallGitHub()
    {
        var gitHub = new Mock<IGitHubService>(MockBehavior.Strict);

        var result = await CreateService(gitHub).CheckAvailabilityAsync("has space");

        result.Valid.Should().BeFalse();
        result.Reason.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Publish_PushesMainAndDevelop_MakesDevelopTheDefault_AndProtectsBoth()
    {
        var gitHub = FreeName();
        var calls = new List<string>();
        gitHub.Setup(g => g.CreateRepositoryAsync(Token, Org, "loanlytic-bff", "desc", true, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("create")).ReturnsAsync("https://github.com/clarivex-studio/loanlytic-bff");
        gitHub.Setup(g => g.PushInitialCommitAsync("https://github.com/clarivex-studio/loanlytic-bff", Token, Zip, It.IsAny<string>(), It.IsAny<string>(),
                It.Is<IReadOnlyList<string>>(b => b.SequenceEqual(new[] { "main", "develop" })), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("push")).Returns(Task.CompletedTask);
        gitHub.Setup(g => g.SetDefaultBranchAsync(Token, Org, "loanlytic-bff", "develop", It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("default")).Returns(Task.CompletedTask);
        gitHub.Setup(g => g.ConfigureBranchProtectionAsync(Token, Org, "loanlytic-bff", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("protect")).ReturnsAsync(BranchProtectionOutcome.Applied);

        var result = await CreateService(gitHub).PublishAsync("loanlytic-bff", "desc", Zip);

        calls.Should().Equal("create", "push", "default", "protect", "protect");
        result.DefaultBranch.Should().Be("develop");
        result.Branches.Should().Equal("main", "develop");
        result.BranchProtection.Should().Be(PrintRepositoryService.ProtectionApplied);
        result.Warnings.Should().BeEmpty();
    }

    [Fact]
    public async Task Publish_OnAFreePlan_SucceedsWithAWarning()
    {
        var gitHub = FreeName();
        gitHub.Setup(g => g.CreateRepositoryAsync(Token, Org, "loanlytic-bff", It.IsAny<string>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://github.com/clarivex-studio/loanlytic-bff");
        gitHub.Setup(g => g.PushInitialCommitAsync(It.IsAny<string>(), Token, Zip, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        gitHub.Setup(g => g.SetDefaultBranchAsync(Token, Org, "loanlytic-bff", "develop", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        gitHub.Setup(g => g.ConfigureBranchProtectionAsync(Token, Org, "loanlytic-bff", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(BranchProtectionOutcome.NotAvailable);

        var result = await CreateService(gitHub).PublishAsync("loanlytic-bff", "desc", Zip);

        result.BranchProtection.Should().Be(PrintRepositoryService.ProtectionNotAvailable);
        result.Warnings.Should().ContainSingle().Which.Should().Contain("plan");
    }

    [Fact]
    public async Task Publish_ATakenName_FailsBeforeCreatingAnything()
    {
        var gitHub = new Mock<IGitHubService>(MockBehavior.Strict);
        gitHub.Setup(g => g.RepositoryExistsAsync(Token, Org, "loanlytic-bff", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => CreateService(gitHub).PublishAsync("loanlytic-bff", "desc", Zip);

        (await act.Should().ThrowAsync<PrintRepositoryException>()).Which.Message.Should().Contain("already exists");
        gitHub.Verify(g => g.CreateRepositoryAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Publish_WhenThePushFails_DeletesTheNewRepository()
    {
        var gitHub = FreeName();
        gitHub.Setup(g => g.CreateRepositoryAsync(Token, Org, "loanlytic-bff", It.IsAny<string>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://github.com/clarivex-studio/loanlytic-bff");
        gitHub.Setup(g => g.PushInitialCommitAsync(It.IsAny<string>(), Token, Zip, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new LibGit2Sharp.LibGit2SharpException("push rejected"));
        gitHub.Setup(g => g.DeleteRepositoryAsync(Token, Org, "loanlytic-bff", It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var act = () => CreateService(gitHub).PublishAsync("loanlytic-bff", "desc", Zip);

        (await act.Should().ThrowAsync<PrintRepositoryException>()).Which.Message.Should().Contain("removed");
        gitHub.Verify(g => g.DeleteRepositoryAsync(Token, Org, "loanlytic-bff", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Publish_AnInvalidName_FailsWithoutCallingGitHub()
    {
        var gitHub = new Mock<IGitHubService>(MockBehavior.Strict);

        var act = () => CreateService(gitHub).PublishAsync("bad name", "desc", Zip);

        await act.Should().ThrowAsync<PrintRepositoryException>();
    }

    private static Mock<IGitHubService> FreeName()
    {
        var gitHub = new Mock<IGitHubService>(MockBehavior.Strict);
        gitHub.Setup(g => g.RepositoryExistsAsync(Token, Org, It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        return gitHub;
    }

    private static PrintRepositoryService CreateService(Mock<IGitHubService> gitHub)
    {
        var tokens = new Mock<IGitHubStudioTokenProvider>();
        tokens.Setup(t => t.GetTokenAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Token);
        return new PrintRepositoryService(
            gitHub.Object,
            tokens.Object,
            Options.Create(new ForgeGitHubOptions { Organization = Org }),
            NullLogger<PrintRepositoryService>.Instance);
    }
}
