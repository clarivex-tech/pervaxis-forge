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
using Pervaxis.Forge.Api.Models.Configuration;
using Pervaxis.Forge.Api.Services;
using Xunit;
namespace Pervaxis.Forge.Api.Tests.Services;
public class AccountEmailBuilderTests
{
    private static readonly ForgeAccountEmailOptions Options = new() { LocalPart = "mailbox", Domain = "example.com" };

    [Theory]
    [InlineData("dev", true)]
    [InlineData("prod2", true)]
    [InlineData("abcdefghijklmnopqrst", true)]
    [InlineData("ab", false)]
    [InlineData("abcdefghijklmnopqrstu", false)]
    [InlineData("Dev", false)]
    [InlineData("2dev", false)]
    [InlineData("my-dev", false)]
    [InlineData("my dev", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidAccountName_AllowsOneLowercaseWordOnly(string? name, bool expected)
    {
        AccountEmailBuilder.IsValidAccountName(name).Should().Be(expected);
    }

    [Fact]
    public void Build_UsesPlusAddressOfSharedMailbox()
    {
        AccountEmailBuilder.Build(Options, "demo1", "dev", [])
            .Should().Be("mailbox+demo1-dev@example.com");
    }

    [Fact]
    public void Build_AddsNumericSuffix_WhenAddressWasUsed()
    {
        var used = new[] { "MAILBOX+demo1-dev@example.com", "mailbox+demo1-dev-2@example.com" };

        AccountEmailBuilder.Build(Options, "demo1", "dev", used)
            .Should().Be("mailbox+demo1-dev-3@example.com");
    }

    [Fact]
    public void Build_NormalisesSettingCase()
    {
        var options = new ForgeAccountEmailOptions { LocalPart = " MailBox ", Domain = "Example.COM" };

        AccountEmailBuilder.Build(options, "demo1", "dev", [])
            .Should().Be("mailbox+demo1-dev@example.com");
    }

    [Theory]
    [InlineData("", "example.com")]
    [InlineData("mailbox", "")]
    [InlineData("mail+box", "example.com")]
    [InlineData("mailbox", "localhost")]
    public void Build_Throws_WhenSettingMissingOrInvalid(string localPart, string domain)
    {
        var options = new ForgeAccountEmailOptions { LocalPart = localPart, Domain = domain };

        var act = () => AccountEmailBuilder.Build(options, "demo1", "dev", []);

        act.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("demo1", "my-dev")]
    [InlineData("Demo1", "dev")]
    [InlineData("demo1@x", "dev")]
    public void Build_Throws_WhenSlugOrAccountNameInvalid(string slug, string accountName)
    {
        var act = () => AccountEmailBuilder.Build(Options, slug, accountName, []);

        act.Should().Throw<ArgumentException>();
    }
}
