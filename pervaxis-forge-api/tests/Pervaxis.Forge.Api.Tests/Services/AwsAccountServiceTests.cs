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
using Amazon.Organizations;
using Amazon.Organizations.Model;
using Amazon.SecurityToken;
using Amazon.SecurityToken.Model;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Models.Requests;
using Pervaxis.Forge.Api.Services;
using Xunit;
using StsCredentials = Amazon.SecurityToken.Model.Credentials;
namespace Pervaxis.Forge.Api.Tests.Services;
public class AwsAccountServiceTests
{
    private const string RoleArn = "arn:aws:iam::111111111111:role/pervaxis-forge-account-creator";
    private readonly Mock<IAmazonSecurityTokenService> _sts = new();
    private readonly Mock<IAmazonOrganizations> _organizations = new();
    private CreateAccountRequest? _sent;

    public AwsAccountServiceTests()
    {
        _sts.Setup(s => s.AssumeRoleAsync(It.IsAny<AssumeRoleRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AssumeRoleResponse
            {
                Credentials = new StsCredentials { AccessKeyId = "TESTACCESSKEYID00000", SecretAccessKey = "secret", SessionToken = "token" },
            });
        _organizations.Setup(o => o.ListAccountsAsync(It.IsAny<ListAccountsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListAccountsResponse
            {
                Accounts = [new Account { Name = "other-dev", Email = "mailbox+demo1-dev@example.com" }],
            });
        _organizations.Setup(o => o.ListCreateAccountStatusAsync(It.IsAny<ListCreateAccountStatusRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListCreateAccountStatusResponse { CreateAccountStatuses = [] });
        _organizations.Setup(o => o.CreateAccountAsync(It.IsAny<CreateAccountRequest>(), It.IsAny<CancellationToken>()))
            .Callback<CreateAccountRequest, CancellationToken>((r, _) => _sent = r)
            .ReturnsAsync(new CreateAccountResponse
            {
                CreateAccountStatus = new CreateAccountStatus { Id = "car-abcdef123456", State = CreateAccountState.IN_PROGRESS },
            });
    }

    private const string OuId = "ou-ab12-abcdefgh";
    private const string NewAccount = "222222222222";

    private AwsAccountService Service(string roleArn = RoleArn, string localPart = "mailbox", string ouId = OuId) => new(
        _sts.Object,
        _ => _organizations.Object,
        Options.Create(new ForgeAccountEmailOptions { LocalPart = localPart, Domain = "example.com" }),
        Options.Create(new ForgeAccountCreationOptions { RoleArn = roleArn, VerticalsOuId = ouId }),
        NullLogger<AwsAccountService>.Instance);

    private void AccountIs(string parentId, ParentType parentType, params (string Key, string Value)[] tags)
    {
        _organizations.Setup(o => o.ListTagsForResourceAsync(It.IsAny<ListTagsForResourceRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListTagsForResourceResponse { Tags = tags.Select(t => new Amazon.Organizations.Model.Tag { Key = t.Key, Value = t.Value }).ToList() });
        _organizations.Setup(o => o.ListParentsAsync(It.IsAny<ListParentsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListParentsResponse { Parents = [new Parent { Id = parentId, Type = parentType }] });
    }

    private static readonly (string, string)[] ForgeTags = [("pervaxis:managed-by", "forge"), ("pervaxis:vertical", "demo1")];

    [Fact]
    public async Task Prepare_MovesForgeAccountFromRootIntoVerticalsOu()
    {
        AccountIs("r-ab12", ParentType.ROOT, ForgeTags);

        await Service().PrepareForBootstrapAsync(NewAccount, "demo1");

        _organizations.Verify(o => o.MoveAccountAsync(
            It.Is<MoveAccountRequest>(r => r.AccountId == NewAccount && r.SourceParentId == "r-ab12" && r.DestinationParentId == OuId),
            It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Prepare_DoesNothing_WhenAlreadyInVerticalsOu()
    {
        AccountIs(OuId, ParentType.ORGANIZATIONAL_UNIT, ForgeTags);

        await Service().PrepareForBootstrapAsync(NewAccount, "demo1");

        _organizations.Verify(o => o.MoveAccountAsync(It.IsAny<MoveAccountRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("forge", "other")]
    [InlineData("press-infra", "demo1")]
    [InlineData(null, null)]
    public async Task Prepare_RejectsAccountsForgeDidNotCreateForThisVertical(string? managedBy, string? vertical)
    {
        var tags = new List<(string, string)>();
        if (managedBy is not null) tags.Add(("pervaxis:managed-by", managedBy));
        if (vertical is not null) tags.Add(("pervaxis:vertical", vertical));
        AccountIs("r-ab12", ParentType.ROOT, [.. tags]);

        var act = () => Service().PrepareForBootstrapAsync(NewAccount, "demo1");

        await act.Should().ThrowAsync<ValidationException>();
        _organizations.Verify(o => o.MoveAccountAsync(It.IsAny<MoveAccountRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Prepare_RejectsAccountsInAnotherOu()
    {
        AccountIs("ou-ab12-zzzzzzzz", ParentType.ORGANIZATIONAL_UNIT, ForgeTags);

        var act = () => Service().PrepareForBootstrapAsync(NewAccount, "demo1");

        await act.Should().ThrowAsync<ValidationException>();
        _organizations.Verify(o => o.MoveAccountAsync(It.IsAny<MoveAccountRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("12345", OuId)]
    [InlineData(NewAccount, "")]
    public async Task Prepare_RejectsBadIdOrMissingOu_WithoutCallingAws(string accountId, string ouId)
    {
        var act = () => Service(ouId: ouId).PrepareForBootstrapAsync(accountId, "demo1");

        await act.Should().ThrowAsync<Exception>().Where(e => e is ValidationException || e is AwsAccountUnavailableException);
        _sts.VerifyNoOtherCalls();
    }

    private static CreateAwsAccountRequest Request(string slug = "demo1", string name = "dev") =>
        new() { VerticalSlug = slug, AccountName = name };

    [Fact]
    public async Task Create_SendsDerivedNameEmailAndAccessRole()
    {
        var result = await Service().CreateAsync(Request());

        result.RequestId.Should().Be("car-abcdef123456");
        result.State.Should().Be("IN_PROGRESS");
        result.AccountName.Should().Be("demo1-dev");
        _sent!.AccountName.Should().Be("demo1-dev");
        // The first address is taken by another account, so the suffix applies.
        _sent.Email.Should().Be("mailbox+demo1-dev-2@example.com");
        result.Email.Should().Be(_sent.Email);
        _sent.RoleName.Should().Be(AwsAccountService.AccessRoleName);
        _sent.Tags.Should().Contain(t => t.Key == "pervaxis:vertical" && t.Value == "demo1");
        _sts.Verify(s => s.AssumeRoleAsync(It.Is<AssumeRoleRequest>(r => r.RoleArn == RoleArn), It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData("demo1", "my-dev")]
    [InlineData("demo1", "Dev")]
    [InlineData("Demo1", "dev")]
    [InlineData("demo--1", "dev")]
    [InlineData("abcdefghijklmnopqrstuvwxyzabcd", "dev")]
    public async Task Create_RejectsInvalidInput_WithoutCallingAws(string slug, string name)
    {
        var act = () => Service().CreateAsync(Request(slug, name));

        await act.Should().ThrowAsync<ValidationException>();
        _sts.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Create_RejectsNameAlreadyInOrganization()
    {
        _organizations.Setup(o => o.ListAccountsAsync(It.IsAny<ListAccountsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListAccountsResponse { Accounts = [new Account { Name = "Demo1-Dev", Email = "x@example.com" }] });

        var act = () => Service().CreateAsync(Request());

        await act.Should().ThrowAsync<AwsAccountConflictException>();
        _organizations.Verify(o => o.CreateAccountAsync(It.IsAny<CreateAccountRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void ExistingAccount(string vertical)
    {
        _organizations.Setup(o => o.ListAccountsAsync(It.IsAny<ListAccountsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListAccountsResponse
            {
                Accounts = [new Account { Id = NewAccount, Name = "demo1-dev", Email = "mailbox+demo1-dev@example.com" }],
            });
        AccountIs("r-ab12", ParentType.ROOT, ("pervaxis:managed-by", "forge"), ("pervaxis:vertical", vertical));
        _organizations.Setup(o => o.ListCreateAccountStatusAsync(
                It.Is<ListCreateAccountStatusRequest>(r => r.States.Contains(CreateAccountState.SUCCEEDED)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListCreateAccountStatusResponse
            {
                CreateAccountStatuses =
                [
                    new CreateAccountStatus { Id = "car-other0000001", AccountId = "333333333333", State = CreateAccountState.SUCCEEDED },
                    new CreateAccountStatus { Id = "car-earlier00001", AccountId = NewAccount, AccountName = "demo1-dev", State = CreateAccountState.SUCCEEDED },
                ],
            });
    }

    [Fact]
    public async Task Create_ContinuesWithTheAccountForgeAlreadyCreatedForThisVertical()
    {
        ExistingAccount("demo1");

        var result = await Service().CreateAsync(Request());

        result.RequestId.Should().Be("car-earlier00001");
        result.State.Should().Be("SUCCEEDED");
        result.AccountId.Should().Be(NewAccount);
        result.Email.Should().Be("mailbox+demo1-dev@example.com");
        _organizations.Verify(o => o.CreateAccountAsync(It.IsAny<CreateAccountRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_StillRejectsTheName_WhenTheAccountBelongsToAnotherVertical()
    {
        ExistingAccount("other");

        var act = () => Service().CreateAsync(Request());

        await act.Should().ThrowAsync<AwsAccountConflictException>();
        _organizations.Verify(o => o.CreateAccountAsync(It.IsAny<CreateAccountRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_RejectsNameBeingCreated()
    {
        _organizations.Setup(o => o.ListCreateAccountStatusAsync(It.IsAny<ListCreateAccountStatusRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListCreateAccountStatusResponse
            {
                CreateAccountStatuses = [new CreateAccountStatus { AccountName = "demo1-dev", State = CreateAccountState.IN_PROGRESS }],
            });

        var act = () => Service().CreateAsync(Request());

        await act.Should().ThrowAsync<AwsAccountConflictException>();
    }

    [Fact]
    public async Task Create_ReadsEveryPageOfAccounts()
    {
        _organizations.SetupSequence(o => o.ListAccountsAsync(It.IsAny<ListAccountsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListAccountsResponse { Accounts = [new Account { Name = "a", Email = "a@example.com" }], NextToken = "next" })
            .ReturnsAsync(new ListAccountsResponse { Accounts = [new Account { Name = "demo1-dev", Email = "b@example.com" }] });

        var act = () => Service().CreateAsync(Request());

        await act.Should().ThrowAsync<AwsAccountConflictException>();
    }

    [Theory]
    [InlineData("", "mailbox")]
    [InlineData(RoleArn, "")]
    public async Task Create_IsUnavailable_WhenNotConfigured(string roleArn, string localPart)
    {
        var act = () => Service(roleArn, localPart).CreateAsync(Request());

        await act.Should().ThrowAsync<AwsAccountUnavailableException>();
        _organizations.Verify(o => o.CreateAccountAsync(It.IsAny<CreateAccountRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_IsUnavailable_WhenRoleCannotBeAssumed()
    {
        _sts.Setup(s => s.AssumeRoleAsync(It.IsAny<AssumeRoleRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonSecurityTokenServiceException("denied"));

        var act = () => Service().CreateAsync(Request());

        await act.Should().ThrowAsync<AwsAccountUnavailableException>();
    }

    [Fact]
    public async Task GetRequest_ReturnsAccountId_OnlyWhenSucceeded()
    {
        _organizations.Setup(o => o.DescribeCreateAccountStatusAsync(It.IsAny<DescribeCreateAccountStatusRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DescribeCreateAccountStatusResponse
            {
                CreateAccountStatus = new CreateAccountStatus
                {
                    Id = "car-abcdef123456", AccountName = "demo1-dev", State = CreateAccountState.SUCCEEDED, AccountId = "222222222222",
                },
            });

        var result = await Service().GetRequestAsync("car-abcdef123456");

        result!.State.Should().Be("SUCCEEDED");
        result.AccountId.Should().Be("222222222222");
        result.FailureReason.Should().BeNull();
    }

    [Fact]
    public async Task GetRequest_ReturnsFailureReason_WhenFailed()
    {
        _organizations.Setup(o => o.DescribeCreateAccountStatusAsync(It.IsAny<DescribeCreateAccountStatusRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DescribeCreateAccountStatusResponse
            {
                CreateAccountStatus = new CreateAccountStatus
                {
                    Id = "car-abcdef123456", AccountName = "demo1-dev", State = CreateAccountState.FAILED,
                    FailureReason = CreateAccountFailureReason.EMAIL_ALREADY_EXISTS,
                },
            });

        var result = await Service().GetRequestAsync("car-abcdef123456");

        result!.State.Should().Be("FAILED");
        result.AccountId.Should().BeNull();
        result.FailureReason.Should().Be("EMAIL_ALREADY_EXISTS");
    }

    [Fact]
    public async Task GetRequest_ReturnsNull_WhenUnknown()
    {
        _organizations.Setup(o => o.DescribeCreateAccountStatusAsync(It.IsAny<DescribeCreateAccountStatusRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new CreateAccountStatusNotFoundException("not found"));

        var result = await Service().GetRequestAsync("car-abcdef123456");

        result.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("car-../x")]
    public async Task GetRequest_RejectsMalformedId(string requestId)
    {
        var act = () => Service().GetRequestAsync(requestId);

        await act.Should().ThrowAsync<ValidationException>();
    }
}
