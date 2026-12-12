using ECommerceApp.Api.Data;
using ECommerceApp.Api.Models;
using ECommerceApp.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Tests;

public class DashboardServiceTests
{
    private sealed record TestDatabase(
        SqliteConnection Connection,
        ECommerceDbContext Context);

    private static async Task<TestDatabase> CreateDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ECommerceDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var electronics = new Category
        {
            CategoryName = "Electronics",
            Description = "Electronic products"
        };

        var accessories = new Category
        {
            CategoryName = "Accessories",
            Description = "Computer accessories"
        };

        context.Categories.AddRange(electronics, accessories);
        await context.SaveChangesAsync();

        var laptop = new Product
        {
            CategoryId = electronics.CategoryId,
            ProductName = "Laptop",
            Description = "Test laptop",
            Price = 100m,
            StockQuantity = 10,
            CreatedAt = DateTime.UtcNow
        };

        var keyboard = new Product
        {
            CategoryId = electronics.CategoryId,
            ProductName = "Keyboard",
            Description = "Test keyboard",
            Price = 200m,
            StockQuantity = 3,
            CreatedAt = DateTime.UtcNow
        };

        var mouse = new Product
        {
            CategoryId = accessories.CategoryId,
            ProductName = "Mouse",
            Description = "Test mouse",
            Price = 50m,
            StockQuantity = 0,
            CreatedAt = DateTime.UtcNow
        };

        context.Products.AddRange(laptop, keyboard, mouse);
        await context.SaveChangesAsync();

        context.Inventories.AddRange(
            new Inventory
            {
                ProductId = laptop.ProductId,
                AvailableStock = 10,
                ReorderLevel = 5,
                LastUpdatedAt = DateTime.UtcNow
            },
            new Inventory
            {
                ProductId = keyboard.ProductId,
                AvailableStock = 3,
                ReorderLevel = 5,
                LastUpdatedAt = DateTime.UtcNow
            },
            new Inventory
            {
                ProductId = mouse.ProductId,
                AvailableStock = 0,
                ReorderLevel = 5,
                LastUpdatedAt = DateTime.UtcNow
            });

        await context.SaveChangesAsync();

        return new TestDatabase(connection, context);
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsCorrectDashboardMetrics()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = new DashboardService(database.Context, Microsoft.Extensions.Logging.Abstractions.NullLogger<DashboardService>.Instance);

            var result = await service.GetSummaryAsync();

            Assert.Equal(3, result.TotalProducts);
            Assert.Equal(13, result.TotalStockUnits);
            Assert.Equal(2, result.LowStockProducts);
            Assert.Equal(1, result.OutOfStockProducts);
            Assert.Equal(1600m, result.TotalInventoryValue);
        }
    }

    [Fact]
    public async Task GetSummaryAsync_GroupsProductsByCategory()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = new DashboardService(database.Context, Microsoft.Extensions.Logging.Abstractions.NullLogger<DashboardService>.Instance);

            var result = await service.GetSummaryAsync();

            Assert.Equal(2, result.ProductsByCategory.Count);

            Assert.Equal(
                ("Electronics", 2),
                (result.ProductsByCategory[0].CategoryName,
                 result.ProductsByCategory[0].ProductCount));

            Assert.Equal(
                ("Accessories", 1),
                (result.ProductsByCategory[1].CategoryName,
                 result.ProductsByCategory[1].ProductCount));
        }
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsLowStockProducts()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = new DashboardService(database.Context, Microsoft.Extensions.Logging.Abstractions.NullLogger<DashboardService>.Instance);

            var result = await service.GetSummaryAsync();

            Assert.Equal(2, result.LowStockItems.Count);

            Assert.Contains(result.LowStockItems, item =>
                item.ProductName == "Keyboard" &&
                item.AvailableStock == 3 &&
                item.ReorderLevel == 5);

            Assert.Contains(result.LowStockItems, item =>
                item.ProductName == "Mouse" &&
                item.AvailableStock == 0 &&
                item.ReorderLevel == 5);
        }
    }
}
