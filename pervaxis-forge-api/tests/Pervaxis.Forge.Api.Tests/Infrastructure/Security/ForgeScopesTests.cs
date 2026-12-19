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
using Pervaxis.Forge.Api.Infrastructure.Security;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Infrastructure.Security;

public sealed class ForgeScopesTests
{
    [Fact]
    public void AllSet_ContainsExactlyFiveScopes()
    {
        ForgeScopes.All.Should().HaveCount(5);
    }

    [Theory]
    [InlineData(ForgeScopes.Read)]
    [InlineData(ForgeScopes.Generate)]
    [InlineData(ForgeScopes.Push)]
    [InlineData(ForgeScopes.Deploy)]
    [InlineData(ForgeScopes.Admin)]
    public void AllSet_ContainsEachNamedScope(string scope)
    {
        ForgeScopes.All.Should().Contain(scope);
    }

    [Theory]
    [InlineData("read")]
    [InlineData("generate")]
    [InlineData("push")]
    [InlineData("deploy")]
    [InlineData("admin")]
    public void ScopeConstants_MatchExpectedStrings(string expected)
    {
        // Ensures the string values cannot drift from the well-known names.
        ForgeScopes.All.Should().Contain(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("write")]
    [InlineData("Read")]
    [InlineData("GENERATE")]
    [InlineData("unknown")]
    public void AllSet_DoesNotContainUnknownOrMiscasedScopes(string notAScope)
    {
        ForgeScopes.All.Should().NotContain(notAScope);
    }
}
