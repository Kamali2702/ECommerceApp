using ECommerceApp.Api.DTOs;

namespace ECommerceApp.Api.Interfaces;

public interface IInventoryService
{
    Task<IReadOnlyList<InventoryDto>> GetAllInventoryAsync(
        CancellationToken cancellationToken = default);

    Task<InventoryDto?> GetInventoryByProductIdAsync(
        int productId,
        CancellationToken cancellationToken = default);

    Task<InventoryDto> AdjustStockAsync(
        int productId,
        AdjustStockRequest request,
        CancellationToken cancellationToken = default);
}
