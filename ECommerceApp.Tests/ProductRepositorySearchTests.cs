using ECommerceApp.Api.Data;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Repositories;
using ECommerceApp.Api.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Tests;

public class ProductRepositorySearchTests
{
    private static async Task SeedProductsAsync(ECommerceDbContext context)
    {
        var electronics = new Category
        {
            CategoryName = "Electronics",
            Description = "Electronic devices"
        };

        var accessories = new Category
        {
            CategoryName = "Accessories",
            Description = "Computer accessories"
        };

        context.Categories.AddRange(electronics, accessories);
        await context.SaveChangesAsync();

        var products = new[]
        {
            new Product
            {
                CategoryId = electronics.CategoryId,
                ProductName = "Laptop",
                Description = "Development laptop",
                Price = 55000m,
                StockQuantity = 10,
                CreatedAt = new DateTime(2026, 12, 1)
            },
            new Product
            {
                CategoryId = electronics.CategoryId,
                ProductName = "Monitor",
                Description = "27 inch display",
                Price = 24500m,
                StockQuantity = 8,
                CreatedAt = new DateTime(2026, 12, 5)
            },
            new Product
            {
                CategoryId = accessories.CategoryId,
                ProductName = "Keyboard",
                Description = "Mechanical keyboard",
                Price = 1500m,
                StockQuantity = 25,
                CreatedAt = new DateTime(2026, 12, 3)
            },
            new Product
            {
                CategoryId = accessories.CategoryId,
                ProductName = "Wireless Mouse",
                Description = "Wireless optical mouse",
                Price = 950m,
                StockQuantity = 40,
                CreatedAt = new DateTime(2026, 12, 8)
            }
        };

        context.Products.AddRange(products);
        await context.SaveChangesAsync();
    }

    private static async Task<(SqliteConnection Connection, ECommerceDbContext Context)>
        CreateDatabaseAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ECommerceDbContext(options);

        await context.Database.EnsureCreatedAsync();
        await SeedProductsAsync(context);

        return (connection, context);
    }

    [Fact]
    public async Task SearchAsync_FiltersByProductNameDescriptionAndCategory()
    {
        var (connection, context) = await CreateDatabaseAsync();

        await using (connection)
        await using (context)
        {
            var repository = new ProductRepository(context);

            var result = await repository.SearchAsync(new ProductSearchRequest
            {
                SearchTerm = "wireless",
                PageNumber = 1,
                PageSize = 10,
                SortBy = "name",
                SortDirection = "asc"
            });

            Assert.Single(result.Items);
            Assert.Equal("Wireless Mouse", result.Items[0].ProductName);
            Assert.Equal("Accessories", result.Items[0].Category!.CategoryName);
            Assert.Equal(1, result.TotalCount);
        }
    }

    [Fact]
    public async Task SearchAsync_FiltersByCategoryAndPriceRange()
    {
        var (connection, context) = await CreateDatabaseAsync();

        await using (connection)
        await using (context)
        {
            var repository = new ProductRepository(context);

            var result = await repository.SearchAsync(new ProductSearchRequest
            {
                CategoryId = 1,
                MinPrice = 1000m,
                MaxPrice = 60000m,
                PageNumber = 1,
                PageSize = 10,
                SortBy = "price",
                SortDirection = "asc"
            });

            Assert.Equal(2, result.TotalCount);
            Assert.Equal(
                new[] { "Monitor", "Laptop" },
                result.Items.Select(p => p.ProductName).ToArray());
        }
    }

    [Fact]
    public async Task SearchAsync_SortsAndPaginatesResults()
    {
        var (connection, context) = await CreateDatabaseAsync();

        await using (connection)
        await using (context)
        {
            var repository = new ProductRepository(context);

            var result = await repository.SearchAsync(new ProductSearchRequest
            {
                PageNumber = 2,
                PageSize = 2,
                SortBy = "price",
                SortDirection = "asc"
            });

            Assert.Equal(4, result.TotalCount);
            Assert.Equal(2, result.PageNumber);
            Assert.Equal(2, result.PageSize);
            Assert.Equal(2, result.Items.Count);
            Assert.Equal(
                new[] { "Monitor", "Laptop" },
                result.Items.Select(p => p.ProductName).ToArray());
        }
    }

    [Fact]
    public async Task SearchAsync_SortsNewestProductsFirst()
    {
        var (connection, context) = await CreateDatabaseAsync();

        await using (connection)
        await using (context)
        {
            var repository = new ProductRepository(context);

            var result = await repository.SearchAsync(new ProductSearchRequest
            {
                PageNumber = 1,
                PageSize = 10,
                SortBy = "newest",
                SortDirection = "desc"
            });

            Assert.Equal("Wireless Mouse", result.Items[0].ProductName);
            Assert.Equal("Monitor", result.Items[1].ProductName);
        }
    }
}

