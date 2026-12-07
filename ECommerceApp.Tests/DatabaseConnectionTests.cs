using ECommerceApp.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Tests;

public class DatabaseConnectionTests
{
    private const string SqlServerConnectionString =
        "Server=.\\SQLEXPRESS;Database=ECommerceDB;Trusted_Connection=True;TrustServerCertificate=True;";

    [Fact]
    [Trait("Category", "Integration")]
    public async Task SqlServer_CanConnect_To_ECommerceDB()
    {
        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseSqlServer(SqlServerConnectionString)
            .Options;

        await using var context = new ECommerceDbContext(options);

        var canConnect = await context.Database.CanConnectAsync();
        Assert.True(canConnect, "Expected SQL Server Express (ECommerceDB) to be reachable.");
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task SqlServer_HasAllExpectedTables()
    {
        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseSqlServer(SqlServerConnectionString)
            .Options;

        await using var context = new ECommerceDbContext(options);

        var tableCount = await context.Database
            .SqlQueryRaw<int>(
                "SELECT COUNT(*) AS [Value] FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME IN ('Customers', 'Categories', 'Products', 'Orders', 'OrderItems')")
            .SingleAsync();

        Assert.Equal(5, tableCount);
    }
}
