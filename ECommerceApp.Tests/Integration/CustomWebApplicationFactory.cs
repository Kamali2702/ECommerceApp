using ECommerceApp.Tests.Integration.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerceApp.Tests.Integration;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string JwtIssuer = "ECommerceApp.IntegrationTests";
    public const string JwtAudience = "ECommerceApp.IntegrationTests.Client";

    public const string JwtKey =
        "SW50ZWdyYXRpb25UZXN0U2lnbmluZ0tleS0zMkJ5dGVzIQ==";

    static CustomWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable(
            "ASPNETCORE_ENVIRONMENT", "Testing");

        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            "Server=localhost;Database=ECommerceApp_IntegrationTests;User Id=test;Password=IntegrationTestOnly123!;TrustServerCertificate=True;");

        Environment.SetEnvironmentVariable("Jwt__Key", JwtKey);
        Environment.SetEnvironmentVariable("Jwt__Issuer", JwtIssuer);
        Environment.SetEnvironmentVariable("Jwt__Audience", JwtAudience);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services
                .AddControllers()
                .AddApplicationPart(typeof(TestExceptionController).Assembly);
        });
    }
}

