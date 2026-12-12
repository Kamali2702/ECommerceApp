using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace ECommerceApp.Tests.Integration;

public sealed class ApiIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCurrentUser_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/auth/me");

        Assert.Equal(
            System.Net.HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetCart_WithAdminToken_ReturnsForbidden()
    {
        var token = CreateToken("Admin", "1");

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", token);

        var response = await _client.GetAsync("/api/cart");

        Assert.Equal(
            System.Net.HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Cors_PreflightFromAngularOrigin_AllowsRequest()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Options, "/api/auth/me");

        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add(
            "Access-Control-Request-Method", "GET");
        request.Headers.Add(
            "Access-Control-Request-Headers", "authorization");

        var response = await _client.SendAsync(request);

        Assert.Equal(
            "http://localhost:4200",
            response.Headers
                .GetValues("Access-Control-Allow-Origin")
                .Single());
    }

    [Fact]
    public async Task Cors_PreflightFromUnapprovedOrigin_DoesNotAllowOrigin()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Options, "/api/auth/me");

        request.Headers.Add("Origin", "https://unapproved.example");
        request.Headers.Add(
            "Access-Control-Request-Method", "GET");

        var response = await _client.SendAsync(request);

        Assert.False(
            response.Headers.Contains(
                "Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task UnhandledException_ReturnsSafeProblemDetails()
    {
        var response = await _client.GetAsync(
            "/api/test-exceptions/throw");

        Assert.Equal(
            System.Net.HttpStatusCode.InternalServerError,
            response.StatusCode);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var responseBody = await response.Content.ReadAsStringAsync();

        Assert.DoesNotContain(
            "Sensitive internal exception detail",
            responseBody);

        using var document = JsonDocument.Parse(responseBody);

        var root = document.RootElement;

        Assert.Equal(
            500,
            root.GetProperty("status").GetInt32());

        Assert.Equal(
            "An unexpected error occurred.",
            root.GetProperty("title").GetString());

        Assert.True(root.TryGetProperty("traceId", out _));
    }

    private static string CreateToken(string role, string userId)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Email, "integration-test@example.com"),
            new Claim(ClaimTypes.Role, role)
        };

        var key = new SymmetricSecurityKey(
            Convert.FromBase64String(CustomWebApplicationFactory.JwtKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: CustomWebApplicationFactory.JwtIssuer,
            audience: CustomWebApplicationFactory.JwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

