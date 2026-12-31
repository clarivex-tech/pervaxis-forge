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

using Amazon.Extensions.NETCore.Setup;
using Amazon.AspNetCore.DataProtection.SSM;
using Amazon.SecretsManager;
using Amazon.SecurityToken;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi.Models;
using System.Threading.RateLimiting;
using Npgsql;
using Octokit;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Repositories;
using Pervaxis.Forge.Api.Data.Repositories.Organization;
using Pervaxis.Forge.Api.Domains.ModuleGenerator;
using Pervaxis.Forge.Api.Infrastructure.Repositories;
using Pervaxis.Forge.Api.Endpoints;
using Pervaxis.Forge.Api.Endpoints.IdentityEndpoints;
using Pervaxis.Forge.Api.Endpoints.Organization;
using Pervaxis.Forge.Api.Infrastructure.Database;
using Pervaxis.Forge.Api.Infrastructure.Extensions;
using Pervaxis.Forge.Api.Infrastructure.Http;
using Pervaxis.Forge.Api.Infrastructure.Middleware;
using Pervaxis.Forge.Api.Infrastructure.Security;
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Services;
using Pervaxis.Forge.Engine.Generation;
using Amazon.Lambda.AspNetCoreServer;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);

var isRunningInLambda = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AWS_LAMBDA_FUNCTION_NAME"));
var dataProtectionEnabled = !isRunningInLambda && builder.Configuration.GetValue<bool>("Forge:DataProtection:Enabled");
var dataProtectionPrefix = builder.Configuration["Forge:DataProtection:Prefix"] ?? "/Pervaxis/Forge/DataProtection";
var dataProtectionKmsKeyId = builder.Configuration["Forge:DataProtection:KmsKeyId"];

if (dataProtectionEnabled)
{
    builder.Services.AddDataProtection()
        .SetApplicationName("Pervaxis.Forge.Api")
        .PersistKeysToAWSSystemsManager(dataProtectionPrefix, options =>
        {
            if (!string.IsNullOrWhiteSpace(dataProtectionKmsKeyId))
            {
                options.KMSKeyId = dataProtectionKmsKeyId;
            }
        });
}

builder.AddForgeSerilog();
builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection", LogLevel.Information);
builder.Logging.AddFilter("Amazon.AspNetCore.DataProtection.SSM", LogLevel.Information);
builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection.Repositories.EphemeralXmlRepository", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection.KeyManagement.XmlKeyManager", LogLevel.Warning);

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

// Forge always uses PostgreSQL. Tests use their own in-memory database.
{
    var dbSecretId = builder.Configuration["Database:SecretId"];
    var dbCredentialsSecretId = builder.Configuration["Database:CredentialsSecretId"];

    if (!string.IsNullOrWhiteSpace(dbSecretId) || !string.IsNullOrWhiteSpace(dbCredentialsSecretId))
    {
        // AWS Secrets Manager path — credential rotation enabled. Either a full connection secret (Database:SecretId),
        // or ConnectionStrings:ForgeDb without a password plus a username/password secret such as the RDS-managed one
        // (Database:CredentialsSecretId).
        // NpgsqlDataSource is a singleton; DatabaseConnectionOpener handles 28P01 retries.
        builder.Services.AddSingleton(provider => new DatabaseSecretReader(
            provider.GetRequiredService<IAmazonSecretsManager>(),
            dbSecretId,
            builder.Configuration["Database:RootCertificate"],
            dbCredentialsSecretId,
            builder.Configuration.GetConnectionString("ForgeDb")));

        builder.Services.AddSingleton<NpgsqlDataSource>(provider =>
        {
            var reader = provider.GetRequiredService<DatabaseSecretReader>();
            var initial = reader.ReadAsync(CancellationToken.None).GetAwaiter().GetResult();
            return NpgsqlDataSource.Create(initial.ConnectionString);
        });

        builder.Services.AddSingleton(provider => new DatabaseConnectionOpener(
            provider.GetRequiredService<NpgsqlDataSource>(),
            provider.GetRequiredService<DatabaseSecretReader>().ReadAsync));

        builder.Services.AddSingleton<DatabaseConnectionInterceptor>();

        builder.Services.AddDbContextPool<ForgeDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>(), npgsql =>
                npgsql.CommandTimeout(10))
                .AddInterceptors(provider.GetRequiredService<DatabaseConnectionInterceptor>()));
    }
    else
    {
        // Plain connection string path — no credential rotation.
        builder.Services.AddDbContextPool<ForgeDbContext>(options =>
            options.UseNpgsql(
                builder.Configuration.GetConnectionString("ForgeDb"),
                npgsql =>
                {
                    npgsql.EnableRetryOnFailure(3);
                    npgsql.CommandTimeout(10);
                }));
    }
}

