using ECommerceApp.Api.Data;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Api.Services;

public class InventoryService : IInventoryService
{
    private readonly ECommerceDbContext _context;

    public InventoryService(ECommerceDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<InventoryDto>> GetAllInventoryAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.Inventories
            .AsNoTracking()
            .Include(inventory => inventory.Product)
                .ThenInclude(product => product!.Category)
            .OrderBy(inventory => inventory.Product!.ProductName)
            .Select(inventory => new InventoryDto
            {
                ProductId = inventory.ProductId,
                ProductName = inventory.Product!.ProductName,
                CategoryName = inventory.Product.Category!.CategoryName,
                Price = inventory.Product.Price,
                AvailableStock = inventory.AvailableStock,
                ReorderLevel = inventory.ReorderLevel,
                IsLowStock = inventory.AvailableStock <= inventory.ReorderLevel,
                LastUpdatedAt = inventory.LastUpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<InventoryDto?> GetInventoryByProductIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
            throw new ArgumentException("Invalid product ID.", nameof(productId));

        return await _context.Inventories
            .AsNoTracking()
            .Where(inventory => inventory.ProductId == productId)
            .Select(inventory => new InventoryDto
            {
                ProductId = inventory.ProductId,
                ProductName = inventory.Product!.ProductName,
                CategoryName = inventory.Product.Category!.CategoryName,
                Price = inventory.Product.Price,
                AvailableStock = inventory.AvailableStock,
                ReorderLevel = inventory.ReorderLevel,
                IsLowStock = inventory.AvailableStock <= inventory.ReorderLevel,
                LastUpdatedAt = inventory.LastUpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<InventoryDto> AdjustStockAsync(
        int productId,
        AdjustStockRequest request,
        CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
            throw new ArgumentException("Invalid product ID.", nameof(productId));

        ArgumentNullException.ThrowIfNull(request);

        var adjustmentType = request.AdjustmentType?.Trim();

        if (adjustmentType is not ("Increase" or "Decrease"))
            throw new ArgumentException(
                "Adjustment type must be Increase or Decrease.");

        if (request.Quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.");

        if (string.IsNullOrWhiteSpace(request.Reason) ||
            request.Reason.Trim().Length < 3 ||
            request.Reason.Length > 250)
        {
            throw new ArgumentException(
                "Reason must contain between 3 and 250 characters.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var inventory = await _context.Inventories
                .Include(item => item.Product)
                .FirstOrDefaultAsync(
                    item => item.ProductId == productId,
                    cancellationToken);

            if (inventory is null || inventory.Product is null)
                throw new KeyNotFoundException("Inventory was not found.");

            int newStock;

            if (adjustmentType == "Increase")
            {
                if (inventory.AvailableStock > int.MaxValue - request.Quantity)
                    throw new InvalidOperationException("Stock quantity exceeds the supported limit.");

                newStock = inventory.AvailableStock + request.Quantity;
            }
            else
            {
                if (request.Quantity > inventory.AvailableStock)
                    throw new InvalidOperationException(
                        "Stock adjustment cannot reduce inventory below zero.");

                newStock = inventory.AvailableStock - request.Quantity;
            }

            inventory.AvailableStock = newStock;
            inventory.LastUpdatedAt = DateTime.UtcNow;
            inventory.Product.StockQuantity = newStock;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return (await GetInventoryByProductIdAsync(
                productId, cancellationToken))!;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
