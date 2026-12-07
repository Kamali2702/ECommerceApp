using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Interfaces;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default);
}
