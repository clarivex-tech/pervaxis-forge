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
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Pervaxis.Forge.Api.Services;

namespace Pervaxis.Forge.Api.Tests.Services;

public sealed class FrappeSecretServiceTests
{
    private Mock<IAmazonSecretsManager> CreateMockSecretsManager()
        => new(MockBehavior.Strict);

    private Mock<ILogger<FrappeSecretService>> CreateMockLogger()
        => new(MockBehavior.Loose);

    [Fact]
    public async Task StoreAsync_CreatesNewSecret_WhenSecretDoesNotExist()
    {
        // Arrange
        var mockSecretsManager = CreateMockSecretsManager();
        var mockLogger = CreateMockLogger();
        var verticalId = "test-vertical";
        var siteUrl = "https://frappe.example.com";
        var apiKey = "test-api-key";
        var apiSecret = "test-api-secret";

        mockSecretsManager
            .Setup(sm => sm.PutSecretValueAsync(
                It.Is<PutSecretValueRequest>(r => r.SecretId == "forge/vertical/test-vertical/frappe"),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ResourceNotFoundException("Secret not found"));

        mockSecretsManager
            .Setup(sm => sm.CreateSecretAsync(
                It.Is<CreateSecretRequest>(r => r.Name == "forge/vertical/test-vertical/frappe"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreateSecretResponse
            {
                ARN = "arn:aws:secretsmanager:us-east-1:123456789012:secret:forge/vertical/test-vertical/frappe-AbCdEf"
            });

        var service = new FrappeSecretService(mockSecretsManager.Object, mockLogger.Object);

        // Act
        var arn = await service.StoreAsync(verticalId, siteUrl, apiKey, apiSecret);

        // Assert
        arn.Should().StartWith("arn:aws:secretsmanager:");
        mockSecretsManager.VerifyAll();
    }

    [Fact]
    public async Task StoreAsync_UpdatesExistingSecret_WhenSecretExists()
    {
        // Arrange
        var mockSecretsManager = CreateMockSecretsManager();
        var mockLogger = CreateMockLogger();
        var verticalId = "test-vertical";
        var siteUrl = "https://frappe.example.com";
        var apiKey = "test-api-key";
        var apiSecret = "test-api-secret";

        mockSecretsManager
            .Setup(sm => sm.PutSecretValueAsync(
                It.Is<PutSecretValueRequest>(r =>
                    r.SecretId == "forge/vertical/test-vertical/frappe" &&
                    r.SecretString.Contains("test-api-key")),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PutSecretValueResponse
            {
                ARN = "arn:aws:secretsmanager:us-east-1:123456789012:secret:forge/vertical/test-vertical/frappe-AbCdEf"
            });

        var service = new FrappeSecretService(mockSecretsManager.Object, mockLogger.Object);

        // Act
        var arn = await service.StoreAsync(verticalId, siteUrl, apiKey, apiSecret);

        // Assert
        arn.Should().StartWith("arn:aws:secretsmanager:");
        mockSecretsManager.VerifyAll();
    }

    [Fact]
    public async Task RetrieveAsync_ReturnsCredentials_WhenSecretExists()
    {
        // Arrange
        var mockSecretsManager = CreateMockSecretsManager();
        var mockLogger = CreateMockLogger();
        var verticalId = "test-vertical";
        var siteUrl = "https://frappe.example.com";
        var apiKey = "test-api-key";
        var apiSecret = "test-api-secret";

        var secretJson = $$"""
            {
                "siteUrl": "{{siteUrl}}",
                "apiKey": "{{apiKey}}",
                "apiSecret": "{{apiSecret}}"
            }
            """;

        mockSecretsManager
            .Setup(sm => sm.GetSecretValueAsync(
                It.Is<GetSecretValueRequest>(r => r.SecretId == "forge/vertical/test-vertical/frappe"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetSecretValueResponse
            {
                SecretString = secretJson
            });

        var service = new FrappeSecretService(mockSecretsManager.Object, mockLogger.Object);

        // Act
        var credentials = await service.RetrieveAsync(verticalId);

        // Assert
        credentials.Should().NotBeNull();
        credentials?.SiteUrl.Should().Be(siteUrl);
        credentials?.ApiKey.Should().Be(apiKey);
        credentials?.ApiSecret.Should().Be(apiSecret);
        mockSecretsManager.VerifyAll();
    }

    [Fact]
    public async Task RetrieveAsync_ReturnsNull_WhenSecretNotFound()
    {
        // Arrange
        var mockSecretsManager = CreateMockSecretsManager();
        var mockLogger = CreateMockLogger();
        var verticalId = "test-vertical";

        mockSecretsManager
            .Setup(sm => sm.GetSecretValueAsync(
                It.Is<GetSecretValueRequest>(r => r.SecretId == "forge/vertical/test-vertical/frappe"),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ResourceNotFoundException("Secret not found"));

        var service = new FrappeSecretService(mockSecretsManager.Object, mockLogger.Object);

        // Act
        var credentials = await service.RetrieveAsync(verticalId);

        // Assert
        credentials.Should().BeNull();
        mockSecretsManager.VerifyAll();
    }

    [Fact]
    public async Task RetrieveAsync_ReturnsNull_WhenSecretContainsInvalidJson()
    {
        // Arrange
        var mockSecretsManager = CreateMockSecretsManager();
        var mockLogger = CreateMockLogger();
        var verticalId = "test-vertical";

        mockSecretsManager
            .Setup(sm => sm.GetSecretValueAsync(
                It.Is<GetSecretValueRequest>(r => r.SecretId == "forge/vertical/test-vertical/frappe"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetSecretValueResponse
            {
                SecretString = "{ invalid json }"
            });

        var service = new FrappeSecretService(mockSecretsManager.Object, mockLogger.Object);

        // Act
        var credentials = await service.RetrieveAsync(verticalId);

        // Assert
        credentials.Should().BeNull();
        mockSecretsManager.VerifyAll();
    }

    [Fact]
    public async Task RetrieveAsync_ReturnsNull_WhenSecretIsEmpty()
    {
        // Arrange
        var mockSecretsManager = CreateMockSecretsManager();
        var mockLogger = CreateMockLogger();
        var verticalId = "test-vertical";

        mockSecretsManager
            .Setup(sm => sm.GetSecretValueAsync(
                It.Is<GetSecretValueRequest>(r => r.SecretId == "forge/vertical/test-vertical/frappe"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetSecretValueResponse
            {
                SecretString = string.Empty
            });

        var service = new FrappeSecretService(mockSecretsManager.Object, mockLogger.Object);

        // Act
        var credentials = await service.RetrieveAsync(verticalId);

        // Assert
        credentials.Should().BeNull();
        mockSecretsManager.VerifyAll();
    }

    [Fact]
    public async Task ValidateAsync_ReturnsTrue_WhenSecretExists()
    {
        // Arrange
        var mockSecretsManager = CreateMockSecretsManager();
        var mockLogger = CreateMockLogger();
        var verticalId = "test-vertical";

        mockSecretsManager
            .Setup(sm => sm.DescribeSecretAsync(
                It.Is<DescribeSecretRequest>(r => r.SecretId == "forge/vertical/test-vertical/frappe"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DescribeSecretResponse());

        var service = new FrappeSecretService(mockSecretsManager.Object, mockLogger.Object);

        // Act
        var isValid = await service.ValidateAsync(verticalId);

        // Assert
        isValid.Should().BeTrue();
        mockSecretsManager.VerifyAll();
    }

    [Fact]
    public async Task ValidateAsync_ReturnsFalse_WhenSecretNotFound()
    {
        // Arrange
        var mockSecretsManager = CreateMockSecretsManager();
        var mockLogger = CreateMockLogger();
        var verticalId = "test-vertical";

        mockSecretsManager
            .Setup(sm => sm.DescribeSecretAsync(
                It.Is<DescribeSecretRequest>(r => r.SecretId == "forge/vertical/test-vertical/frappe"),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ResourceNotFoundException("Secret not found"));

        var service = new FrappeSecretService(mockSecretsManager.Object, mockLogger.Object);

        // Act
        var isValid = await service.ValidateAsync(verticalId);

        // Assert
        isValid.Should().BeFalse();
        mockSecretsManager.VerifyAll();
    }
}
