using ECommerceApp.Api.DTOs;

namespace ECommerceApp.Api.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default);
}