builder.Services.AddScoped<IVerticalService, VerticalService>();
builder.Services.AddScoped<IAgentCredentialService, AgentCredentialService>();
builder.Services.AddScoped<IHumanApprovalService, HumanApprovalService>();
builder.Services.AddScoped<IFrappeSecretService, FrappeSecretService>();
builder.Services.AddScoped<ITenantRepository, TenantRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IMembershipRepository, MembershipRepository>();
builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
builder.Services.AddScoped<IReconciliationRepository, ReconciliationRepository>();

// Phase 2A: Press-level user management repositories
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IPressRoleRepository, PressRoleRepository>();
builder.Services.AddScoped<IPressGroupRepository, PressGroupRepository>();
builder.Services.AddScoped<IUserPressContextRepository, UserPressContextRepository>();
builder.Services.AddScoped<IUserPressGroupRepository, UserPressGroupRepository>();

builder.Services.AddHttpClient<Pervaxis.Forge.Engine.NuGet.NuGetVersionResolver>(client =>
{
    client.DefaultRequestHeaders.Add("User-Agent", "Pervaxis-Forge");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddSingleton<Pervaxis.Forge.Engine.NuGet.INuGetVersionResolver, Pervaxis.Forge.Engine.NuGet.NuGetVersionResolver>();

builder.Services.AddScoped<PrintGenerator>();
builder.Services.AddScoped<IGitHubService, GitHubService>();
// Frappe Cloud API client for site creation and integration.
builder.Services.AddHttpClient<IFrappeCloudClient, FrappeCloudClient>();
// Print repositories in the Forge GitHub organization (docs/FORGE_GITHUB_STUDIO_SPEC.md).
builder.Services.AddOptions<ForgeGitHubOptions>().BindConfiguration(ForgeGitHubOptions.SectionName);
builder.Services.AddSingleton<IGitHubStudioTokenProvider, GitHubStudioTokenProvider>();
builder.Services.AddScoped<IPrintRepositoryService, PrintRepositoryService>();
builder.Services.AddScoped<IGitHubDeploymentSettingsService, GitHubDeploymentSettingsService>();
builder.Services.AddScoped<IGenerationService, GenerationService>();
builder.Services.AddModuleGenerator();

builder.Services.AddDefaultAWSOptions(builder.Configuration.GetAWSOptions());
builder.Services.AddAWSService<IAmazonSecurityTokenService>();
builder.Services.AddAWSService<IAmazonSecretsManager>();
builder.Services.AddOptions<ForgeAuthenticationOptions>()
    .BindConfiguration(ForgeAuthenticationOptions.SectionName);
builder.Services.AddOptions<ForgeSecretsOptions>()
    .BindConfiguration(ForgeSecretsOptions.SectionName);
builder.Services.AddOptions<ForgeDataClassificationOptions>()
    .BindConfiguration(ForgeDataClassificationOptions.SectionName);
builder.Services.AddSingleton<ForgeDataRedaction>();
builder.Services.AddOptions<ForgeOutputCachingOptions>()
    .BindConfiguration(ForgeOutputCachingOptions.SectionName);
builder.Services.AddMemoryCache();
builder.Services.AddOutputCache();
builder.Services.AddOptions<ForgeRateLimitingOptions>()
    .BindConfiguration(ForgeRateLimitingOptions.SectionName);
builder.Services.AddRateLimiter(limiterOptions =>
{
    var rateLimiting = builder.Configuration.GetSection(ForgeRateLimitingOptions.SectionName)
        .Get<ForgeRateLimitingOptions>() ?? new ForgeRateLimitingOptions();

    if (rateLimiting.Enabled)
    {
        limiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        limiterOptions.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = Math.Max(1, rateLimiting.PermitLimit),
                    Window = TimeSpan.FromMinutes(Math.Max(1, rateLimiting.WindowMinutes)),
                    QueueLimit = 0,
                    AutoReplenishment = true,
                }));
    }
});
builder.Services.AddForgeAuthentication(builder.Configuration);
builder.Services.Configure<ForgeOidcOptions>(builder.Configuration.GetSection(ForgeOidcOptions.SectionName));
builder.Services.Configure<ForgeTenantOptions>(builder.Configuration.GetSection(ForgeTenantOptions.SectionName));
builder.Services.Configure<ForgeOutboxOptions>(builder.Configuration.GetSection(ForgeOutboxOptions.SectionName));
builder.Services.Configure<ForgeAccountEmailOptions>(builder.Configuration.GetSection(ForgeAccountEmailOptions.SectionName));
builder.Services.Configure<ForgeAccountCreationOptions>(builder.Configuration.GetSection(ForgeAccountCreationOptions.SectionName));
// Organizations is a global service served from us-east-1.
builder.Services.AddSingleton<OrganizationsClientFactory>(
    _ => credentials => new Amazon.Organizations.AmazonOrganizationsClient(credentials, Amazon.RegionEndpoint.USEast1));
