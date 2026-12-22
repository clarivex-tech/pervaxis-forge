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
using Pervaxis.Forge.Engine.Generation;
using Xunit;
namespace Pervaxis.Forge.Api.Tests.Services;
/// <summary>
/// The whole Launch Starter Apps flow (#410) with the real status service, launcher, generation service and print
/// engine. Only what lies outside Forge is faked: Press Infra (SSM and GitHub runs) and the GitHub repositories.
/// </summary>
public sealed class StarterAppsFlowTests : IAsyncDisposable
{
    private const string Slug = "demo1";
    private readonly Guid _verticalId = Guid.NewGuid();
    private readonly ForgeDbContext _db;
    private readonly FakePressInfra _pressInfra = new();
    private readonly FakeRepositories _repositories = new();
    private readonly Mock<IGitHubDeploymentSettingsService> _deploymentSettings = new();
    private readonly StarterAppsLauncher _launcher;
    private readonly StarterAppsService _status;

    public StarterAppsFlowTests()
    {
        _db = new ForgeDbContext(new DbContextOptionsBuilder<ForgeDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        _db.Verticals.Add(new Vertical
        {
            Id = _verticalId, Slug = Slug, DisplayName = "Demo", OwnerTeam = "Platform", OwnerEmail = "owner@example.com",
            ComponentPrefix = "DMO", LocalPort = 4201, IsActive = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow,
            CloudConfig = new VerticalCloudConfig
            {
                Id = Guid.NewGuid(), VerticalId = _verticalId, Provider = "AWS", AwsAccountId = "111111111111",
                IamRoleArn = "arn:aws:iam::111111111111:role/pervaxis-forge-read", DefaultRegion = "us-east-1",
            },
        });
        _db.SaveChanges();

        var verticals = new Mock<IVerticalService>();
        verticals.Setup(v => v.GetAsync(Slug, It.IsAny<CancellationToken>())).ReturnsAsync(new VerticalResponse
        {
            Id = _verticalId, Slug = Slug, DisplayName = "Demo", CloudProvider = "AWS", SourceControl = "GitHub",
            GitHubOrg = "clarivex-studio", Environments = ["dev"], EnrolledAt = DateTimeOffset.UtcNow, ComponentPrefix = "DMO", LocalPort = 4201,
        });
        var generation = new GenerationService(_db, verticals.Object, new PrintGenerator(), _repositories, _pressInfra, _deploymentSettings.Object);
        var catalog = new StarterCatalog();
        _status = new StarterAppsService(_db, catalog, _pressInfra, _pressInfra, _repositories);
        _launcher = new StarterAppsLauncher(_db, catalog, _status, _pressInfra, generation, _repositories, _deploymentSettings.Object,
            NullLogger<StarterAppsLauncher>.Instance);
    }

    public async ValueTask DisposeAsync() => await _db.DisposeAsync();

    private async Task<StarterAppsNextResponse> NextAsync() => (await _launcher.RunNextAsync(Slug, "anand"))!;

    [Fact]
    public async Task A_new_vertical_goes_from_nothing_to_deployed_starter_apps_and_a_second_launch_does_nothing()
    {
        // Preview, and no second run while it is running.
        (await NextAsync()).Action.Should().Be(StarterAppsAction.StartedPlan);
        (await NextAsync()).Action.Should().Be(StarterAppsAction.Waiting);
        _pressInfra.Started.Should().ContainSingle();
        _pressInfra.Started[0].IncludeDatabase.Should().BeTrue();

        // A clean preview is followed by the deploy.
        _pressInfra.CompleteLatest(dataRisk: false);
        (await NextAsync()).Action.Should().Be(StarterAppsAction.StartedDeploy);
        _pressInfra.Started[1].Confirmation.Should().Be("DEPLOY");

        // Deployed: the BFF, then the UI, through the real generation path into new repositories.
        _pressInfra.CompleteLatest(dataRisk: false);
        var bff = await NextAsync();
        bff.Action.Should().Be(StarterAppsAction.Generated);
        bff.StepKey.Should().Be("print:bff");
        var ui = await NextAsync();
        ui.Action.Should().Be(StarterAppsAction.Generated);
        ui.StepKey.Should().Be("print:ui");
        _repositories.Published.Should().Equal("demo1-bff", "demo1-ui");
        // The BFF opts in to deploy from main; the UI deploys without it.
        _deploymentSettings.Verify(d => d.ConfigureAsync("demo1-bff", "dev", "111111111111", "us-east-1", true, It.IsAny<CancellationToken>()));
        _deploymentSettings.Verify(d => d.ConfigureAsync("demo1-ui", "dev", "111111111111", "us-east-1", false, It.IsAny<CancellationToken>()));
        var stored = await _db.GeneratedServices.AsNoTracking().Select(s => s.RepositoryName).ToListAsync();
        stored.Should().BeEquivalentTo(["demo1-bff", "demo1-ui"]);

        // CI runs on push; the flow waits for the runs to appear.
        (await NextAsync()).Action.Should().Be(StarterAppsAction.Waiting);
        // As in the first live run: the BFF's push run skipped its deploy (settings arrived after the push), the UI deployed.
        _repositories.Deployments["demo1-bff"] = new WorkflowRunSummary("Deploy to AWS", "completed", "success", "https://github.com/run/b", SkippedJobs: true);
        _repositories.Deployments["demo1-ui"] = new WorkflowRunSummary("Deploy to AWS", "completed", "success", "https://github.com/run/u");
        var deploy = await NextAsync();
        deploy.Action.Should().Be(StarterAppsAction.StartedDeployment);
        deploy.StepKey.Should().Be("deployment:bff");
        _deploymentSettings.Verify(d => d.EnableDeployFromMainAsync("demo1-bff", It.IsAny<CancellationToken>()));
        _repositories.Started.Should().Equal("demo1-bff");
        (await NextAsync()).Action.Should().Be(StarterAppsAction.Waiting, "the started deployment is running");
        _repositories.Deployments["demo1-bff"] = new WorkflowRunSummary("Deploy to AWS", "completed", "success", "https://github.com/run/b2");
        var done = await NextAsync();
        done.Action.Should().Be(StarterAppsAction.Complete);
        done.Status.State.Should().Be(StarterAppsState.Done);
        done.Status.UiUrl.Should().Be("https://ui.example");
        done.Status.BffUrl.Should().Be("https://bff.example");

        // Launching again changes nothing.
        (await NextAsync()).Action.Should().Be(StarterAppsAction.Complete);
        _pressInfra.Started.Should().HaveCount(2);
        _repositories.Published.Should().HaveCount(2);
        _repositories.Started.Should().ContainSingle();
    }

    [Fact]
    public async Task Data_at_risk_stops_before_the_deploy()
    {
        await NextAsync();
        _pressInfra.CompleteLatest(dataRisk: true);

        var result = await NextAsync();

        result.Action.Should().Be(StarterAppsAction.Blocked);
        result.Url.Should().Be("/verticals/demo1/generate");
        _pressInfra.Started.Should().ContainSingle("no deploy is started");
        (await NextAsync()).Action.Should().Be(StarterAppsAction.Blocked, "repeating never starts it either");
    }

    [Fact]
    public async Task An_existing_repository_Forge_did_not_create_is_never_pushed_into()
    {
        _repositories.External.Add("demo1-ui");
        await NextAsync();
        _pressInfra.CompleteLatest(dataRisk: false);
        await NextAsync();
        _pressInfra.CompleteLatest(dataRisk: false);
        (await NextAsync()).StepKey.Should().Be("print:bff");

        var result = await NextAsync();

        result.Action.Should().Be(StarterAppsAction.Blocked);
        result.StepKey.Should().Be("print:ui");
        _repositories.Published.Should().Equal("demo1-bff");
    }

    [Fact]
    public async Task A_failed_print_is_resumed_by_the_next_call()
    {
        await NextAsync();
        _pressInfra.CompleteLatest(dataRisk: false);
        await NextAsync();
        _pressInfra.CompleteLatest(dataRisk: false);
        _repositories.FailNextPublish = true;

        (await NextAsync()).Action.Should().Be(StarterAppsAction.Failed);
        var retry = await NextAsync();

        retry.Action.Should().Be(StarterAppsAction.Generated);
        retry.StepKey.Should().Be("print:bff");
        _repositories.Published.Should().Equal("demo1-bff");
    }

    /// <summary>Press Infra as Forge sees it: SSM values for the status, GitHub runs for previews and deploys.</summary>
    private sealed class FakePressInfra : IPressInfraStatusService, IPressInfraRunService
    {
        private readonly List<PressInfraRunResponse> _runs = [];
        private bool _deployed;

        public List<StartPressInfraRunRequest> Started { get; } = [];

        public void CompleteLatest(bool dataRisk)
        {
            var latest = _runs[^1];
            _runs[^1] = latest with
            {
                State = PressInfraRunState.Completed,
                Conclusion = latest.Mode == "deploy" && dataRisk ? "failure" : "success",
                Result = new PressInfraRunResult
                {
                    Status = latest.Mode == "plan" ? "planned" : dataRisk ? "blocked" : "deployed",
                    Plan = new PressInfraPlan { HasChanges = true, DataRisk = dataRisk },
                },
            };
            if (latest.Mode == "deploy" && !dataRisk)
                _deployed = true;
        }

        public Task<PressInfraStatusResponse?> GetStatusAsync(string verticalSlug, string environment, CancellationToken ct = default)
        {
            var prefix = $"/pervaxis/{verticalSlug}/{environment}/";
            return Task.FromResult<PressInfraStatusResponse?>(new PressInfraStatusResponse
            {
                Domain = verticalSlug,
                Environment = environment,
                Status = _deployed ? PressInfraStatus.Onboarded : PressInfraStatus.NotOnboarded,
                UsageTableName = _deployed ? "demo1-dev-usage" : null,
                Parameters = !_deployed ? [] :
                [
                    new(prefix + "cognito/user-pool-id", "us-east-1_Example"),
                    new(prefix + "cognito/ui-client-id", "exampleclient123"),
                    new(prefix + "cognito/domain", "https://example.auth.us-east-1.amazoncognito.com"),
                    new(prefix + "cognito/admin-group", "PlatformAdmin"),
                    new(prefix + "tenancy/platform-tenant-id", "3f2b8c1e-6a4d-4e2f-9b1a-7c5d8e9f0a1b"),
                    new(prefix + "hosting/ui-url", "https://ui.example"),
                    new(prefix + "hosting/bff-url", "https://bff.example"),
                ],
            });
        }

        public Task<PressInfraRunStartedResponse?> StartAsync(string verticalSlug, StartPressInfraRunRequest request, string startedBy, CancellationToken ct = default)
        {
            Started.Add(request);
            var runId = 100 + _runs.Count;
            _runs.Add(new PressInfraRunResponse
            {
                RunId = runId, Mode = request.Mode, Environment = request.Environment, State = PressInfraRunState.Queued,
                RunUrl = $"https://github.com/run/{runId}",
            });
            return Task.FromResult<PressInfraRunStartedResponse?>(new PressInfraRunStartedResponse
            {
                RunId = runId, RequestId = "r", Mode = request.Mode, Environment = request.Environment, RunUrl = $"https://github.com/run/{runId}",
            });
        }

        public Task<PressInfraRunResponse?> FindLatestAsync(string verticalSlug, string environment, CancellationToken ct = default) =>
            Task.FromResult(_runs.Count == 0 ? null : _runs[^1]);

        public Task<PressInfraRunResponse?> GetAsync(string verticalSlug, long runId, CancellationToken ct = default) => throw new NotSupportedException();

        public Task<PressInfraRunStartedResponse> StartBootstrapAsync(StartAccountBootstrapRequest request, string accountId, string startedBy, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<PressInfraRunResponse?> GetBootstrapAsync(long runId, CancellationToken ct = default) => throw new NotSupportedException();
    }

    /// <summary>clarivex-studio: repositories Forge created, repositories someone else created, and CI runs.</summary>
    private sealed class FakeRepositories : IPrintRepositoryService
    {
        public string Organization => "clarivex-studio";
        public List<string> Published { get; } = [];
        public HashSet<string> External { get; } = [];
        public Dictionary<string, WorkflowRunSummary> Deployments { get; } = [];
        public bool FailNextPublish { get; set; }

        public Task<RepositoryAvailability> CheckAvailabilityAsync(string name, CancellationToken ct = default)
        {
            var taken = Published.Contains(name) || External.Contains(name);
            return Task.FromResult(new RepositoryAvailability(name, true, !taken, taken ? "exists" : null, $"https://github.com/clarivex-studio/{name}"));
        }

        public Task<PrintRepository> PublishAsync(string name, string description, byte[] printZip, CancellationToken ct = default)
        {
            printZip.Should().NotBeEmpty("the real engine produced the print");
            if (Published.Contains(name) || External.Contains(name))
                throw new PrintRepositoryException($"Repository clarivex-studio/{name} already exists.");
            if (FailNextPublish)
            {
                FailNextPublish = false;
                throw new PrintRepositoryException($"Could not push the print to clarivex-studio/{name}, so the new repository was removed.");
            }
            Published.Add(name);
            return Task.FromResult(new PrintRepository(name, $"https://github.com/clarivex-studio/{name}", "develop", ["main", "develop"], "not-available", []));
        }

        public Task<WorkflowRunSummary?> GetLatestDeploymentAsync(string name, CancellationToken ct = default) =>
            Task.FromResult(Deployments.TryGetValue(name, out var run) ? run : null);

        public List<string> Started { get; } = [];

        public Task StartDeploymentAsync(string name, CancellationToken ct = default)
        {
            Published.Should().Contain(name, "Forge only deploys repositories it created");
            Started.Add(name);
            Deployments[name] = new WorkflowRunSummary("Deploy to AWS", "queued", null, $"https://github.com/run/{name}");
            return Task.CompletedTask;
        }
    }
}
