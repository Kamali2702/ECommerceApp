using ECommerceApp.Api.Data;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Models;
using ECommerceApp.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ECommerceApp.Tests;

public class InventoryServiceTests
{
    private sealed record TestDatabase(
        SqliteConnection Connection,
        ECommerceDbContext Context,
        int ProductId);

    private static async Task<TestDatabase> CreateDatabaseAsync(
        int stock = 10,
        int reorderLevel = 5)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ECommerceDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var category = new Category
        {
            CategoryName = "Inventory Test Category",
            Description = "Category for inventory tests"
        };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            CategoryId = category.CategoryId,
            ProductName = "Inventory Test Laptop",
            Description = "Laptop for inventory tests",
            Price = 50000m,
            StockQuantity = stock,
            CreatedAt = DateTime.UtcNow
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        context.Inventories.Add(new Inventory
        {
            ProductId = product.ProductId,
            AvailableStock = stock,
            ReorderLevel = reorderLevel,
            LastUpdatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();

        return new TestDatabase(connection, context, product.ProductId);
    }

    private static InventoryService CreateService(ECommerceDbContext context)
    {
        return new InventoryService(context, NullLogger<InventoryService>.Instance);
    }

    [Fact]
    public async Task GetAllInventoryAsync_ReturnsInventoryRecords()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var result = await service.GetAllInventoryAsync();

            var inventory = Assert.Single(result);

            Assert.Equal(database.ProductId, inventory.ProductId);
            Assert.Equal("Inventory Test Laptop", inventory.ProductName);
            Assert.Equal("Inventory Test Category", inventory.CategoryName);
            Assert.Equal(50000m, inventory.Price);
            Assert.Equal(10, inventory.AvailableStock);
            Assert.Equal(5, inventory.ReorderLevel);
            Assert.False(inventory.IsLowStock);
        }
    }

    [Fact]
    public async Task GetAllInventoryAsync_MarksLowStockCorrectly()
    {
        var database = await CreateDatabaseAsync(stock: 5, reorderLevel: 5);

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var result = await service.GetAllInventoryAsync();

            Assert.True(Assert.Single(result).IsLowStock);
        }
    }

    [Fact]
    public async Task GetInventoryByProductIdAsync_ReturnsInventory()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var result = await service.GetInventoryByProductIdAsync(
                database.ProductId);

            Assert.NotNull(result);
            Assert.Equal(10, result.AvailableStock);
        }
    }

    [Fact]
    public async Task GetInventoryByProductIdAsync_ReturnsNullForMissingProduct()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var result = await service.GetInventoryByProductIdAsync(999);

            Assert.Null(result);
        }
    }

    [Fact]
    public async Task AdjustStockAsync_IncreasesStockAndSynchronizesProduct()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var result = await service.AdjustStockAsync(
                database.ProductId,
                new AdjustStockRequest
                {
                    AdjustmentType = "Increase",
                    Quantity = 5,
                    Reason = "New stock received"
                });

            Assert.Equal(15, result.AvailableStock);

            var inventory = await database.Context.Inventories
                .SingleAsync();

            var product = await database.Context.Products
                .FindAsync(database.ProductId);

            Assert.Equal(15, inventory.AvailableStock);
            Assert.Equal(15, product!.StockQuantity);
            Assert.True(inventory.LastUpdatedAt > DateTime.MinValue);
        }
    }

    [Fact]
    public async Task AdjustStockAsync_DecreasesStockAndSynchronizesProduct()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var result = await service.AdjustStockAsync(
                database.ProductId,
                new AdjustStockRequest
                {
                    AdjustmentType = "Decrease",
                    Quantity = 3,
                    Reason = "Damaged stock"
                });

            Assert.Equal(7, result.AvailableStock);

            var product = await database.Context.Products
                .FindAsync(database.ProductId);

            Assert.Equal(7, product!.StockQuantity);
        }
    }

    [Fact]
    public async Task AdjustStockAsync_RejectsStockBelowZero()
    {
        var database = await CreateDatabaseAsync(stock: 5);

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.AdjustStockAsync(
                    database.ProductId,
                    new AdjustStockRequest
                    {
                        AdjustmentType = "Decrease",
                        Quantity = 6,
                        Reason = "Incorrect stock entry"
                    }));

            var inventory = await database.Context.Inventories
                .SingleAsync();

            Assert.Equal(5, inventory.AvailableStock);
        }
    }

    [Fact]
    public async Task AdjustStockAsync_RejectsInvalidAdjustmentType()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.AdjustStockAsync(
                    database.ProductId,
                    new AdjustStockRequest
                    {
                        AdjustmentType = "Invalid",
                        Quantity = 2,
                        Reason = "Test adjustment"
                    }));
        }
    }

    [Fact]
    public async Task AdjustStockAsync_RejectsZeroQuantity()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.AdjustStockAsync(
                    database.ProductId,
                    new AdjustStockRequest
                    {
                        AdjustmentType = "Increase",
                        Quantity = 0,
                        Reason = "Test adjustment"
                    }));
        }
    }
}
