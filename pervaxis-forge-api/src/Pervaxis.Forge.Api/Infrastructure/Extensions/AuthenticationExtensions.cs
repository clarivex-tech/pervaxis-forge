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

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Pervaxis.Forge.Api.Infrastructure.Security;
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Services;

namespace Pervaxis.Forge.Api.Infrastructure.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddForgeAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var oidcOptions = new ForgeOidcOptions();
        configuration.GetSection(ForgeOidcOptions.SectionName).Bind(oidcOptions);

        var authOptions = new ForgeAuthenticationOptions();
        configuration.GetSection(ForgeAuthenticationOptions.SectionName).Bind(authOptions);

        var scheme = authOptions.Scheme;

        // Validate OIDC config only when JWT is needed
        if (scheme is "Bearer" or "Both")
        {
            if (string.IsNullOrEmpty(oidcOptions.Authority))
                throw new InvalidOperationException(
                    $"Configuration key '{ForgeOidcOptions.SectionName}:Authority' is required when Scheme is '{scheme}'.");

            if (string.IsNullOrEmpty(oidcOptions.Audience))
                throw new InvalidOperationException(
                    $"Configuration key '{ForgeOidcOptions.SectionName}:Audience' is required when Scheme is '{scheme}'.");
        }

        var authBuilder = services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = scheme switch
            {
                "Bearer" => JwtBearerDefaults.AuthenticationScheme,
                "Both" => "ForgeMultiScheme",
                _ => "ForgeApiKey"
            };
            options.DefaultChallengeScheme = options.DefaultAuthenticateScheme;
        });

        // Always register ForgeApiKey scheme
        authBuilder.AddScheme<AuthenticationSchemeOptions, ForgeApiKeyAuthenticationHandler>(
            "ForgeApiKey", _ => { });

        // Register JwtBearer when needed
        if (scheme is "Bearer" or "Both")
        {
            var cognito = string.Equals(oidcOptions.Provider, "Cognito", StringComparison.OrdinalIgnoreCase);
            authBuilder.AddJwtBearer(options =>
            {
                options.Authority = oidcOptions.Authority;
                options.Audience = oidcOptions.Audience;
                if (!cognito)
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                    };
                    return;
                }

                // Cognito access tokens have no aud claim; OnTokenValidated checks client_id and token_use instead.
                // Claim names are kept as issued (cognito:groups, client_id) so they are not remapped.
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = oidcOptions.Authority,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    RequireSignedTokens = true,
                    RequireExpirationTime = true,
                    ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = "username",
                    RoleClaimType = ClaimTypes.Role,
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var problem = context.Principal is null
                            ? "The token has no claims."
                            : CognitoAccessToken.Problem(context.Principal, oidcOptions.Audience!);
                        if (problem is not null)
                        {
                            context.Fail(problem);
                            return Task.CompletedTask;
                        }

                        CognitoAccessToken.ApplyPermissions((ClaimsIdentity)context.Principal!.Identity!, oidcOptions.AdminGroup);
                        return Task.CompletedTask;
                    },
                };
            });
        }

        // Register PolicyScheme for "Both" mode
        if (scheme is "Both")
        {
            authBuilder.AddPolicyScheme("ForgeMultiScheme", "ForgeMultiScheme", options =>
            {
                options.ForwardDefaultSelector = context =>
                {
                    var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
                    if (!string.IsNullOrEmpty(authHeader) &&
                        authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    {
                        return JwtBearerDefaults.AuthenticationScheme;
                    }
                    return "ForgeApiKey";
                };
            });
        }

        // Authorization policies
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .AddAuthenticationSchemes(scheme switch
                {
                    "Bearer" => JwtBearerDefaults.AuthenticationScheme,
                    "Both" => "ForgeMultiScheme",
                    _ => "ForgeApiKey"
                })
                .RequireAuthenticatedUser()
                .Build();

            // Restricts credential management endpoints to the shared admin key (never to per-agent credentials).
            options.AddPolicy("ForgeAdmin", policy =>
                policy.RequireRole("forge-admin"));

            // Per-scope policies: the forge-admin role (shared key) satisfies any scope check;
            // per-agent credentials must carry the matching forge:scope claim.
            options.AddPolicy("forge.read", policy =>
                policy.RequireAssertion(ctx =>
                    ctx.User.IsInRole("forge-admin") ||
                    ctx.User.HasClaim("forge:scope", ForgeScopes.Read)));

            options.AddPolicy("forge.generate", policy =>
                policy.RequireAssertion(ctx =>
                    ctx.User.IsInRole("forge-admin") ||
                    ctx.User.HasClaim("forge:scope", ForgeScopes.Generate)));

            options.AddPolicy("forge.push", policy =>
                policy.RequireAssertion(ctx =>
                    ctx.User.IsInRole("forge-admin") ||
                    ctx.User.HasClaim("forge:scope", ForgeScopes.Push)));

            options.AddPolicy("forge.deploy", policy =>
                policy.RequireAssertion(ctx =>
                    ctx.User.IsInRole("forge-admin") ||
                    ctx.User.HasClaim("forge:scope", ForgeScopes.Deploy)));

            options.AddPolicy("forge.admin", policy =>
                policy.RequireAssertion(ctx =>
                    ctx.User.IsInRole("forge-admin") ||
                    ctx.User.HasClaim("forge:scope", ForgeScopes.Admin)));
        });

        // Add Swagger Bearer security definition when JWT is active
        if (scheme is "Bearer" or "Both")
        {
            services.ConfigureSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your JWT token"
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });
        }

        return services;
    }
}
