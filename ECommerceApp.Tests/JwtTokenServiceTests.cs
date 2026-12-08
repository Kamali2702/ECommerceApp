using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ECommerceApp.Api.Models;
using ECommerceApp.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace ECommerceApp.Tests;

public class JwtTokenServiceTests
{
    private const string Issuer = "ECommerceApp.Api";
    private const string Audience = "ECommerceApp.Client";

    private static readonly byte[] SigningKeyBytes =
        Enumerable.Range(1, 64).Select(value => (byte)value).ToArray();

    private static string SigningKey =>
        Convert.ToBase64String(SigningKeyBytes);

    private static IConfiguration CreateConfiguration(string signingKey)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = signingKey,
            ["Jwt:Issuer"] = Issuer,
            ["Jwt:Audience"] = Audience,
            ["Jwt:AccessTokenMinutes"] = "60"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    private static TokenValidationParameters CreateValidationParameters(string signingKey)
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Convert.FromBase64String(signingKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role
        };
    }

    [Fact]
    public void GenerateToken_CreatesValidSignedJwtWithExpectedClaims()
    {
        var service = new JwtTokenService(CreateConfiguration(SigningKey));

        var user = new User
        {
            UserId = 42,
            Email = "admin@example.com",
            Role = "Admin",
            IsActive = true
        };

        var result = service.GenerateToken(user);

        var handler = new JwtSecurityTokenHandler();

        var principal = handler.ValidateToken(
            result.Token,
            CreateValidationParameters(SigningKey),
            out var validatedToken);

        Assert.IsType<JwtSecurityToken>(validatedToken);
        Assert.Equal("42", principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal("admin@example.com", principal.FindFirst(ClaimTypes.Email)?.Value);
        Assert.True(principal.IsInRole("Admin"));

        Assert.True(result.ExpiresAtUtc > DateTime.UtcNow);
        Assert.True(result.ExpiresAtUtc <= DateTime.UtcNow.AddMinutes(60).AddSeconds(2));
    }

    [Fact]
    public void GenerateToken_IsRejectedWhenSigningKeyIsIncorrect()
    {
        var service = new JwtTokenService(CreateConfiguration(SigningKey));

        var user = new User
        {
            UserId = 10,
            Email = "customer@example.com",
            Role = "Customer",
            IsActive = true
        };

        var result = service.GenerateToken(user);

        var incorrectKey = Convert.ToBase64String(
            Enumerable.Range(65, 64).Select(value => (byte)value).ToArray());

        var handler = new JwtSecurityTokenHandler();

        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(
                result.Token,
                CreateValidationParameters(incorrectKey),
                out _));
    }
}
