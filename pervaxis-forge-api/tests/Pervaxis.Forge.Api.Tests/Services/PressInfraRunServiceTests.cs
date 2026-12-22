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
using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities;
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Services;

public sealed class PressInfraRunServiceTests
{
    private const string Slug = "onboardtest";
    private const string Account = "083901560490";
    private const string RequestId = "8144025e-fa14-44d8-be5b-b0eec658bfc9";
    private const string RunsPath = "/repos/clarivex-tech/pervaxis-forge/actions/runs/";

    [Fact]
    public async Task Start_plan_dispatches_the_workflow_with_the_vertical_values()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Post, "/repos/clarivex-tech/pervaxis-forge/actions/workflows/press-infra-deploy.yml/dispatches",
            _ => Json(HttpStatusCode.OK, """{"workflow_run_id":42,"run_url":"x","html_url":"https://github.com/run/42"}"""));

        var started = await CreateService(db, github).StartAsync(Slug, Plan(), "anand");

        started!.RunId.Should().Be(42);
        started.RunUrl.Should().Be("https://github.com/run/42");
        started.Mode.Should().Be("plan");
        Guid.TryParse(started.RequestId, out _).Should().BeTrue();

        var sent = JsonDocument.Parse(github.Requests.Single().Body!).RootElement;
        sent.GetProperty("ref").GetString().Should().Be("develop");
        sent.GetProperty("return_run_details").GetBoolean().Should().BeTrue();
        var inputs = sent.GetProperty("inputs");
        inputs.GetProperty("account").GetString().Should().Be(Account);
        inputs.GetProperty("region").GetString().Should().Be("us-east-1");
        inputs.GetProperty("domain").GetString().Should().Be(Slug);
        inputs.GetProperty("owner").GetString().Should().Be("owner@clarivex.tech", "the vertical's owner email is the default");
        inputs.GetProperty("localPort").GetString().Should().Be("4201");
        inputs.GetProperty("confirmation").GetString().Should().BeEmpty("a preview never carries a confirmation");
        inputs.GetProperty("requestId").GetString().Should().Be(started.RequestId);
        inputs.GetProperty("database").GetString().Should().Be("true", "the hosted BFF needs its database, which dev includes by default");
        github.Requests.Single().Authorization.Should().Be("Bearer test-token");
    }

    [Theory]
    [InlineData("dev", null, "true")]
    [InlineData("dev", false, "false")]
    [InlineData("stage", null, "false")]
    [InlineData("prod", null, "false")]
    public async Task Start_includes_the_database_in_dev_unless_turned_off(string environment, bool? includeDatabase, string expected)
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Post, "/repos/clarivex-tech/pervaxis-forge/actions/workflows/press-infra-deploy.yml/dispatches",
            _ => Json(HttpStatusCode.OK, """{"workflow_run_id":42,"run_url":"x","html_url":"https://github.com/run/42"}"""));
        var request = new StartPressInfraRunRequest { Mode = "plan", Environment = environment, CostCenter = "CLV-PLATFORM", IncludeDatabase = includeDatabase };

        await CreateService(db, github).StartAsync(Slug, request, "anand");

        JsonDocument.Parse(github.Requests.Single().Body!).RootElement.GetProperty("inputs").GetProperty("database").GetString()
            .Should().Be(expected);
    }

    [Theory]
    [InlineData("stage")]
    [InlineData("prod")]
    public async Task Start_rejects_a_database_outside_dev_without_calling_GitHub(string environment)
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        var request = new StartPressInfraRunRequest { Mode = "plan", Environment = environment, CostCenter = "CLV-PLATFORM", IncludeDatabase = true };

        var act = () => CreateService(db, github).StartAsync(Slug, request, "anand");

        (await act.Should().ThrowAsync<PressInfraRunValidationException>()).Which.Errors.Should().ContainKey("includeDatabase");
        github.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_returns_null_for_an_unknown_vertical()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();

        var started = await CreateService(db, github).StartAsync("unknown", Plan(), "anand");

        started.Should().BeNull();
        github.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("apply", "dev", "CLV-PLATFORM", null, "mode")]
    [InlineData("plan", "qa", "CLV-PLATFORM", null, "environment")]
    [InlineData("plan", "dev", "has space", null, "costCenter")]
    [InlineData("plan", "dev", "CLV-PLATFORM", "not-an-email", "owner")]
    public async Task Start_rejects_invalid_inputs_without_calling_GitHub(
        string mode, string environment, string costCenter, string? owner, string field)
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        var request = new StartPressInfraRunRequest { Mode = mode, Environment = environment, CostCenter = costCenter, Owner = owner };

        var act = () => CreateService(db, github).StartAsync(Slug, request, "anand");

        (await act.Should().ThrowAsync<PressInfraRunValidationException>()).Which.Errors.Should().ContainKey(field);
        github.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_rejects_a_vertical_without_an_AWS_account()
    {
        await using var db = await CreateDbAsync(accountId: null);
        var github = new FakeGitHub();

        var act = () => CreateService(db, github).StartAsync(Slug, Plan(), "anand");

        (await act.Should().ThrowAsync<PressInfraRunValidationException>()).Which.Errors.Should().ContainKey("accountId");
        github.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("deploy")]
    [InlineData("REPLACE other-dev")]
    public async Task Deploy_needs_a_matching_confirmation(string? confirmation)
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();

        var act = () => CreateService(db, github).StartAsync(Slug, Plan() with { Mode = "deploy", Confirmation = confirmation }, "anand");

        (await act.Should().ThrowAsync<PressInfraRunValidationException>()).Which.Errors.Should().ContainKey("confirmation");
        github.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("DEPLOY")]
    [InlineData("REPLACE onboardtest-dev")]
    public async Task Deploy_passes_an_accepted_confirmation_to_the_workflow(string confirmation)
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Post, "/repos/clarivex-tech/pervaxis-forge/actions/workflows/press-infra-deploy.yml/dispatches",
            _ => Json(HttpStatusCode.OK, """{"workflow_run_id":7,"html_url":"https://github.com/run/7"}"""));

        await CreateService(db, github).StartAsync(Slug, Plan() with { Mode = "deploy", Confirmation = confirmation }, "anand");

        var inputs = JsonDocument.Parse(github.Requests.Single().Body!).RootElement.GetProperty("inputs");
        inputs.GetProperty("mode").GetString().Should().Be("deploy");
        inputs.GetProperty("confirmation").GetString().Should().Be(confirmation);
    }

    [Fact]
    public async Task Start_without_a_token_is_unavailable()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();

        var act = () => CreateService(db, github, token: null).StartAsync(Slug, Plan(), "anand");

        await act.Should().ThrowAsync<PressInfraRunUnavailableException>();
        github.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Start_reports_a_GitHub_refusal_as_unavailable()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Post, "/repos/clarivex-tech/pervaxis-forge/actions/workflows/press-infra-deploy.yml/dispatches",
            _ => Json(HttpStatusCode.UnprocessableEntity, """{"message":"Unexpected inputs provided"}"""));

        var act = () => CreateService(db, github).StartAsync(Slug, Plan(), "anand");

        (await act.Should().ThrowAsync<PressInfraRunUnavailableException>()).Which.Message.Should().Contain("422");
    }

    [Fact]
    public async Task Get_an_in_progress_run_has_no_result()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Get, RunsPath + "42", _ => Json(HttpStatusCode.OK, Run("in_progress", null)));

        var run = await CreateService(db, github).GetAsync(Slug, 42);

        run!.State.Should().Be(PressInfraRunState.InProgress);
        run.Mode.Should().Be("plan");
        run.Environment.Should().Be("dev");
        run.RequestId.Should().Be(RequestId);
        run.Conclusion.Should().BeNull();
        run.Result.Should().BeNull();
    }

    [Fact]
    public async Task Get_a_completed_run_reads_its_result_and_follows_the_download_redirect_without_the_token()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Get, RunsPath + "42", _ => Json(HttpStatusCode.OK, Run("completed", "success")));
        github.On(HttpMethod.Get, RunsPath + "42/artifacts", _ => Json(HttpStatusCode.OK,
            """{"artifacts":[{"archive_download_url":"https://api.github.com/repos/clarivex-tech/pervaxis-forge/actions/artifacts/9/zip","size_in_bytes":900,"expired":false}]}"""));
        github.On(HttpMethod.Get, "/repos/clarivex-tech/pervaxis-forge/actions/artifacts/9/zip", _ =>
        {
            var redirect = new HttpResponseMessage(HttpStatusCode.Found);
            redirect.Headers.Location = new Uri("https://storage.example.net/artifact.zip?sig=abc");
            return redirect;
        });
        github.On(HttpMethod.Get, "/artifact.zip", _ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(ResultZip()) });

        var run = await CreateService(db, github).GetAsync(Slug, 42);

        run!.State.Should().Be(PressInfraRunState.Completed);
        run.Conclusion.Should().Be("success");
        run.Result!.Status.Should().Be("planned");
        run.Result.Summary.Should().Be("No changes.");
        run.Result.Plan!.HasChanges.Should().BeFalse();
        run.Result.Plan.DataRisk.Should().BeFalse();

        github.Requests.Should().Contain(r => r.Path == RunsPath + "42/artifacts" && r.Query.Contains("name=press-infra-" + RequestId));
        var storage = github.Requests.Single(r => r.Host == "storage.example.net");
        storage.Authorization.Should().BeNull("the GitHub token must never be sent to the storage host");
    }

    [Theory]
    [InlineData("Press Infra plan otherdomain-dev [8144025e-fa14-44d8-be5b-b0eec658bfc9]", ".github/workflows/press-infra-deploy.yml")]
    [InlineData("Press Infra plan onboardtest-dev [8144025e-fa14-44d8-be5b-b0eec658bfc9]", ".github/workflows/forge-deploy.yml")]
    [InlineData("Deploy", ".github/workflows/press-infra-deploy.yml")]
    public async Task Get_hides_runs_of_other_verticals_or_workflows(string title, string path)
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Get, RunsPath + "42", _ => Json(HttpStatusCode.OK,
            JsonSerializer.Serialize(new { display_title = title, path, status = "completed", conclusion = "success", html_url = "https://github.com/run/42" })));

        var run = await CreateService(db, github).GetAsync(Slug, 42);

        run.Should().BeNull();
    }

    [Fact]
    public async Task Get_an_unknown_run_returns_null()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Get, RunsPath + "42", _ => Json(HttpStatusCode.NotFound, """{"message":"Not Found"}"""));

        (await CreateService(db, github).GetAsync(Slug, 42)).Should().BeNull();
    }

    private static StartPressInfraRunRequest Plan() => new() { Mode = "plan", Environment = "dev", CostCenter = "CLV-PLATFORM" };

    private static string Run(string status, string? conclusion) => JsonSerializer.Serialize(new
    {
        display_title = $"Press Infra plan {Slug}-dev [{RequestId}]",
        path = ".github/workflows/press-infra-deploy.yml",
        status,
        conclusion,
        html_url = "https://github.com/clarivex-tech/pervaxis-forge/actions/runs/42",
    });

    private static byte[] ResultZip()
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry("result.json");
            using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
            writer.Write($$$"""
                {"requestId":"{{{RequestId}}}","mode":"plan","domain":"{{{Slug}}}","environment":"dev","status":"planned",
                 "failedStage":null,"summary":"No changes.",
                 "plan":{"hasChanges":false,"dataRisk":false,"resources":[],"summary":{"add":0,"modify":0,"remove":0,"replace":0}},
                 "parameters":[]}
                """);
        }
        return buffer.ToArray();
    }

    [Fact]
    public async Task Find_latest_returns_the_newest_run_for_this_vertical_and_environment()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Get, "/repos/clarivex-tech/pervaxis-forge/actions/workflows/press-infra-deploy.yml/runs",
            _ => Json(HttpStatusCode.OK, $$"""
                {"workflow_runs":[
                  {"id":50,"display_title":"Press Infra deploy other-dev [{{RequestId}}]"},
                  {"id":49,"display_title":"Press Infra deploy {{Slug}}-stage [{{RequestId}}]"},
                  {"id":42,"display_title":"Press Infra plan {{Slug}}-dev [{{RequestId}}]"},
                  {"id":41,"display_title":"Press Infra deploy {{Slug}}-dev [{{RequestId}}]"}]}
                """));
        github.On(HttpMethod.Get, RunsPath + "42", _ => Json(HttpStatusCode.OK, Run("in_progress", null)));

        var run = await CreateService(db, github).FindLatestAsync(Slug, "dev");

        run!.RunId.Should().Be(42);
        run.State.Should().Be(PressInfraRunState.InProgress);
    }

    [Fact]
    public async Task Find_latest_returns_null_when_the_vertical_has_no_recent_run()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Get, "/repos/clarivex-tech/pervaxis-forge/actions/workflows/press-infra-deploy.yml/runs",
            _ => Json(HttpStatusCode.OK, """{"workflow_runs":[{"id":50,"display_title":"Press Infra deploy other-dev [x1234567]"}]}"""));

        var run = await CreateService(db, github).FindLatestAsync(Slug, "dev");

        run.Should().BeNull();
    }

    private const string BootstrapDispatchPath = "/repos/clarivex-tech/pervaxis-forge/actions/workflows/account-bootstrap.yml/dispatches";

    private static StartAccountBootstrapRequest Bootstrap(string environment = "dev", string owner = "owner@clarivex.tech") =>
        new() { VerticalSlug = "demo1", Environment = environment, Owner = owner, CostCenter = "CLV-DEMO" };

    [Fact]
    public async Task Start_bootstrap_dispatches_the_account_bootstrap_workflow()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Post, BootstrapDispatchPath,
            _ => Json(HttpStatusCode.OK, """{"workflow_run_id":77,"run_url":"x","html_url":"https://github.com/run/77"}"""));

        var started = await CreateService(db, github).StartBootstrapAsync(Bootstrap(), "222222222222", "anand");

        started.RunId.Should().Be(77);
        started.Mode.Should().Be(PressInfraRunService.BootstrapMode);
        var inputs = JsonDocument.Parse(github.Requests.Single().Body!).RootElement.GetProperty("inputs");
        inputs.GetProperty("account").GetString().Should().Be("222222222222");
        inputs.GetProperty("domain").GetString().Should().Be("demo1");
        inputs.GetProperty("environment").GetString().Should().Be("dev");
        inputs.GetProperty("region").GetString().Should().Be("us-east-1");
        inputs.GetProperty("owner").GetString().Should().Be("owner@clarivex.tech");
        inputs.GetProperty("costCenter").GetString().Should().Be("CLV-DEMO");
        inputs.GetProperty("requestId").GetString().Should().Be(started.RequestId);
    }

    [Theory]
    [InlineData("12345", "dev", "owner@clarivex.tech", "accountId")]
    [InlineData("222222222222", "qa", "owner@clarivex.tech", "environment")]
    [InlineData("222222222222", "dev", "not-an-email", "owner")]
    public async Task Start_bootstrap_rejects_bad_input_without_calling_GitHub(string account, string environment, string owner, string field)
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();

        var act = () => CreateService(db, github).StartBootstrapAsync(Bootstrap(environment, owner), account, "anand");

        (await act.Should().ThrowAsync<PressInfraRunValidationException>()).Which.Errors.Should().ContainKey(field);
        github.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_bootstrap_reads_an_account_bootstrap_run()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Get, RunsPath + "77", _ => Json(HttpStatusCode.OK, $$"""
            {"display_title":"Account bootstrap demo1-dev [{{RequestId}}]","path":".github/workflows/account-bootstrap.yml",
             "status":"completed","conclusion":"success","html_url":"https://github.com/run/77"}
            """));

        var run = await CreateService(db, github).GetBootstrapAsync(77);

        run!.State.Should().Be(PressInfraRunState.Completed);
        run.Conclusion.Should().Be("success");
        run.Mode.Should().Be(PressInfraRunService.BootstrapMode);
        run.Environment.Should().Be("dev");
        run.RequestId.Should().Be(RequestId);
    }

    [Fact]
    public async Task Get_bootstrap_ignores_runs_of_other_workflows()
    {
        await using var db = await CreateDbAsync();
        var github = new FakeGitHub();
        github.On(HttpMethod.Get, RunsPath + "42", _ => Json(HttpStatusCode.OK, Run("completed", "success")));

        var run = await CreateService(db, github).GetBootstrapAsync(42);

        run.Should().BeNull();
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static PressInfraRunService CreateService(ForgeDbContext db, FakeGitHub github, string? token = "test-token") =>
        new(db,
            github,
            Options.Create(new PressInfraGitHubOptions { Token = token }),
            new MemoryCache(new MemoryCacheOptions()),
            NullLogger<PressInfraRunService>.Instance);

    private static async Task<ForgeDbContext> CreateDbAsync(string? accountId = Account)
    {
        var db = new ForgeDbContext(new DbContextOptionsBuilder<ForgeDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        await db.Database.EnsureCreatedAsync();
        var id = Guid.NewGuid();
        db.Verticals.Add(new Vertical
        {
            Id = id,
            Slug = Slug,
            DisplayName = "Onboard Test",
            OwnerTeam = "Platform",
            OwnerEmail = "owner@clarivex.tech",
            ComponentPrefix = "obt",
            LocalPort = 4201,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CloudConfig = new VerticalCloudConfig
            {
                Id = Guid.NewGuid(),
                VerticalId = id,
                Provider = "AWS",
                AwsAccountId = accountId,
                IamRoleArn = "arn:aws:iam::083901560490:role/forge-read",
                DefaultRegion = "us-east-1",
            },
        });
        await db.SaveChangesAsync();
        return db;
    }

    private sealed record SentRequest(HttpMethod Method, string Host, string Path, string Query, string? Authorization, string? Body);

    /// <summary>Answers GitHub API and storage calls by method and path, and records every request.</summary>
    private sealed class FakeGitHub : HttpMessageHandler, IHttpClientFactory
    {
        private readonly List<(HttpMethod Method, string Path, Func<HttpRequestMessage, HttpResponseMessage> Respond)> _routes = [];

        public List<SentRequest> Requests { get; } = [];

        public void On(HttpMethod method, string path, Func<HttpRequestMessage, HttpResponseMessage> respond) =>
            _routes.Add((method, path, respond));

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new SentRequest(request.Method, uri.Host, uri.AbsolutePath, uri.Query, request.Headers.Authorization?.ToString(), body));
            var route = _routes.FirstOrDefault(r => r.Method == request.Method && r.Path == uri.AbsolutePath);
            return route.Respond is null ? new HttpResponseMessage(HttpStatusCode.NotFound) : route.Respond(request);
        }
    }
}
