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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;
using Xunit;
namespace Pervaxis.Forge.Api.Tests.Services;
public sealed class StarterAppsLauncherTests
{
    private const string Slug = "demo1";
    private readonly Mock<IStarterAppsService> _status = new();
    private readonly Mock<IPressInfraRunService> _runs = new();
    private readonly Mock<IGenerationService> _generation = new();
    private readonly Mock<IPrintRepositoryService> _repositories = new();
    private readonly Mock<IGitHubDeploymentSettingsService> _deploymentSettings = new();
    private readonly List<StartPressInfraRunRequest> _started = [];
    private readonly List<GenerationRequest> _generated = [];

    public StarterAppsLauncherTests()
    {
        _runs.Setup(r => r.StartAsync(Slug, It.IsAny<StartPressInfraRunRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, StartPressInfraRunRequest, string, CancellationToken>((_, request, _, _) => _started.Add(request))
            .ReturnsAsync((string _, StartPressInfraRunRequest request, string _, CancellationToken _) => new PressInfraRunStartedResponse
            {
                RunId = 9, RequestId = "r", Mode = request.Mode, Environment = "dev", RunUrl = "https://github.com/run/9",
            });
        _generation.Setup(g => g.GenerateAsync(It.IsAny<GenerationRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<GenerationRequest, string, CancellationToken>((request, _, _) => _generated.Add(request))
            .ReturnsAsync((GenerationRequest request, string _, CancellationToken _) => new GenerationResult
            {
                ServiceName = request.Name, VerticalSlug = Slug, GitHubRepoUrl = $"https://github.com/clarivex-studio/{request.RepositoryName}",
                GeneratedAt = DateTimeOffset.UtcNow, Artifacts = [],
            });
    }

    private static StarterAppsStatusResponse Status(string infra, string bff = StarterAppsState.NotStarted, string ui = StarterAppsState.NotStarted,
        string bffDeploy = StarterAppsState.NotStarted, string uiDeploy = StarterAppsState.NotStarted) => new()
    {
        VerticalSlug = Slug,
        Environment = "dev",
        State = StarterAppsState.NotStarted,
        Steps =
        [
            new() { Key = "infrastructure", Kind = "infrastructure", Title = "Infrastructure", State = infra, Message = $"infra {infra}", Links = [new("Press Infra run", "https://github.com/run/5")] },
            new() { Key = "print:bff", Kind = "print", Title = "BFF (REST API)", State = bff, Message = $"bff {bff}" },
            new() { Key = "deployment:bff", Kind = "deployment", Title = "Deploy BFF", State = bffDeploy },
            new() { Key = "print:ui", Kind = "print", Title = "UI (Angular)", State = ui, Message = $"ui {ui}" },
            new() { Key = "deployment:ui", Kind = "deployment", Title = "Deploy UI", State = uiDeploy },
        ],
        UiUrl = "https://ui.example",
    };

    private void StatusIs(params StarterAppsStatusResponse[] sequence)
    {
        var setup = _status.SetupSequence(s => s.GetStatusAsync(Slug, It.IsAny<CancellationToken>()));
        foreach (var status in sequence)
            setup = setup.ReturnsAsync(status);
    }

    private void LatestRun(PressInfraRunResponse? run) =>
        _runs.Setup(r => r.FindLatestAsync(Slug, "dev", It.IsAny<CancellationToken>())).ReturnsAsync(run);

    private static PressInfraRunResponse Plan(bool dataRisk) => new()
    {
        RunId = 5, Mode = "plan", Environment = "dev", State = PressInfraRunState.Completed, Conclusion = "success", RunUrl = "https://github.com/run/5",
        Result = new PressInfraRunResult { Status = "planned", Plan = new PressInfraPlan { HasChanges = true, DataRisk = dataRisk } },
    };

    private async Task<StarterAppsLauncher> LauncherAsync()
    {
        var db = new ForgeDbContext(new DbContextOptionsBuilder<ForgeDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Verticals.Add(new Vertical
        {
            Id = Guid.NewGuid(), Slug = Slug, DisplayName = "Demo", OwnerTeam = "Platform", OwnerEmail = "owner@example.com",
            ComponentPrefix = "DMO", LocalPort = 4201, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();
        return new StarterAppsLauncher(db, new StarterCatalog(), _status.Object, _runs.Object, _generation.Object,
            _repositories.Object, _deploymentSettings.Object, NullLogger<StarterAppsLauncher>.Instance);
    }

    [Fact]
    public async Task Unknown_vertical_returns_null()
    {
        _status.Setup(s => s.GetStatusAsync("other", It.IsAny<CancellationToken>())).ReturnsAsync((StarterAppsStatusResponse?)null);

        (await (await LauncherAsync()).RunNextAsync("other", "anand")).Should().BeNull();
    }

    [Fact]
    public async Task New_vertical_starts_a_Press_Infra_preview_with_the_database()
    {
        StatusIs(Status(StarterAppsState.NotStarted));
        LatestRun(null);

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.StartedPlan);
        _started.Should().ContainSingle();
        _started[0].Mode.Should().Be("plan");
        _started[0].Environment.Should().Be("dev");
        _started[0].IncludeDatabase.Should().BeTrue();
        _started[0].CostCenter.Should().Be("CLV-DMO");
        _started[0].Confirmation.Should().BeNull();
        result.Status.Steps[0].State.Should().Be(StarterAppsState.InProgress);
        result.Url.Should().Be("https://github.com/run/9");
        _generation.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_clean_preview_is_followed_by_the_deploy()
    {
        StatusIs(Status(StarterAppsState.NotStarted));
        LatestRun(Plan(dataRisk: false));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.StartedDeploy);
        _started.Single().Mode.Should().Be("deploy");
        _started.Single().Confirmation.Should().Be("DEPLOY");
        _started.Single().IncludeDatabase.Should().BeTrue();
    }

    [Fact]
    public async Task A_failed_deploy_starts_over_with_a_preview()
    {
        StatusIs(Status(StarterAppsState.Failed));
        LatestRun(Plan(dataRisk: false) with { Mode = "deploy", Conclusion = "failure", Result = null });

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.StartedPlan);
        _started.Single().Mode.Should().Be("plan");
    }

    [Fact]
    public async Task A_running_step_is_waited_for_and_nothing_is_started()
    {
        StatusIs(Status(StarterAppsState.InProgress));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.Waiting);
        _runs.Verify(r => r.StartAsync(It.IsAny<string>(), It.IsAny<StartPressInfraRunRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _generation.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Data_at_risk_stops_and_points_to_the_Press_Infra_screen()
    {
        StatusIs(Status(StarterAppsState.Blocked));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.Blocked);
        result.Url.Should().Be("/verticals/demo1/generate");
        _runs.Verify(r => r.StartAsync(It.IsAny<string>(), It.IsAny<StartPressInfraRunRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _generation.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task With_infrastructure_done_the_BFF_is_generated_through_the_standard_path()
    {
        var after = Status(StarterAppsState.Done, bff: StarterAppsState.Done);
        StatusIs(Status(StarterAppsState.Done), after);

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.Generated);
        result.StepKey.Should().Be("print:bff");
        result.Status.Should().BeSameAs(after);
        var request = _generated.Single();
        request.Type.Should().Be("RestApi");
        request.RepositoryName.Should().Be("demo1-bff");
        request.PushToGitHub.Should().BeTrue();
        request.PressInfraEnvironment.Should().Be("dev");
        request.UsePressInfraIdentity.Should().BeTrue();
        request.DeploymentEnvironment.Should().Be("dev");
        request.MultiTenancy.Should().BeTrue();
        request.Database!.Engine.Should().Be("PostgreSQL");
        _runs.Verify(r => r.StartAsync(It.IsAny<string>(), It.IsAny<StartPressInfraRunRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_done_print_is_never_redone()
    {
        StatusIs(Status(StarterAppsState.Done, bff: StarterAppsState.Done), Status(StarterAppsState.Done, bff: StarterAppsState.Done, ui: StarterAppsState.Done));

        await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        _generated.Should().ContainSingle().Which.Type.Should().Be("Monolithic");
        _generated[0].RepositoryName.Should().Be("demo1-ui");
        _generated[0].AngularAuth!.Provider.Should().Be("Cognito");
        _generated[0].UiTargets.Should().Equal("web");
    }

    [Fact]
    public async Task A_repository_Forge_did_not_create_is_never_pushed_into()
    {
        StatusIs(Status(StarterAppsState.Done, bff: StarterAppsState.Blocked));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.Blocked);
        result.StepKey.Should().Be("print:bff");
        _generation.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_push_refused_because_the_repository_appeared_reports_the_fresh_state()
    {
        _generation.Setup(g => g.GenerateAsync(It.IsAny<GenerationRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PrintRepositoryException("Repository clarivex-studio/demo1-bff already exists."));
        StatusIs(Status(StarterAppsState.Done), Status(StarterAppsState.Done, bff: StarterAppsState.Blocked));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.Blocked);
        result.Status.Steps.Single(s => s.Key == "print:bff").State.Should().Be(StarterAppsState.Blocked);
    }

    [Fact]
    public async Task A_generation_error_is_failed_with_its_message_so_Try_again_repeats_it()
    {
        _generation.Setup(g => g.GenerateAsync(It.IsAny<GenerationRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Required Press Infra parameter /pervaxis/demo1/dev/cognito/domain is missing or unavailable."));
        StatusIs(Status(StarterAppsState.Done), Status(StarterAppsState.Done));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.Failed);
        result.Message.Should().Contain("cognito/domain");
    }

    [Fact]
    public async Task A_Press_Infra_start_error_is_failed()
    {
        _runs.Setup(r => r.StartAsync(Slug, It.IsAny<StartPressInfraRunRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PressInfraRunValidationException(new Dictionary<string, string[]> { ["accountId"] = ["The vertical has no 12-digit AWS account ID."] }));
        StatusIs(Status(StarterAppsState.NotStarted));
        LatestRun(null);

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.Failed);
        result.Message.Should().Contain("AWS account ID");
    }

    [Fact]
    public async Task With_every_print_pushed_it_waits_for_deployments_then_completes()
    {
        StatusIs(Status(StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.InProgress));
        var launcher = await LauncherAsync();

        (await launcher.RunNextAsync(Slug, "anand"))!.Action.Should().Be(StarterAppsAction.Waiting);

        StatusIs(Status(StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Done));
        var done = await launcher.RunNextAsync(Slug, "anand");

        done!.Action.Should().Be(StarterAppsAction.Complete);
        done.Url.Should().Be("https://ui.example");
        _generation.VerifyNoOtherCalls();
        _runs.Verify(r => r.StartAsync(It.IsAny<string>(), It.IsAny<StartPressInfraRunRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task A_BFF_that_did_not_deploy_gets_deploy_from_main_and_its_deploy_started()
    {
        StatusIs(Status(StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.NotStarted));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.StartedDeployment);
        result.StepKey.Should().Be("deployment:bff");
        result.Status.Steps.Single(s => s.Key == "deployment:bff").State.Should().Be(StarterAppsState.InProgress);
        _deploymentSettings.Verify(d => d.EnableDeployFromMainAsync("demo1-bff", It.IsAny<CancellationToken>()));
        _repositories.Verify(r => r.StartDeploymentAsync("demo1-bff", It.IsAny<CancellationToken>()));
        _generation.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task A_UI_that_did_not_deploy_only_gets_its_deploy_started()
    {
        StatusIs(Status(StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.NotStarted));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.StartedDeployment);
        _deploymentSettings.Verify(d => d.EnableDeployFromMainAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _repositories.Verify(r => r.StartDeploymentAsync("demo1-ui", It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task A_refused_deployment_start_is_failed()
    {
        _repositories.Setup(r => r.StartDeploymentAsync("demo1-bff", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PrintRepositoryException("GitHub refused to start the deployment (403): Resource not accessible."));
        StatusIs(Status(StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.NotStarted));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.Failed);
        result.Message.Should().Contain("403");
    }

    [Fact]
    public async Task A_failed_deployment_is_reported_and_nothing_is_regenerated()
    {
        StatusIs(Status(StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Done, StarterAppsState.Failed));

        var result = await (await LauncherAsync()).RunNextAsync(Slug, "anand");

        result!.Action.Should().Be(StarterAppsAction.Failed);
        result.StepKey.Should().Be("deployment:bff");
        _generation.VerifyNoOtherCalls();
    }
}
