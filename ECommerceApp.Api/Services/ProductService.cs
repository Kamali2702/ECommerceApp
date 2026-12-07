using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllProductsAsync(CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.GetAllWithCategoriesAsync(cancellationToken);
        return products.Select(MapToDto).ToList();
    }

    public async Task<ProductDto?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
        {
            return null;
        }

        var product = await _productRepository.GetByIdWithCategoryAsync(productId, cancellationToken);
        return product is null ? null : MapToDto(product);
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var trimmedName = dto.ProductName.Trim();
        if (string.IsNullOrWhiteSpace(trimmedName))
        {
            throw new ArgumentException("Product name is required.", nameof(dto));
        }

        if (dto.Price <= 0)
        {
            throw new ArgumentException("Price must be greater than zero.", nameof(dto));
        }

        if (dto.StockQuantity < 0)
        {
            throw new ArgumentException("Stock quantity cannot be negative.", nameof(dto));
        }

        var categoryExists = await _productRepository.CategoryExistsAsync(dto.CategoryId, cancellationToken);
        if (!categoryExists)
        {
            throw new KeyNotFoundException($"Category with ID {dto.CategoryId} was not found.");
        }

        var product = new Product
        {
            CategoryId = dto.CategoryId,
            ProductName = trimmedName,
            Description = dto.Description.Trim(),
            Price = dto.Price,
            StockQuantity = dto.StockQuantity
        };

        var created = await _productRepository.AddAsync(product, cancellationToken);
        return MapToDto(created);
    }

    private static ProductDto MapToDto(Product product) => new()
    {
        ProductId = product.ProductId,
        CategoryId = product.CategoryId,
        CategoryName = product.Category?.CategoryName ?? string.Empty,
        ProductName = product.ProductName,
        Description = product.Description,
        Price = product.Price,
        StockQuantity = product.StockQuantity,
        CreatedAt = product.CreatedAt
    };
}