builder.Services.AddScoped<IAwsAccountService, AwsAccountService>();
// Launch Starter Apps (issue #408).
builder.Services.AddSingleton<StarterCatalog>();
builder.Services.AddScoped<IStarterAppsService, StarterAppsService>();
builder.Services.AddScoped<IStarterAppsLauncher, StarterAppsLauncher>();
builder.Services.AddSingleton<IForgeHashingService, ForgeHashingService>();
builder.Services.AddSingleton<Func<string, IGitHubClient>>(
    _ => token => new GitHubClient(new ProductHeaderValue("pervaxis-forge"))
    {
        Credentials = new Credentials(token)
    });
builder.Services.AddScoped<IVerticalConnectivityValidator, VerticalConnectivityValidator>();
// Press Infra status: reads SSM in the vertical's account with assumed-role credentials.
builder.Services.AddSingleton<SsmClientFactory>(
    _ => (credentials, region) => new Amazon.SimpleSystemsManagement.AmazonSimpleSystemsManagementClient(credentials, region));
builder.Services.AddScoped<IPressInfraStatusService, PressInfraStatusService>();
// Press Infra runs: starts the press-infra-deploy GitHub workflow and reads its result (spec 3.8).
builder.Services.AddOptions<PressInfraGitHubOptions>()
    .BindConfiguration(PressInfraGitHubOptions.SectionName);
// No retries: retrying a dispatch could start a second run. Redirects are off so the token never leaves GitHub.
builder.Services.AddHttpClient(PressInfraRunService.HttpClientName, client =>
{
    client.BaseAddress = new Uri((builder.Configuration["GitHub:BaseUrl"] ?? "https://api.github.com").TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(20);
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
.AddHttpMessageHandler<CorrelationIdHandler>();
builder.Services.AddHttpClient(PressInfraRunService.HttpClientName + ".Storage", client =>
    client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<IPressInfraRunService, PressInfraRunService>();

const string ForgeUiCorsPolicy = "ForgeUi";
builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration
        .GetSection("Forge:Cors:AllowedOrigins")
        .Get<string[]>() ?? ["http://localhost:4200"];

    options.AddPolicy(ForgeUiCorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Pervaxis Forge API",
        Version = "v1",
        Description = "Internal admin API for vertical enrollment and service generation. " +
                      "Forge is the provisioning backbone for all Clarivex business verticals.",
        Contact = new OpenApiContact
        {
            Name = "Clarivex Technologies",
            Url = new Uri("https://clarivex.tech")
        }
    });
});

// Cross-cutting concerns: resilience options, tracing, validation, versioning
builder.Services.Configure<ForgeResilienceOptions>(
    builder.Configuration.GetSection(ForgeResilienceOptions.SectionName));
builder.Services.AddForgeTracing(builder.Configuration);
builder.Services.AddForgeMetrics(builder.Configuration);
builder.Services.AddForgeValidation();
builder.Services.AddForgeVersioning();

// HTTP infrastructure: context accessor, delegating handlers, typed clients
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<CorrelationIdHandler>();
builder.Services.AddTransient<JwtPropagationHandler>();
builder.Services.AddTransient<ExternalAuthHandler>();
builder.Services.AddTransient<HttpLoggingHandler>();

builder.Services.AddHttpClient<IGitHubHttpClient, GitHubHttpClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["GitHub:BaseUrl"] ?? "https://api.github.com");
    client.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
})
.AddHttpMessageHandler<CorrelationIdHandler>()
.AddHttpMessageHandler<HttpLoggingHandler>()
.AddForgeResilience(builder.Configuration.GetSection("Resilience:GitHub"));

