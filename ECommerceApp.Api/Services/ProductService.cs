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
            return null;

        var product = await _productRepository.GetByIdWithCategoryAsync(productId, cancellationToken);
        return product is null ? null : MapToDto(product);
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var trimmedName = dto.ProductName.Trim();

        if (string.IsNullOrWhiteSpace(trimmedName))
            throw new ArgumentException("Product name is required.");

        if (dto.Price <= 0)
            throw new ArgumentException("Price must be greater than zero.");

        if (dto.StockQuantity < 0)
            throw new ArgumentException("Stock quantity cannot be negative.");

        if (!await _productRepository.CategoryExistsAsync(dto.CategoryId, cancellationToken))
            throw new KeyNotFoundException($"Category with ID {dto.CategoryId} was not found.");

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

    public async Task<ProductDto?> UpdateProductAsync(
        int productId,
        UpdateProductDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (productId <= 0)
            return null;

        var product = await _productRepository.GetTrackedByIdAsync(productId, cancellationToken);

        if (product is null)
            return null;

        var trimmedName = dto.ProductName.Trim();

        if (string.IsNullOrWhiteSpace(trimmedName))
            throw new ArgumentException("Product name is required.");

        if (dto.Price <= 0)
            throw new ArgumentException("Price must be greater than zero.");

        if (dto.StockQuantity < 0)
            throw new ArgumentException("Stock quantity cannot be negative.");

        if (!await _productRepository.CategoryExistsAsync(dto.CategoryId, cancellationToken))
            throw new KeyNotFoundException($"Category with ID {dto.CategoryId} was not found.");

        product.CategoryId = dto.CategoryId;
        product.ProductName = trimmedName;
        product.Description = dto.Description.Trim();
        product.Price = dto.Price;
        product.StockQuantity = dto.StockQuantity;

        await _productRepository.UpdateAsync(product, cancellationToken);

        return await GetProductByIdAsync(productId, cancellationToken);
    }

    public async Task<bool> DeleteProductAsync(int productId, CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
            return false;

        var product = await _productRepository.GetTrackedByIdAsync(productId, cancellationToken);

        if (product is null)
            return false;

        if (await _productRepository.HasOrderItemsAsync(productId, cancellationToken))
            throw new InvalidOperationException("This product cannot be deleted because it is associated with order items.");

        await _productRepository.DeleteAsync(product, cancellationToken);
        return true;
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
