using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;
using ECommerceApp.Api.Services;

namespace ECommerceApp.Tests;

public class ProductServiceTests
{
    private sealed class FakeProductRepository : IProductRepository
    {
        private readonly List<Category> _categories = new()
        {
            new Category { CategoryId = 1, CategoryName = "Electronics" },
            new Category { CategoryId = 2, CategoryName = "Accessories" }
        };

        private readonly List<Product> _products = new()
        {
            new Product
            {
                ProductId = 1,
                CategoryId = 1,
                Category = new Category { CategoryId = 1, CategoryName = "Electronics" },
                ProductName = "Laptop",
                Description = "Development Laptop",
                Price = 55000.00m,
                StockQuantity = 10
            },
            new Product
            {
                ProductId = 2,
                CategoryId = 2,
                Category = new Category { CategoryId = 2, CategoryName = "Accessories" },
                ProductName = "Keyboard",
                Description = "Mechanical Keyboard",
                Price = 1500.00m,
                StockQuantity = 25
            }
        };

        public Task<IReadOnlyList<Product>> GetAllWithCategoriesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Product>>(_products);

        public Task<Product?> GetByIdWithCategoryAsync(int productId, CancellationToken cancellationToken = default)
            => Task.FromResult(_products.FirstOrDefault(p => p.ProductId == productId));

        public Task<Product?> GetTrackedByIdAsync(int productId, CancellationToken cancellationToken = default)
            => Task.FromResult(_products.FirstOrDefault(p => p.ProductId == productId));

        public Task<bool> CategoryExistsAsync(int categoryId, CancellationToken cancellationToken = default)
            => Task.FromResult(_categories.Any(c => c.CategoryId == categoryId));

        public Task<bool> HasOrderItemsAsync(int productId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default)
        {
            product.ProductId = _products.Count + 1;
            product.Category = _categories.First(c => c.CategoryId == product.CategoryId);
            _products.Add(product);
            return Task.FromResult(product);
        }

        public Task UpdateAsync(Product product, CancellationToken cancellationToken = default)
        {
            product.Category = _categories.First(c => c.CategoryId == product.CategoryId);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Product product, CancellationToken cancellationToken = default)
        {
            _products.Remove(product);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task GetAllProductsAsync_ReturnsMappedDtosWithCategoryNames()
    {
        var service = new ProductService(new FakeProductRepository());

        var result = await service.GetAllProductsAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal("Laptop", result[0].ProductName);
        Assert.Equal("Electronics", result[0].CategoryName);
        Assert.Equal(55000.00m, result[0].Price);
    }

    [Fact]
    public async Task GetProductByIdAsync_ReturnsNull_WhenIdIsInvalidOrMissing()
    {
        var service = new ProductService(new FakeProductRepository());

        Assert.Null(await service.GetProductByIdAsync(0));
        Assert.Null(await service.GetProductByIdAsync(999));
    }

    [Fact]
    public async Task CreateProductAsync_ThrowsKeyNotFound_WhenCategoryDoesNotExist()
    {
        var service = new ProductService(new FakeProductRepository());

        var dto = new CreateProductDto
        {
            CategoryId = 99,
            ProductName = "Monitor",
            Description = "4K Display",
            Price = 25000m,
            StockQuantity = 4
        };

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateProductAsync(dto));
    }

    [Fact]
    public async Task CreateProductAsync_TrimsAndCreatesProduct_WhenValid()
    {
        var service = new ProductService(new FakeProductRepository());

        var dto = new CreateProductDto
        {
            CategoryId = 1,
            ProductName = "  USB-C Dock  ",
            Description = "  Multi-port hub  ",
            Price = 3200m,
            StockQuantity = 15
        };

        var created = await service.CreateProductAsync(dto);

        Assert.Equal(3, created.ProductId);
        Assert.Equal("USB-C Dock", created.ProductName);
        Assert.Equal("Multi-port hub", created.Description);
        Assert.Equal("Electronics", created.CategoryName);
    }
}
