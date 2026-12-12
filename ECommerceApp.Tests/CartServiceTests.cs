using ECommerceApp.Api.Data;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Models;
using ECommerceApp.Api.Repositories;
using ECommerceApp.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ECommerceApp.Tests;

public class CartServiceTests
{
    private sealed record TestDatabase(
        SqliteConnection Connection,
        ECommerceDbContext Context,
        int UserId,
        int FirstProductId,
        int SecondProductId);

    private static async Task<TestDatabase> CreateDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ECommerceDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var user = new User
        {
            Email = "cart-test@example.com",
            NormalizedEmail = "CART-TEST@EXAMPLE.COM",
            PasswordHash = "test-password-hash",
            Role = "Customer",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var category = new Category
        {
            CategoryName = "Cart Test Category",
            Description = "Test category"
        };

        context.Users.Add(user);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var firstProduct = new Product
        {
            CategoryId = category.CategoryId,
            ProductName = "Test Laptop",
            Description = "Laptop for cart tests",
            Price = 100m,
            StockQuantity = 10,
            CreatedAt = DateTime.UtcNow
        };

        var secondProduct = new Product
        {
            CategoryId = category.CategoryId,
            ProductName = "Test Mouse",
            Description = "Mouse for cart tests",
            Price = 50m,
            StockQuantity = 5,
            CreatedAt = DateTime.UtcNow
        };

        context.Products.AddRange(firstProduct, secondProduct);
        await context.SaveChangesAsync();

        context.Inventories.AddRange(
            new Inventory
            {
                ProductId = firstProduct.ProductId,
                AvailableStock = 10,
                ReorderLevel = 5,
                LastUpdatedAt = DateTime.UtcNow
            },
            new Inventory
            {
                ProductId = secondProduct.ProductId,
                AvailableStock = 5,
                ReorderLevel = 5,
                LastUpdatedAt = DateTime.UtcNow
            });

        await context.SaveChangesAsync();

        return new TestDatabase(
            connection,
            context,
            user.UserId,
            firstProduct.ProductId,
            secondProduct.ProductId);
    }

    private static CartService CreateService(ECommerceDbContext context)
    {
        return new CartService(
            new CartRepository(context),
            NullLogger<CartService>.Instance);
    }

    [Fact]
    public async Task AddItemAsync_CalculatesCartTotalsCorrectly()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            await service.AddItemAsync(database.UserId, new AddCartItemRequest
            {
                ProductId = database.FirstProductId,
                Quantity = 2
            });

            var result = await service.AddItemAsync(database.UserId, new AddCartItemRequest
            {
                ProductId = database.SecondProductId,
                Quantity = 3
            });

            Assert.Equal(2, result.Items.Count);
            Assert.Equal(5, result.TotalItems);
            Assert.Equal(350m, result.TotalAmount);
            Assert.Equal(200m, result.Items.Single(i =>
                i.ProductId == database.FirstProductId).LineTotal);
            Assert.Equal(150m, result.Items.Single(i =>
                i.ProductId == database.SecondProductId).LineTotal);
        }
    }

    [Fact]
    public async Task AddItemAsync_IncreasesQuantityForDuplicateProduct()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            await service.AddItemAsync(database.UserId, new AddCartItemRequest
            {
                ProductId = database.FirstProductId,
                Quantity = 2
            });

            var result = await service.AddItemAsync(database.UserId, new AddCartItemRequest
            {
                ProductId = database.FirstProductId,
                Quantity = 3
            });

            var item = Assert.Single(result.Items);

            Assert.Equal(5, item.Quantity);
            Assert.Equal(500m, item.LineTotal);
        }
    }

    [Fact]
    public async Task AddItemAsync_RejectsQuantityAboveAvailableStock()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.AddItemAsync(database.UserId, new AddCartItemRequest
                {
                    ProductId = database.FirstProductId,
                    Quantity = 11
                }));
        }
    }

    [Fact]
    public async Task AddItemAsync_RejectsDuplicateQuantityAboveAvailableStock()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            await service.AddItemAsync(database.UserId, new AddCartItemRequest
            {
                ProductId = database.FirstProductId,
                Quantity = 7
            });

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.AddItemAsync(database.UserId, new AddCartItemRequest
                {
                    ProductId = database.FirstProductId,
                    Quantity = 4
                }));

            var cart = await service.GetCartAsync(database.UserId);
            Assert.Equal(7, Assert.Single(cart.Items).Quantity);
        }
    }

    [Fact]
    public async Task UpdateItemAsync_ChangesQuantityAndRecalculatesTotal()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var cart = await service.AddItemAsync(database.UserId, new AddCartItemRequest
            {
                ProductId = database.FirstProductId,
                Quantity = 2
            });

            var cartItemId = Assert.Single(cart.Items).CartItemId;

            var result = await service.UpdateItemAsync(
                database.UserId,
                cartItemId,
                new UpdateCartItemRequest { Quantity = 4 });

            Assert.Equal(4, result.TotalItems);
            Assert.Equal(400m, result.TotalAmount);
            Assert.Equal(4, Assert.Single(result.Items).Quantity);
        }
    }

    [Fact]
    public async Task RemoveItemAsync_RemovesItemAndUpdatesTotals()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var cart = await service.AddItemAsync(database.UserId, new AddCartItemRequest
            {
                ProductId = database.FirstProductId,
                Quantity = 2
            });

            var cartItemId = Assert.Single(cart.Items).CartItemId;

            var result = await service.RemoveItemAsync(database.UserId, cartItemId);

            Assert.Empty(result.Items);
            Assert.Equal(0, result.TotalItems);
            Assert.Equal(0m, result.TotalAmount);
        }
    }
}
