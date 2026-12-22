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

using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Amazon.SecretsManager;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Infrastructure;

/// <summary>
/// The Launchpad signs users in with Cognito and calls the API with their access token (#441). These tests send real
/// RS256 tokens through the whole pipeline; only the signing keys come from the test instead of Cognito's JWKS.
/// </summary>
public sealed class CognitoJwtAuthenticationTests : IAsyncLifetime
{
    private const string Issuer = "https://cognito-idp.us-east-1.amazonaws.com/us-east-1_TestPool";
    private const string ClientId = "launchpadtestclient";
    private const string AdminGroup = "forge-admins";
    private const string ReadPath = "/api/v1/capability-registry";
    private const string AdminPath = "/api/v1/verticals";

    private static readonly RsaSecurityKey SigningKey = new(RSA.Create(2048)) { KeyId = "test-key" };
    private static readonly RsaSecurityKey OtherKey = new(RSA.Create(2048)) { KeyId = "test-key" };

    private readonly string _apiKey = Guid.NewGuid().ToString("N");
    private WebApplicationFactory<Program> _factory = null!;

    public Task InitializeAsync()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Forge:Authentication:Scheme", "Both");
            builder.UseSetting("Forge:Authentication:ApiKey", _apiKey);
            builder.UseSetting("Forge:DataProtection:Enabled", "false");
            builder.UseSetting("Forge:Oidc:Provider", "Cognito");
            builder.UseSetting("Forge:Oidc:Authority", Issuer);
            builder.UseSetting("Forge:Oidc:Audience", ClientId);
            builder.UseSetting("Forge:Oidc:AdminGroup", AdminGroup);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IAmazonSecretsManager>();
                services.AddSingleton(Mock.Of<IAmazonSecretsManager>());
                // Cognito's discovery document and JWKS, served from memory instead of the network.
                services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                {
                    var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
                    configuration.SigningKeys.Add(SigningKey);
                    options.Configuration = configuration;
                    options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
                });
            });
        });
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task An_admin_can_read_and_reach_admin_endpoints()
    {
        var token = Token(groups: [AdminGroup]);

        (await Send(HttpMethod.Get, ReadPath, token)).Should().Be(HttpStatusCode.OK);
        // Authorization passes; the malformed body is then rejected by the endpoint itself.
        (await Send(HttpMethod.Post, AdminPath, token, "not json")).Should().NotBe(HttpStatusCode.Unauthorized)
            .And.NotBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_user_without_the_admin_group_may_only_read()
    {
        var token = Token(groups: ["someone-else"]);

        (await Send(HttpMethod.Get, ReadPath, token)).Should().Be(HttpStatusCode.OK);
        (await Send(HttpMethod.Post, AdminPath, token, "{}")).Should().Be(HttpStatusCode.Forbidden);
        (await Send(HttpMethod.Post, AdminPath, Token(groups: null), "{}")).Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Roles_or_scopes_inside_the_token_grant_nothing()
    {
        var token = Token(groups: [], extra: new Dictionary<string, object>
        {
            ["forge:scope"] = new[] { "forge.admin", "forge.deploy" },
            ["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] = "forge-admin",
            ["role"] = "forge-admin",
        });

        (await Send(HttpMethod.Post, AdminPath, token, "{}")).Should().Be(HttpStatusCode.Forbidden);
    }

    public static TheoryData<string> RejectedTokens => new()
    {
        "expired", "issued to another client", "an ID token", "another issuer", "signed with another key", "unsigned",
    };

    [Theory]
    [MemberData(nameof(RejectedTokens))]
    public async Task Invalid_tokens_are_rejected(string kind)
    {
        var token = kind switch
        {
            "expired" => Token(groups: [AdminGroup], expires: DateTime.UtcNow.AddMinutes(-10)),
            "issued to another client" => Token(groups: [AdminGroup], clientId: "another-client"),
            "an ID token" => Token(groups: [AdminGroup], tokenUse: "id"),
            "another issuer" => Token(groups: [AdminGroup], issuer: "https://cognito-idp.us-east-1.amazonaws.com/us-east-1_Other"),
            "signed with another key" => Token(groups: [AdminGroup], key: OtherKey),
            "unsigned" => Unsigned(),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        (await Send(HttpMethod.Get, ReadPath, token)).Should().Be(HttpStatusCode.Unauthorized);
        (await Send(HttpMethod.Post, AdminPath, token, "{}")).Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Automation_keeps_using_the_api_key_and_anonymous_calls_fail()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        (await client.GetAsync(ReadPath)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var request = new HttpRequestMessage(HttpMethod.Get, ReadPath);
        request.Headers.Add("X-Api-Key", _apiKey);
        (await client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<HttpStatusCode> Send(HttpMethod method, string path, string token, string? json = null)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (json is not null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private static string Token(
        string[]? groups,
        string tokenUse = "access",
        string clientId = ClientId,
        string issuer = Issuer,
        DateTime? expires = null,
        SecurityKey? key = null,
        Dictionary<string, object>? extra = null)
    {
        var claims = new Dictionary<string, object>
        {
            ["sub"] = Guid.NewGuid().ToString(),
            ["username"] = "forge-user",
            ["token_use"] = tokenUse,
            ["client_id"] = clientId,
            ["scope"] = "openid email profile",
        };
        if (groups is not null)
            claims["cognito:groups"] = groups;
        foreach (var (name, value) in extra ?? [])
            claims[name] = value;

        var expiry = expires ?? DateTime.UtcNow.AddMinutes(30);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Claims = claims,
            IssuedAt = expiry.AddMinutes(-60),
            NotBefore = expiry.AddMinutes(-60),
            Expires = expiry,
            SigningCredentials = new SigningCredentials(key ?? SigningKey, SecurityAlgorithms.RsaSha256),
        });
    }

    private static string Unsigned()
    {
        static string Encode(string json) => Base64UrlEncoder.Encode(json);
        var payload = $$"""{"iss":"{{Issuer}}","token_use":"access","client_id":"{{ClientId}}","cognito:groups":["{{AdminGroup}}"],"exp":{{DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeSeconds()}}}""";
        return $"{Encode("""{"alg":"none","typ":"JWT"}""")}.{Encode(payload)}.";
    }
}
