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
using Amazon.Organizations;
using Amazon.Organizations.Model;
using Amazon.Runtime;
using Amazon.SecurityToken;
using Amazon.SecurityToken.Model;
using Microsoft.Extensions.Options;
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Models.Responses;
using OrgTag = Amazon.Organizations.Model.Tag;
namespace Pervaxis.Forge.Api.Services;
/// <summary>Creates an Organizations client for assumed-role credentials. Replaced in tests.</summary>
public delegate IAmazonOrganizations OrganizationsClientFactory(AWSCredentials credentials);

/// <summary>
/// Creates vertical AWS accounts through the management-account role (issues #393, #394). Logs never hold the
/// account ID or the email.
/// </summary>
public sealed partial class AwsAccountService(
    IAmazonSecurityTokenService sts,
    OrganizationsClientFactory organizationsClientFactory,
    IOptions<ForgeAccountEmailOptions> emailOptions,
    IOptions<ForgeAccountCreationOptions> creationOptions,
    ILogger<AwsAccountService> logger) : IAwsAccountService
{
    /// <summary>The role Organizations creates in the new account; Forge bootstraps the account through it (#395).</summary>
    public const string AccessRoleName = "OrganizationAccountAccessRole";
    private const int MaxSlugLength = 29;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    public async Task<AwsAccountRequestResponse> CreateAsync(CreateAwsAccountRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var slug = (request.VerticalSlug ?? string.Empty).Trim();
        var accountName = (request.AccountName ?? string.Empty).Trim();
        var failures = new List<ValidationFailure>();
        if (slug.Length > MaxSlugLength || !SlugPattern().IsMatch(slug))
            failures.Add(new ValidationFailure(nameof(request.VerticalSlug),
                $"Vertical slug must be lowercase letters, digits and single hyphens, starting with a letter, at most {MaxSlugLength} characters."));
        if (!AccountEmailBuilder.IsValidAccountName(accountName))
            failures.Add(new ValidationFailure(nameof(request.AccountName),
                "Account name must be one word: lowercase letters and digits, starting with a letter, 3 to 20 characters."));
        if (failures.Count > 0)
            throw new ValidationException(failures);

        // Fail on missing settings before touching AWS.
        var email = emailOptions.Value;
        try
        {
            AccountEmailBuilder.Build(email, slug, accountName, []);
        }
        catch (InvalidOperationException ex)
        {
            throw new AwsAccountUnavailableException("The account email setting is not configured.", ex);
        }

        var fullName = $"{slug}-{accountName}";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);
        using var organizations = await CreateClientAsync(timeout.Token);
        try
        {
            var accounts = await ListAccountsAsync(organizations, timeout.Token);
            var existing = accounts.FirstOrDefault(a => string.Equals(a.Name, fullName, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                var earlier = await FindForgeCreationAsync(organizations, existing, slug, timeout.Token)
                    ?? throw new AwsAccountConflictException(fullName);
                logger.LogInformation("AWS account for vertical {Slug} ({AccountName}) already created by Forge: request {RequestId}",
                    slug, fullName, earlier.Id);
                return Map(earlier, fullName) with { Email = existing.Email };
            }
            if (await IsBeingCreatedAsync(organizations, fullName, timeout.Token))
                throw new AwsAccountConflictException(fullName);
            var emails = accounts.Select(a => a.Email).Where(e => !string.IsNullOrEmpty(e)).ToList();

            var address = AccountEmailBuilder.Build(email, slug, accountName, emails);
            var created = await organizations.CreateAccountAsync(new CreateAccountRequest
            {
                AccountName = fullName,
                Email = address,
                RoleName = AccessRoleName,
                IamUserAccessToBilling = IAMUserAccessToBilling.DENY,
                Tags =
                [
                    new OrgTag { Key = "pervaxis:managed-by", Value = "forge" },
                    new OrgTag { Key = "pervaxis:vertical", Value = slug },
                ],
            }, timeout.Token);

            var status = created.CreateAccountStatus;
            logger.LogInformation("AWS account requested for vertical {Slug} ({AccountName}): request {RequestId}",
                slug, fullName, status.Id);
            return Map(status, fullName) with { Email = address };
        }
        catch (AmazonOrganizationsException ex)
        {
            logger.LogWarning("AWS account creation for vertical {Slug} failed: {ErrorCode}", slug, ex.ErrorCode);
            throw new AwsAccountUnavailableException($"AWS Organizations rejected the request ({ex.ErrorCode}).", ex);
        }
    }

    public async Task<AwsAccountRequestResponse?> GetRequestAsync(string requestId, CancellationToken ct = default)
    {
        requestId = (requestId ?? string.Empty).Trim();
        if (!RequestIdPattern().IsMatch(requestId))
            throw new ValidationException([new ValidationFailure(nameof(requestId), "Request ID must look like car-<letters and digits>.")]);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);
        using var organizations = await CreateClientAsync(timeout.Token);
        try
        {
            var response = await organizations.DescribeCreateAccountStatusAsync(
                new DescribeCreateAccountStatusRequest { CreateAccountRequestId = requestId }, timeout.Token);
            return Map(response.CreateAccountStatus, response.CreateAccountStatus.AccountName);
        }
        catch (CreateAccountStatusNotFoundException)
        {
            return null;
        }
        catch (AmazonOrganizationsException ex)
        {
            logger.LogWarning("Reading AWS account request {RequestId} failed: {ErrorCode}", requestId, ex.ErrorCode);
            throw new AwsAccountUnavailableException($"AWS Organizations rejected the request ({ex.ErrorCode}).", ex);
        }
    }

    public async Task PrepareForBootstrapAsync(string accountId, string verticalSlug, CancellationToken ct = default)
    {
        accountId = (accountId ?? string.Empty).Trim();
        verticalSlug = (verticalSlug ?? string.Empty).Trim();
        if (!AccountIdPattern().IsMatch(accountId))
            throw new ValidationException([new ValidationFailure(nameof(accountId), "Account ID must be 12 digits.")]);
        var ouId = creationOptions.Value.VerticalsOuId?.Trim() ?? string.Empty;
        if (!OuIdPattern().IsMatch(ouId))
            throw new AwsAccountUnavailableException("The forge-verticals OU is not configured.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Timeout);
        using var organizations = await CreateClientAsync(timeout.Token);
        try
        {
            // Only accounts Forge created for this vertical: the OU grants admin to the bootstrap workflow.
            if (!IsForgeAccountFor(await ReadTagsAsync(organizations, accountId, timeout.Token), verticalSlug))
            {
                throw new ValidationException([new ValidationFailure(nameof(accountId),
                    "The account was not created by Forge for this vertical.")]);
            }

            var parents = await organizations.ListParentsAsync(new ListParentsRequest { ChildId = accountId }, timeout.Token);
            var parent = parents.Parents?.FirstOrDefault()
                ?? throw new AwsAccountUnavailableException("AWS did not return the account's parent.");
            if (parent.Id == ouId)
                return;
            if (parent.Type != ParentType.ROOT)
            {
                throw new ValidationException([new ValidationFailure(nameof(accountId),
                    "The account is in another organizational unit. Forge only moves accounts from the root.")]);
            }

            await organizations.MoveAccountAsync(new MoveAccountRequest
            {
                AccountId = accountId,
                SourceParentId = parent.Id,
                DestinationParentId = ouId,
            }, timeout.Token);
            logger.LogInformation("AWS account of vertical {Slug} moved into the forge-verticals OU", verticalSlug);
        }
        catch (AccountNotFoundException)
        {
            throw new ValidationException([new ValidationFailure(nameof(accountId), "The Organization has no account with that ID.")]);
        }
        catch (AmazonOrganizationsException ex)
        {
            logger.LogWarning("Preparing the AWS account of vertical {Slug} failed: {ErrorCode}", verticalSlug, ex.ErrorCode);
            throw new AwsAccountUnavailableException($"AWS Organizations rejected the request ({ex.ErrorCode}).", ex);
        }
    }

    private async Task<IAmazonOrganizations> CreateClientAsync(CancellationToken ct)
    {
        var roleArn = creationOptions.Value.RoleArn?.Trim() ?? string.Empty;
        if (!RoleArnPattern().IsMatch(roleArn))
            throw new AwsAccountUnavailableException("The account creation role is not configured.");
        try
        {
            var assumed = await sts.AssumeRoleAsync(new AssumeRoleRequest
            {
                RoleArn = roleArn,
                RoleSessionName = "forge-account-creation",
                DurationSeconds = 900,
            }, ct);
            return organizationsClientFactory(new SessionAWSCredentials(
                assumed.Credentials.AccessKeyId, assumed.Credentials.SecretAccessKey, assumed.Credentials.SessionToken));
        }
        catch (AmazonServiceException ex)
        {
            logger.LogWarning("Could not assume the account creation role: {ErrorCode}", ex.ErrorCode);
            throw new AwsAccountUnavailableException("Could not assume the account creation role.", ex);
        }
    }

    private static async Task<List<Account>> ListAccountsAsync(IAmazonOrganizations organizations, CancellationToken ct)
    {
        var accounts = new List<Account>();
        string? nextToken = null;
        do
        {
            var page = await organizations.ListAccountsAsync(new ListAccountsRequest { NextToken = nextToken }, ct);
            accounts.AddRange(page.Accounts ?? []);
            nextToken = page.NextToken;
        }
        while (!string.IsNullOrEmpty(nextToken));
        return accounts;
    }

    private static async Task<Dictionary<string, string>> ReadTagsAsync(
        IAmazonOrganizations organizations, string accountId, CancellationToken ct)
    {
        var tags = new Dictionary<string, string>(StringComparer.Ordinal);
        string? nextToken = null;
        do
        {
            var page = await organizations.ListTagsForResourceAsync(
                new ListTagsForResourceRequest { ResourceId = accountId, NextToken = nextToken }, ct);
            foreach (var tag in page.Tags ?? [])
                tags[tag.Key] = tag.Value;
            nextToken = page.NextToken;
        }
        while (!string.IsNullOrEmpty(nextToken));
        return tags;
    }

    private static bool IsForgeAccountFor(IReadOnlyDictionary<string, string> tags, string verticalSlug) =>
        tags.TryGetValue("pervaxis:managed-by", out var managedBy) && managedBy == "forge"
        && tags.TryGetValue("pervaxis:vertical", out var vertical) && vertical == verticalSlug;

    /// <summary>
    /// The creation request of an account Forge already created for this vertical, so a wizard that lost its progress
    /// can continue instead of being told the name is taken. Null for any other account.
    /// </summary>
    private static async Task<CreateAccountStatus?> FindForgeCreationAsync(
        IAmazonOrganizations organizations, Account existing, string verticalSlug, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(existing.Id) || !IsForgeAccountFor(await ReadTagsAsync(organizations, existing.Id, ct), verticalSlug))
            return null;
        string? nextToken = null;
        do
        {
            var page = await organizations.ListCreateAccountStatusAsync(new ListCreateAccountStatusRequest
            {
                States = [CreateAccountState.SUCCEEDED],
                NextToken = nextToken,
            }, ct);
            var match = (page.CreateAccountStatuses ?? []).FirstOrDefault(s => s.AccountId == existing.Id);
            if (match is not null)
                return match;
            nextToken = page.NextToken;
        }
        while (!string.IsNullOrEmpty(nextToken));
        return null;
    }

    private static async Task<bool> IsBeingCreatedAsync(IAmazonOrganizations organizations, string accountName, CancellationToken ct)
    {
        string? nextToken = null;
        do
        {
            var page = await organizations.ListCreateAccountStatusAsync(new ListCreateAccountStatusRequest
            {
                States = [CreateAccountState.IN_PROGRESS],
                NextToken = nextToken,
            }, ct);
            if ((page.CreateAccountStatuses ?? []).Any(s => string.Equals(s.AccountName, accountName, StringComparison.OrdinalIgnoreCase)))
                return true;
            nextToken = page.NextToken;
        }
        while (!string.IsNullOrEmpty(nextToken));
        return false;
    }

    private static AwsAccountRequestResponse Map(CreateAccountStatus status, string accountName)
    {
        var state = status.State?.Value ?? "IN_PROGRESS";
        return new AwsAccountRequestResponse
        {
            RequestId = status.Id,
            State = state,
            AccountName = accountName,
            AccountId = state == "SUCCEEDED" ? status.AccountId : null,
            FailureReason = state == "FAILED" ? status.FailureReason?.Value : null,
        };
    }

    [GeneratedRegex("^[a-z][a-z0-9]*(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    [GeneratedRegex("^\\d{12}$")]
    private static partial Regex AccountIdPattern();

    [GeneratedRegex("^ou-[a-z0-9]{4,32}-[a-z0-9]{8,32}$")]
    private static partial Regex OuIdPattern();

    [GeneratedRegex("^car-[a-z0-9]{8,32}$")]
    private static partial Regex RequestIdPattern();

    [GeneratedRegex("^arn:aws:iam::\\d{12}:role/[A-Za-z0-9+=,.@_-]{1,64}$")]
    private static partial Regex RoleArnPattern();
}
