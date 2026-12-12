using ECommerceApp.Api.Data;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Api.Services;

public class InventoryService : IInventoryService
{
    private readonly ECommerceDbContext _context;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        ECommerceDbContext context,
        ILogger<InventoryService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IReadOnlyList<InventoryDto>> GetAllInventoryAsync(
        CancellationToken cancellationToken = default)
    {
        var inventory = await _context.Inventories
            .AsNoTracking()
            .Include(item => item.Product)
                .ThenInclude(product => product!.Category)
            .OrderBy(item => item.Product!.ProductName)
            .Select(item => new InventoryDto
            {
                ProductId = item.ProductId,
                ProductName = item.Product!.ProductName,
                CategoryName = item.Product.Category!.CategoryName,
                Price = item.Product.Price,
                AvailableStock = item.AvailableStock,
                ReorderLevel = item.ReorderLevel,
                IsLowStock = item.AvailableStock <= item.ReorderLevel,
                LastUpdatedAt = item.LastUpdatedAt
            })
            .ToListAsync(cancellationToken);

        _logger.LogDebug(
            "Retrieved inventory records. RecordCount {RecordCount}",
            inventory.Count);

        return inventory;
    }

    public async Task<InventoryDto?> GetInventoryByProductIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        if (productId <= 0)
            throw new ArgumentException("Invalid product ID.", nameof(productId));

        var inventory = await _context.Inventories
            .AsNoTracking()
            .Where(item => item.ProductId == productId)
            .Select(item => new InventoryDto
            {
                ProductId = item.ProductId,
                ProductName = item.Product!.ProductName,
                CategoryName = item.Product.Category!.CategoryName,
                Price = item.Product.Price,
                AvailableStock = item.AvailableStock,
                ReorderLevel = item.ReorderLevel,
                IsLowStock = item.AvailableStock <= item.ReorderLevel,
                LastUpdatedAt = item.LastUpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        _logger.LogDebug(
            "Inventory lookup completed. ProductId {ProductId}, Found {Found}",
            productId,
            inventory is not null);

        return inventory;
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
            {
                _logger.LogWarning(
                    "Stock adjustment rejected because inventory was not found. ProductId {ProductId}",
                    productId);

                throw new KeyNotFoundException("Inventory was not found.");
            }

            var previousStock = inventory.AvailableStock;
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

            _logger.LogInformation(
                "Inventory stock adjusted. ProductId {ProductId}, AdjustmentType {AdjustmentType}, PreviousStock {PreviousStock}, NewStock {NewStock}, Reason {Reason}",
                productId,
                adjustmentType,
                previousStock,
                newStock,
                request.Reason.Trim());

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
