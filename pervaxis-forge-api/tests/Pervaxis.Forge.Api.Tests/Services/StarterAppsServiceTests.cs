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
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;
using Xunit;
namespace Pervaxis.Forge.Api.Tests.Services;
public sealed class StarterAppsServiceTests
{
    private const string Slug = "demo1";
    private const string Prefix = "/pervaxis/demo1/dev/";
    private readonly Mock<IPressInfraStatusService> _status = new();
    private readonly Mock<IPressInfraRunService> _runs = new();
    private readonly Mock<IPrintRepositoryService> _repositories = new();
    private readonly Guid _verticalId = Guid.NewGuid();

    public StarterAppsServiceTests()
    {
        NotOnboarded();
        _repositories.SetupGet(r => r.Organization).Returns("clarivex-studio");
        _repositories.Setup(r => r.CheckAvailabilityAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string name, CancellationToken _) => new RepositoryAvailability(name, true, true, null, $"https://github.com/clarivex-studio/{name}"));
    }

    private void NotOnboarded() =>
        _status.Setup(s => s.GetStatusAsync(Slug, "dev", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PressInfraStatusResponse { Domain = Slug, Environment = "dev", Status = PressInfraStatus.NotOnboarded });

    private void Onboarded(params string[] skip) =>
        _status.Setup(s => s.GetStatusAsync(Slug, "dev", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PressInfraStatusResponse
            {
                Domain = Slug,
                Environment = "dev",
                Status = PressInfraStatus.Onboarded,
                Parameters = StarterAppsService.RequiredParameters
                    .Where(p => !skip.Contains(p))
                    .Select(p => new PressInfraParameter(Prefix + p, p == "hosting/ui-url" ? "https://ui.example" : p == "hosting/bff-url" ? "https://bff.example" : "value"))
                    .ToList(),
            });

    private void LatestRun(string mode, string state, string? conclusion, bool dataRisk = false) =>
        _runs.Setup(r => r.FindLatestAsync(Slug, "dev", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PressInfraRunResponse
            {
                RunId = 5, Mode = mode, Environment = "dev", State = state, Conclusion = conclusion, RunUrl = "https://github.com/run/5",
                Result = dataRisk ? new PressInfraRunResult { Status = "planned", Plan = new PressInfraPlan { HasChanges = true, DataRisk = true } } : null,
            });

    private void Deployment(string repository, string status, string? conclusion) =>
        _repositories.Setup(r => r.GetLatestDeploymentAsync(repository, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WorkflowRunSummary("Deploy", status, conclusion, $"https://github.com/clarivex-studio/{repository}/actions/runs/1"));

    private async Task<ForgeDbContext> DbAsync(params string[] pushedRepositories)
    {
        var db = new ForgeDbContext(new DbContextOptionsBuilder<ForgeDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Verticals.Add(new Vertical
        {
            Id = _verticalId, Slug = Slug, DisplayName = "Demo", OwnerTeam = "Platform", OwnerEmail = "owner@example.com",
            ComponentPrefix = "dmo", LocalPort = 4201, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
        });
        foreach (var repository in pushedRepositories)
        {
            db.GeneratedServices.Add(new GeneratedService
            {
                Id = Guid.NewGuid(), VerticalId = _verticalId, ServiceName = repository, ServiceType = "RestApi",
                ManifestJson = JsonDocument.Parse("{}"), CloudProvider = "AWS", GeneratedAt = DateTimeOffset.UtcNow, GeneratedBy = "test",
                RepositoryName = repository, RepositoryUrl = $"https://github.com/clarivex-studio/{repository}", DefaultBranch = "develop",
                PushedAt = DateTimeOffset.UtcNow.AddHours(-1),
            });
        }
        await db.SaveChangesAsync();
        return db;
    }

    private StarterAppsService Service(ForgeDbContext db) =>
        new(db, new StarterCatalog(), _status.Object, _runs.Object, _repositories.Object);

    private static string StateOf(StarterAppsStatusResponse status, string key) => status.Steps.Single(s => s.Key == key).State;

    [Fact]
    public async Task Unknown_vertical_returns_null()
    {
        await using var db = await DbAsync();

        (await Service(db).GetStatusAsync("other")).Should().BeNull();
    }

    [Fact]
    public async Task New_vertical_has_every_step_not_started_in_catalog_order()
    {
        await using var db = await DbAsync();

        var status = await Service(db).GetStatusAsync(Slug);

        status!.State.Should().Be(StarterAppsState.NotStarted);
        status.Steps.Select(s => s.Key).Should().Equal(
            "infrastructure", "print:bff", "deployment:bff", "print:ui", "deployment:ui");
        status.Steps.Should().OnlyContain(s => s.State == StarterAppsState.NotStarted);
        status.UiUrl.Should().BeNull();
    }

    [Fact]
    public async Task A_running_Press_Infra_run_is_in_progress_with_its_link()
    {
        LatestRun("deploy", PressInfraRunState.InProgress, null);
        await using var db = await DbAsync();

        var status = await Service(db).GetStatusAsync(Slug);

        StateOf(status!, "infrastructure").Should().Be(StarterAppsState.InProgress);
        status!.Steps[0].Links.Should().ContainSingle(l => l.Url == "https://github.com/run/5");
        status.State.Should().Be(StarterAppsState.InProgress);
    }

    [Fact]
    public async Task A_preview_with_data_at_risk_blocks_the_flow()
    {
        LatestRun("plan", PressInfraRunState.Completed, "success", dataRisk: true);
        await using var db = await DbAsync();

        var status = await Service(db).GetStatusAsync(Slug);

        StateOf(status!, "infrastructure").Should().Be(StarterAppsState.Blocked);
        status!.Steps[0].Message.Should().Contain("Press Infra screen");
        status.State.Should().Be(StarterAppsState.Blocked);
    }

    [Fact]
    public async Task A_failed_deploy_is_failed()
    {
        LatestRun("deploy", PressInfraRunState.Completed, "failure");
        await using var db = await DbAsync();

        var status = await Service(db).GetStatusAsync(Slug);

        StateOf(status!, "infrastructure").Should().Be(StarterAppsState.Failed);
        status!.State.Should().Be(StarterAppsState.Failed);
    }

    [Fact]
    public async Task Infrastructure_is_done_only_with_every_required_value()
    {
        Onboarded(skip: "hosting/bff-url");
        LatestRun("deploy", PressInfraRunState.Completed, "success");
        await using var db = await DbAsync();

        var status = await Service(db).GetStatusAsync(Slug);

        StateOf(status!, "infrastructure").Should().Be(StarterAppsState.Failed);
        status!.Steps[0].Message.Should().Contain("hosting/bff-url");
    }

    [Fact]
    public async Task Partly_done_vertical_reports_each_step()
    {
        Onboarded();
        Deployment("demo1-bff", "in_progress", null);
        await using var db = await DbAsync("demo1-bff");

        var status = await Service(db).GetStatusAsync(Slug);

        StateOf(status!, "infrastructure").Should().Be(StarterAppsState.Done);
        StateOf(status!, "print:bff").Should().Be(StarterAppsState.Done);
        StateOf(status!, "deployment:bff").Should().Be(StarterAppsState.InProgress);
        StateOf(status!, "print:ui").Should().Be(StarterAppsState.NotStarted);
        StateOf(status!, "deployment:ui").Should().Be(StarterAppsState.NotStarted);
        status!.State.Should().Be(StarterAppsState.InProgress);
        status.UiUrl.Should().Be("https://ui.example");
        status.BffUrl.Should().Be("https://bff.example");
    }

    [Fact]
    public async Task A_repository_Forge_did_not_create_blocks_its_print()
    {
        Onboarded();
        _repositories.Setup(r => r.CheckAvailabilityAsync("demo1-ui", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RepositoryAvailability("demo1-ui", true, false, "exists", "https://github.com/clarivex-studio/demo1-ui"));
        await using var db = await DbAsync();

        var status = await Service(db).GetStatusAsync(Slug);

        StateOf(status!, "print:ui").Should().Be(StarterAppsState.Blocked);
        status!.Steps.Single(s => s.Key == "print:ui").Message.Should().Contain("never pushes into an existing repository");
    }

    [Fact]
    public async Task A_failed_deployment_is_failed_and_a_missing_one_after_the_grace_period_is_not_started()
    {
        Onboarded();
        Deployment("demo1-bff", "completed", "failure");
        await using var db = await DbAsync("demo1-bff", "demo1-ui");

        var status = await Service(db).GetStatusAsync(Slug);

        StateOf(status!, "deployment:bff").Should().Be(StarterAppsState.Failed);
        // demo1-ui was pushed an hour ago and has no deploy run at all: Launch starts it.
        StateOf(status!, "deployment:ui").Should().Be(StarterAppsState.NotStarted);
    }

    [Fact]
    public async Task A_deploy_run_that_skipped_its_deploy_job_is_not_deployed()
    {
        // The first live run (#412): "Deploy to AWS" succeeded with its deploy job skipped (deploy from main was off).
        Onboarded();
        _repositories.Setup(r => r.GetLatestDeploymentAsync("demo1-bff", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WorkflowRunSummary("Deploy to AWS", "completed", "success", "https://github.com/run/1", SkippedJobs: true));
        Deployment("demo1-ui", "completed", "success");
        await using var db = await DbAsync("demo1-bff", "demo1-ui");

        var status = await Service(db).GetStatusAsync(Slug);

        StateOf(status!, "deployment:bff").Should().Be(StarterAppsState.NotStarted);
        status!.Steps.Single(s => s.Key == "deployment:bff").Message.Should().Contain("skipped the deploy");
        StateOf(status!, "deployment:ui").Should().Be(StarterAppsState.Done);
        status.State.Should().NotBe(StarterAppsState.Done);
    }

    [Fact]
    public async Task Everything_done_is_done()
    {
        Onboarded();
        Deployment("demo1-bff", "completed", "success");
        Deployment("demo1-ui", "completed", "success");
        await using var db = await DbAsync("demo1-bff", "demo1-ui");

        var status = await Service(db).GetStatusAsync(Slug);

        status!.State.Should().Be(StarterAppsState.Done);
        status.Steps.Should().OnlyContain(s => s.State == StarterAppsState.Done);
    }

    [Fact]
    public async Task Status_is_read_only()
    {
        Onboarded();
        await using var db = await DbAsync();

        await Service(db).GetStatusAsync(Slug);

        _runs.Verify(r => r.FindLatestAsync(Slug, "dev", It.IsAny<CancellationToken>()), Times.Once);
        _runs.VerifyNoOtherCalls();
        _repositories.Verify(r => r.PublishAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
