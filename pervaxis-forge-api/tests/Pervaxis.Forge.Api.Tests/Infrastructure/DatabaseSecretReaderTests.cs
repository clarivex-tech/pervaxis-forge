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
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using FluentAssertions;
using Moq;
using Pervaxis.Forge.Api.Infrastructure.Database;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Infrastructure;

public sealed class DatabaseSecretReaderTests
{
    private const string RdsSecret = "rds!db-1234";
    private const string Base = "Host=pervaxis-forge-db.example.rds.amazonaws.com;Port=5432;Database=forge;Username=forge_admin;SSL Mode=Require";

    [Fact]
    public async Task Connection_from_settings_and_password_from_the_RDS_secret()
    {
        var client = SecretsReturning(RdsSecret, """{"username":"forge_admin","password":"rotated-1"}""");

        var connection = await new DatabaseSecretReader(client.Object, null, null, RdsSecret, Base).ReadAsync(CancellationToken.None);

        connection.Host.Should().Be("pervaxis-forge-db.example.rds.amazonaws.com");
        connection.Database.Should().Be("forge");
        connection.Username.Should().Be("forge_admin");
        connection.Password.Should().Be("rotated-1");
        connection.SslMode.Should().Be(Npgsql.SslMode.Require);
    }

    [Fact]
    public async Task Reading_again_picks_up_a_rotated_password()
    {
        var client = new Mock<IAmazonSecretsManager>();
        client.SetupSequence(c => c.GetSecretValueAsync(It.Is<GetSecretValueRequest>(r => r.SecretId == RdsSecret), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetSecretValueResponse { SecretString = """{"username":"forge_admin","password":"old"}""" })
            .ReturnsAsync(new GetSecretValueResponse { SecretString = """{"username":"forge_admin","password":"new"}""" });
        var reader = new DatabaseSecretReader(client.Object, null, null, RdsSecret, Base);

        var first = await reader.ReadAsync(CancellationToken.None);
        var second = await reader.ReadAsync(CancellationToken.None);

        DatabaseSecretReader.GetRefreshedPassword(first, second).Should().Be("new");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Port=5432;Username=forge_admin")]
    public async Task Settings_connection_needs_host_and_database(string? baseConnection)
    {
        var client = SecretsReturning(RdsSecret, """{"username":"forge_admin","password":"p"}""");

        var act = () => new DatabaseSecretReader(client.Object, null, null, RdsSecret, baseConnection).ReadAsync(CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Neither_secret_configured_is_an_error()
    {
        var act = () => new DatabaseSecretReader(Mock.Of<IAmazonSecretsManager>(), null, null, null, Base).ReadAsync(CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task A_full_connection_secret_still_works()
    {
        var client = SecretsReturning("forge/db", """{"ConnectionStrings__ForgeDb":"Host=h;Database=forge;Username=u;Password=p"}""");

        var connection = await new DatabaseSecretReader(client.Object, "forge/db").ReadAsync(CancellationToken.None);

        connection.Host.Should().Be("h");
        connection.Password.Should().Be("p");
    }

    private static Mock<IAmazonSecretsManager> SecretsReturning(string secretId, string value)
    {
        var client = new Mock<IAmazonSecretsManager>();
        client.Setup(c => c.GetSecretValueAsync(It.Is<GetSecretValueRequest>(r => r.SecretId == secretId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetSecretValueResponse { SecretString = value });
        return client;
    }
}
