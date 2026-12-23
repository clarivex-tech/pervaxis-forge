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
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;
using Pervaxis.Forge.Api.Services;
using Xunit;

namespace Pervaxis.Forge.Api.Tests.Services;

public sealed class FrappeCloudClientTests
{
    private static readonly string TestApiKey = "test-api-key-123";
    private static readonly string TestApiSecret = "test-api-secret-456";

    private static void SetCredentials(FrappeCloudClient client, string apiKey, string apiSecret)
    {
        var clientType = typeof(FrappeCloudClient);
        var apiKeyField = clientType.GetField("_apiKey", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var apiSecretField = clientType.GetField("_apiSecret", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        apiKeyField!.SetValue(client, apiKey);
        apiSecretField!.SetValue(client, apiSecret);
    }

    [Fact]
    public async Task CreateSiteAsync_WithoutInitialization_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.CreateSiteAsync("test-site"));

        ex.Message.Should().Contain("not initialized");
    }

    [Fact]
    public async Task GetSiteAsync_WithoutInitialization_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.GetSiteAsync("test-site"));

        ex.Message.Should().Contain("not initialized");
    }

    [Fact]
    public async Task ListSitesAsync_WithoutInitialization_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.ListSitesAsync());

        ex.Message.Should().Contain("not initialized");
    }

    [Fact]
    public async Task CreateSiteAsync_WithHttpError_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.BadRequest,
            Content = new StringContent("{\"exc\":\"Frappe.ValidationError\"}", System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.CreateSiteAsync("test-site"));

        ex.Message.Should().Contain("API error");
        ex.StatusCode.Should().Be((int)HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateSiteAsync_WithInvalidJsonResponse_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("invalid json", System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.CreateSiteAsync("test-site"));

        ex.Message.Should().Contain("Invalid JSON format");
    }

    [Fact]
    public async Task ListSitesAsync_ReturnsMultipleSites()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var responseContent = new
        {
            message = new object[]
            {
                new
                {
                    name = "site1",
                    status = "Active",
                    domain = "site1.frappe.cloud",
                    creation = DateTime.UtcNow.AddDays(-1),
                    modified = DateTime.UtcNow,
                },
                new
                {
                    name = "site2",
                    status = "Suspended",
                    domain = "site2.frappe.cloud",
                    creation = DateTime.UtcNow.AddDays(-2),
                    modified = DateTime.UtcNow.AddDays(-1),
                },
            },
        };

        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(JsonSerializer.Serialize(responseContent), System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        // Act
        var sites = await client.ListSitesAsync();

        // Assert
        sites.Should().HaveCount(2);
        sites[0].Name.Should().Be("site1");
        sites[1].Name.Should().Be("site2");
    }

    [Fact]
    public async Task ListSitesAsync_WithHttpError_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.Unauthorized,
            Content = new StringContent("{\"exc\":\"Frappe.AuthenticationError\"}", System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.ListSitesAsync());

        ex.Message.Should().Contain("API error");
        ex.StatusCode.Should().Be((int)HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetSiteAsync_ReturnsCorrectSite()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var responseContent = new
        {
            message = new
            {
                name = "my-site",
                status = "Active",
                domain = "my-site.frappe.cloud",
                creation = DateTime.UtcNow.AddDays(-10),
                modified = DateTime.UtcNow,
            },
        };

        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(JsonSerializer.Serialize(responseContent), System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        // Act
        var site = await client.GetSiteAsync("my-site");

        // Assert
        site.Name.Should().Be("my-site");
        site.Status.Should().Be("Active");
        site.Domain.Should().Be("my-site.frappe.cloud");
    }

    [Fact]
    public async Task CreateSiteAsync_WithValidResponse_ReturnsSiteObject()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var responseContent = new
        {
            message = new
            {
                name = "test-site",
                status = "Active",
                domain = "test-site.frappe.cloud",
                creation = DateTime.UtcNow,
                modified = DateTime.UtcNow,
            },
        };

        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(JsonSerializer.Serialize(responseContent), System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        // Act
        var site = await client.CreateSiteAsync("test-site", "Frappe Cloud", "en");

        // Assert
        site.Name.Should().Be("test-site");
        site.Status.Should().Be("Active");
        site.Domain.Should().Be("test-site.frappe.cloud");
    }

    [Fact]
    public async Task CreateIntegrationUserAsync_WithoutInitialization_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);
        var userRequest = new FrappeIntegrationUserRequest("user@example.com", "Integration", "User");

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.CreateIntegrationUserAsync("https://example.frappe.cloud", userRequest));

        ex.Message.Should().Contain("not initialized");
    }

    [Fact]
    public async Task CreateIntegrationUserAsync_WithValidResponse_ReturnsUserWithCredentials()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var responseContent = new
        {
            data = new
            {
                email = "integration@example.com",
                api_key = "api-key-12345",
                api_secret = "api-secret-67890",
            },
        };

        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(JsonSerializer.Serialize(responseContent), System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        var userRequest = new FrappeIntegrationUserRequest("integration@example.com", "Integration", "User");

        // Act
        var user = await client.CreateIntegrationUserAsync("https://example.frappe.cloud", userRequest);

        // Assert
        user.Email.Should().Be("integration@example.com");
        user.ApiKey.Should().Be("api-key-12345");
        user.ApiSecret.Should().Be("api-secret-67890");
    }

    [Fact]
    public async Task CreateIntegrationUserAsync_WithHttpError_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.Forbidden,
            Content = new StringContent("{\"exc\":\"Frappe.PermissionError\"}", System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        var userRequest = new FrappeIntegrationUserRequest("integration@example.com", "Integration", "User");

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.CreateIntegrationUserAsync("https://example.frappe.cloud", userRequest));

        ex.Message.Should().Contain("API error");
        ex.StatusCode.Should().Be((int)HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateIntegrationUserAsync_WithMissingApiKeyInResponse_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var responseContent = new
        {
            data = new
            {
                email = "integration@example.com",
                api_key = (string?)null,
                api_secret = "api-secret-67890",
            },
        };

        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(JsonSerializer.Serialize(responseContent), System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        var userRequest = new FrappeIntegrationUserRequest("integration@example.com", "Integration", "User");

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.CreateIntegrationUserAsync("https://example.frappe.cloud", userRequest));

        ex.Message.Should().Contain("API key and secret");
    }

    [Fact]
    public async Task CreateIntegrationUserAsync_WithInvalidJsonResponse_ThrowsFrappeCloudException()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("invalid json", System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        var userRequest = new FrappeIntegrationUserRequest("integration@example.com", "Integration", "User");

        // Act & Assert
        var ex = await Assert.ThrowsAsync<FrappeCloudException>(
            async () => await client.CreateIntegrationUserAsync("https://example.frappe.cloud", userRequest));

        ex.Message.Should().Contain("Invalid JSON format");
    }

    [Fact]
    public async Task CreateIntegrationUserAsync_NormalizesUrlTrailingSlash()
    {
        // Arrange
        var mockHandler = new Mock<HttpMessageHandler>();
        var responseContent = new
        {
            data = new
            {
                email = "integration@example.com",
                api_key = "api-key-12345",
                api_secret = "api-secret-67890",
            },
        };

        var response = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent(JsonSerializer.Serialize(responseContent), System.Text.Encoding.UTF8, "application/json"),
        };

        mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(mockHandler.Object);
        var loggerMock = new Mock<ILogger<FrappeCloudClient>>();
        var client = new FrappeCloudClient(httpClient, loggerMock.Object);

        // Set credentials
        SetCredentials(client, TestApiKey, TestApiSecret);

        var userRequest = new FrappeIntegrationUserRequest("integration@example.com", "Integration", "User");

        // Act - pass URL with trailing slash
        var user = await client.CreateIntegrationUserAsync("https://example.frappe.cloud/", userRequest);

        // Assert
        user.Email.Should().Be("integration@example.com");
        
        // Verify the URL was normalized (no trailing slash)
        mockHandler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("https://example.frappe.cloud/api/resource/User")),
            ItExpr.IsAny<CancellationToken>());
    }
}
