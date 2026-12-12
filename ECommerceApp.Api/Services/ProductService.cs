using Microsoft.Extensions.Logging;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IProductRepository productRepository,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllProductsAsync(CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.GetAllWithCategoriesAsync(cancellationToken);
        _logger.LogDebug("Retrieved {ProductCount} products.", products.Count);
        return products.Select(MapToDto).ToList();
    }

    public async Task<PagedResponse<ProductDto>> SearchProductsAsync(
        ProductSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.PageNumber < 1)
            throw new ArgumentException("Page number must be at least 1.");

        if (request.PageSize < 1 || request.PageSize > 50)
            throw new ArgumentException("Page size must be between 1 and 50.");

        if (request.CategoryId.HasValue && request.CategoryId.Value <= 0)
            throw new ArgumentException("Category ID must be greater than zero.");

        if (request.MinPrice.HasValue && request.MinPrice.Value < 0)
            throw new ArgumentException("Minimum price cannot be negative.");

        if (request.MaxPrice.HasValue && request.MaxPrice.Value < 0)
            throw new ArgumentException("Maximum price cannot be negative.");

        if (request.MinPrice.HasValue &&
            request.MaxPrice.HasValue &&
            request.MinPrice.Value > request.MaxPrice.Value)
            throw new ArgumentException("Minimum price cannot exceed maximum price.");

        var sortBy = (request.SortBy ?? "name").Trim().ToLowerInvariant();
        var sortDirection = (request.SortDirection ?? "asc").Trim().ToLowerInvariant();

        if (sortBy is not ("name" or "price" or "newest"))
            throw new ArgumentException("Sort by must be name, price, or newest.");

        if (sortDirection is not ("asc" or "desc"))
            throw new ArgumentException("Sort direction must be asc or desc.");

        request.SortBy = sortBy;
        request.SortDirection = sortDirection;

        _logger.LogDebug("Searching products. Page: {PageNumber}, PageSize: {PageSize}, CategoryId: {CategoryId}.", request.PageNumber, request.PageSize, request.CategoryId);
        var result = await _productRepository.SearchAsync(request, cancellationToken);

        return new PagedResponse<ProductDto>
        {
            Items = result.Items.Select(MapToDto).ToList(),
            TotalCount = result.TotalCount,
            PageNumber = result.PageNumber,
            PageSize = result.PageSize
        };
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
            StockQuantity = dto.StockQuantity,
            Inventory = new Inventory
            {
                AvailableStock = dto.StockQuantity,
                ReorderLevel = 5,
                LastUpdatedAt = DateTime.UtcNow
            }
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
        if (product.Inventory is not null)
        {
            product.Inventory.AvailableStock = dto.StockQuantity;
            product.Inventory.LastUpdatedAt = DateTime.UtcNow;
        }

        await _productRepository.UpdateAsync(product, cancellationToken);
        _logger.LogInformation("Product {ProductId} updated.", productId);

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
        StockQuantity = product.Inventory?.AvailableStock ?? product.StockQuantity,
        CreatedAt = product.CreatedAt
    };
}
