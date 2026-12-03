/*
 * A0.3 Verification: IForgeInternalHttpClient JWT Forwarding
 * 
 * Goal: Confirm that IForgeInternalHttpClient forwards the calling user's JWT
 * (not a service account or API key) to downstream calls within the same print.
 * 
 * This spike test cannot run without a live print, so it documents the test
 * approach and verification steps for manual or integration-test execution.
 */

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Spike;

/// <summary>
/// A0.3 Spike: Verify JWT forwarding in IForgeInternalHttpClient.
/// 
/// Approach:
/// 1. Create a test JWT with specific claims (userId, tenantId, roles)
/// 2. Call a downstream endpoint through IForgeInternalHttpClient
/// 3. Capture the JWT in the downstream request
/// 4. Verify the JWT matches the original caller's token (not a service account)
/// 5. Verify correlationId is propagated
/// 
/// Note: This test documents the approach. Full validation requires a running print.
/// </summary>
public sealed class A0_3_JwtForwardingTest
{
    private const string TestSecret = "this-is-a-test-secret-key-that-is-long-enough-for-hs256";
    private const string Issuer = "test-issuer";
    private const string Audience = "test-audience";

    [Fact]
    public void JwtCreation_ProducesValidToken_WithExpectedClaims()
    {
        // Arrange
        var userId = "user-123";
        var tenantId = "tenant-456";
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new("tenant_id", tenantId),
            new(ClaimTypes.Role, "user"),
        };

        // Act
        var token = CreateTestJwt(claims);

        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);

        // Verify token can be read
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(token,
            new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSecret)),
                ValidateIssuer = true,
                ValidIssuer = Issuer,
                ValidateAudience = true,
                ValidAudience = Audience,
                ValidateLifetime = false,
            },
            out SecurityToken validatedToken);

        Assert.NotNull(principal);
        var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier);
        Assert.Equal(userId, userIdClaim?.Value);
    }

    [Fact]
    public void JwtForwardingApproach_DocumentsVerificationSteps()
    {
        // This test documents the approach for A0.3 verification.
        // In a full integration test, we would:
        
        // 1. Create a print host with ChatModule and a test endpoint
        //    that echoes back the Authorization header
        
        // 2. Create a caller JWT with specific claims
        var callerJwt = CreateTestJwt(new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "user-alice"),
            new("tenant_id", "tenant-acme"),
            new(ClaimTypes.Role, "user"),
        });
        
        // 3. Create a correlationId
        var correlationId = Guid.NewGuid().ToString();
        
        // 4. Simulate a downstream call via IForgeInternalHttpClient
        // (In real test: resolve IForgeInternalHttpClient from DI, make call)
        
        // 5. Capture the Authorization header from the downstream request
        // Expected: Bearer {callerJwt}
        
        // 6. Verify it matches the original caller's token
        // Not a service account or API key
        
        // 7. Verify correlationId is included in X-Correlation-ID header
        
        // This documents the verification approach for manual or integration testing
        Assert.True(true, "A0.3 JWT forwarding verification approach documented");
    }

    private static string CreateTestJwt(IEnumerable<Claim> claims)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSecret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);

        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(token);
    }
}
