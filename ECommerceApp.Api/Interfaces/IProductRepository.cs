using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Interfaces;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllWithCategoriesAsync(CancellationToken cancellationToken = default);
    Task<Product?> GetByIdWithCategoryAsync(int productId, CancellationToken cancellationToken = default);
    Task<Product?> GetTrackedByIdAsync(int productId, CancellationToken cancellationToken = default);
    Task<bool> CategoryExistsAsync(int categoryId, CancellationToken cancellationToken = default);
    Task<bool> HasOrderItemsAsync(int productId, CancellationToken cancellationToken = default);

    Task<PagedResponse<Product>> SearchAsync(
        ProductSearchRequest request,
        CancellationToken cancellationToken = default);

    Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default);
    Task UpdateAsync(Product product, CancellationToken cancellationToken = default);
    Task DeleteAsync(Product product, CancellationToken cancellationToken = default);
}
