using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Interfaces;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllWithCategoriesAsync(CancellationToken cancellationToken = default);
    Task<Product?> GetByIdWithCategoryAsync(int productId, CancellationToken cancellationToken = default);
    Task<bool> CategoryExistsAsync(int categoryId, CancellationToken cancellationToken = default);
    Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default);
}
