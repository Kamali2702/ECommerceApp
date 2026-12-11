using ECommerceApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(ECommerceDbContext context)
    {
        if (await context.Categories.AnyAsync())
        {
            return;
        }

        var electronics = new Category
        {
            CategoryName = "Electronics",
            Description = "Computers, peripherals, and developer hardware"
        };

        var accessories = new Category
        {
            CategoryName = "Accessories",
            Description = "Everyday desk and workspace accessories"
        };

        await context.Categories.AddRangeAsync(electronics, accessories);
        await context.SaveChangesAsync();

        var products = new List<Product>
        {
            new()
            {
                CategoryId = electronics.CategoryId,
                ProductName = "Laptop",
                Description = "Development Laptop",
                Price = 55000.00m,
                StockQuantity = 12,
                Inventory = new Inventory
                {
                    AvailableStock = 12,
                    ReorderLevel = 5,
                    LastUpdatedAt = DateTime.UtcNow
                }
            },
            new()
            {
                CategoryId = accessories.CategoryId,
                ProductName = "Keyboard",
                Description = "Mechanical Keyboard",
                Price = 1500.00m,
                StockQuantity = 35,
                Inventory = new Inventory
                {
                    AvailableStock = 35,
                    ReorderLevel = 5,
                    LastUpdatedAt = DateTime.UtcNow
                }
            },
            new()
            {
                CategoryId = accessories.CategoryId,
                ProductName = "Wireless Mouse",
                Description = "Ergonomic Wireless Mouse",
                Price = 950.00m,
                StockQuantity = 40,
                Inventory = new Inventory
                {
                    AvailableStock = 40,
                    ReorderLevel = 5,
                    LastUpdatedAt = DateTime.UtcNow
                }
            },
            new()
            {
                CategoryId = electronics.CategoryId,
                ProductName = "27-inch Monitor",
                Description = "4K IPS Developer Display",
                Price = 24500.00m,
                StockQuantity = 8,
                Inventory = new Inventory
                {
                    AvailableStock = 8,
                    ReorderLevel = 5,
                    LastUpdatedAt = DateTime.UtcNow
                }
            }
        };

        await context.Products.AddRangeAsync(products);

        var sampleCustomer = new Customer
        {
            Name = "Demo Customer",
            Email = "demo.customer@ecommerceapp.local",
            Phone = "9876543210"
        };
        await context.Customers.AddAsync(sampleCustomer);
        await context.SaveChangesAsync();
    }
}