builder.Services.AddHttpClient<IForgeInternalHttpClient, ForgeInternalHttpClient>(client =>
{
    // Base address configured per deployment
})
.AddHttpMessageHandler<CorrelationIdHandler>()
.AddHttpMessageHandler<JwtPropagationHandler>()
.AddHttpMessageHandler<HttpLoggingHandler>()
.AddForgeResilience(builder.Configuration.GetSection("Resilience:Internal"));

builder.Services.AddHttpClient<IForgeExternalHttpClient, ForgeExternalHttpClient>(client =>
{
    var baseUrl = builder.Configuration["ExternalServices:BaseUrl"];
    if (!string.IsNullOrEmpty(baseUrl))
        client.BaseAddress = new Uri(baseUrl);
})
.AddHttpMessageHandler<CorrelationIdHandler>()
.AddHttpMessageHandler<ExternalAuthHandler>()
.AddHttpMessageHandler<HttpLoggingHandler>()
.AddForgeResilience(builder.Configuration.GetSection("Resilience:External"));

var app = builder.Build();

app.Logger.LogInformation(
    dataProtectionEnabled
        ? "Data Protection configured for prefix {Prefix} with KMS key {KmsKeyId}"
        : "Data Protection SSM persistence is disabled in this environment",
    dataProtectionPrefix,
    string.IsNullOrWhiteSpace(dataProtectionKmsKeyId) ? "<default AWS-managed SSM encryption>" : dataProtectionKmsKeyId);

// Cross-cutting middleware (order is critical)
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlerMiddleware>();
app.UseMiddleware<JwtPropagationMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Forge:EnableSwagger"))
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Pervaxis Forge API v1"));
}

app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseOutputCache();
app.UseRateLimiter();
app.Use(async (context, next) =>
{
    var startedAt = Stopwatch.GetTimestamp();
    await next();

    var elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
    var actor = context.User.Identity?.IsAuthenticated == true
        ? context.User.Identity?.Name ?? "authenticated-user"
        : "anonymous";

    app.Logger.LogInformation(
        "Audit event {AuditAction} {Method} {Path} {StatusCode} {ElapsedMs}ms {Actor} {TraceId}",
        "request",
        context.Request.Method,
        context.Request.Path.Value,
        context.Response.StatusCode,
        elapsedMs,
        actor,
        context.TraceIdentifier);
});
app.UseCors(ForgeUiCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

// Keep Lambda startup lean: schema migrations must run out of band because
// they can exceed the cold-start budget and cause INIT timeouts.
if (!isRunningInLambda && app.Environment.IsDevelopment())
{
    await ApplyPendingMigrationsAsync(app.Services);
}

app.MapVerticalEndpoints();
app.MapGenerationEndpoints();
app.MapModuleGeneratorEndpoints();
app.MapModuleEndpoints();
app.MapGitHubEndpoints();
app.MapAgentCredentialEndpoints();
app.MapHumanApprovalEndpoints();
app.MapAwsAccountEndpoints();
app.MapStarterAppsEndpoints();
app.MapFrappeEndpoints();
app.MapIdentityEndpoints();

// Phase 2A: Press-level user management endpoints
app.MapDepartmentEndpoints();
app.MapPressRoleEndpoints();
app.MapPressGroupEndpoints();
app.MapUserPressContextEndpoints();
app.MapUserPressGroupEndpoints();

app.Run();

static async Task ApplyPendingMigrationsAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ForgeDbContext>();
    await db.Database.MigrateAsync();
}

public partial class Program;
