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

using System.Text.RegularExpressions;
using Amazon;
using Amazon.Runtime;
using Amazon.SecurityToken;
using Amazon.SecurityToken.Model;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Microsoft.EntityFrameworkCore;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Models.Responses;

namespace Pervaxis.Forge.Api.Services;

public interface IPressInfraStatusService
{
    /// <summary>
    /// Reads the Press Infra values published for a vertical and environment (spec R7, R10). Read-only: assumes the
    /// vertical's role and lists SSM parameters. Returns null when the vertical does not exist.
    /// </summary>
    /// <exception cref="ArgumentException">The environment is not dev, stage or prod.</exception>
    Task<PressInfraStatusResponse?> GetStatusAsync(string verticalSlug, string environment, CancellationToken ct = default);
}

/// <summary>Creates an SSM client for assumed-role credentials in a region. Replaced in tests.</summary>
public delegate IAmazonSimpleSystemsManagement SsmClientFactory(AWSCredentials credentials, RegionEndpoint region);

public sealed partial class PressInfraStatusService(
    ForgeDbContext db,
    IAmazonSecurityTokenService sts,
    SsmClientFactory ssmClientFactory,
    ILogger<PressInfraStatusService> logger) : IPressInfraStatusService
{
    /// <summary>The environments Press Infra supports (spec R1.2).</summary>
    public static readonly IReadOnlyList<string> Environments = ["dev", "stage", "prod"];

    /// <summary>Path of the chat usage table name (Press Infra SSM contract v1).</summary>
    public const string UsageTableSegment = "chat/usage-table";

    private const int MaxParameters = 50;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    public async Task<PressInfraStatusResponse?> GetStatusAsync(string verticalSlug, string environment, CancellationToken ct = default)
    {
        environment = (environment ?? string.Empty).Trim().ToLowerInvariant();
        if (!Environments.Contains(environment))
            throw new ArgumentException($"Environment must be one of {string.Join(", ", Environments)}.", nameof(environment));

        var vertical = await db.Verticals
            .AsNoTracking()
            .Include(v => v.CloudConfig)
            .FirstOrDefaultAsync(v => v.Slug == verticalSlug && v.IsActive, ct);
        if (vertical is null)
            return null;

        var domain = vertical.Slug;
        var config = vertical.CloudConfig;
        var accountId = config?.AwsAccountId;
        var region = config?.DefaultRegion;
        var result = new PressInfraStatusResponse
        {
            Domain = domain,
            Environment = environment,
            AccountId = accountId,
            Region = region,
            Status = PressInfraStatus.NotConfigured,
            DeployCommand = string.IsNullOrWhiteSpace(accountId) ? null : DeployCommand(accountId, domain, environment, region),
        };

        if (!DomainPattern().IsMatch(domain))
        {
            return result with
            {
                DeployCommand = null,
                Message = $"The vertical slug '{domain}' cannot be used as a Press Infra domain: it must be 3–30 lowercase letters, digits or single hyphens, starting with a letter.",
            };
        }

        if (!string.Equals(config?.Provider, "AWS", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(accountId) || string.IsNullOrWhiteSpace(config?.IamRoleArn)
            || string.IsNullOrWhiteSpace(region))
        {
            return result with { Message = "The vertical has no AWS account, IAM role and region. Add them to the vertical first." };
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);

        AWSCredentials credentials;
        try
        {
            var assumed = await sts.AssumeRoleAsync(new AssumeRoleRequest
            {
                RoleArn = config!.IamRoleArn,
                RoleSessionName = "forge-press-infra-read",
                DurationSeconds = 900,
            }, timeout.Token);
            credentials = new SessionAWSCredentials(
                assumed.Credentials.AccessKeyId, assumed.Credentials.SecretAccessKey, assumed.Credentials.SessionToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Press Infra status: could not assume the role of vertical {Slug}", domain);
            return result with { Status = PressInfraStatus.Unreachable, Message = $"Could not assume the vertical's IAM role: {ex.Message}" };
        }

        var path = $"/pervaxis/{domain}/{environment}/";
        var parameters = new List<PressInfraParameter>();
        try
        {
            using var ssm = ssmClientFactory(credentials, RegionEndpoint.GetBySystemName(region));
            string? nextToken = null;
            do
            {
                var page = await ssm.GetParametersByPathAsync(new GetParametersByPathRequest
                {
                    Path = path,
                    Recursive = true,
                    WithDecryption = false,
                    NextToken = nextToken,
                }, timeout.Token);

                foreach (var parameter in page.Parameters ?? [])
                {
                    // Press Infra never publishes secrets (spec R7.2); hide any encrypted value regardless.
                    var value = parameter.Type == ParameterType.SecureString ? "(encrypted value hidden)" : parameter.Value;
                    parameters.Add(new PressInfraParameter(parameter.Name, value));
                }

                nextToken = page.NextToken;
            }
            while (!string.IsNullOrEmpty(nextToken) && parameters.Count < MaxParameters);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Press Infra status: could not read SSM for vertical {Slug}", domain);
            return result with { Status = PressInfraStatus.Unreachable, Message = $"Could not read SSM Parameter Store in {region}: {ex.Message}" };
        }

        parameters.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        var usageTable = parameters.FirstOrDefault(p => p.Name == path + UsageTableSegment)?.Value;

        return usageTable is null
            ? result with
            {
                Status = PressInfraStatus.NotOnboarded,
                Parameters = parameters,
                Message = $"Press Infra is not deployed for {domain} ({environment}): {path}{UsageTableSegment} was not found.",
            }
            : result with { Status = PressInfraStatus.Onboarded, Parameters = parameters, UsageTableName = usageTable };
    }

    /// <summary>The deploy command from pervaxis-forge-infra/README.md, with placeholders for local values.</summary>
    private static string DeployCommand(string accountId, string domain, string environment, string? region) =>
        $".\\scripts\\deploy.ps1 -Profile <aws-profile> -AccountId {accountId} -Domain {domain} -Environment {environment} " +
        $"-Owner <owner-email> -CostCenter <cost-center>" + (string.IsNullOrWhiteSpace(region) ? string.Empty : $" -Region {region}");

    // Same rule as pervaxis-forge-infra/lib/config/inputs.ts.
    [GeneratedRegex("^[a-z](?!.*--)[a-z0-9-]{1,28}[a-z0-9]$", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex DomainPattern();
}
