using Microsoft.Extensions.Logging;
using ECommerceApp.Api.Data;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Api.Services;

public class DashboardService : IDashboardService
{
    private readonly ECommerceDbContext _context;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(
        ECommerceDbContext context,
        ILogger<DashboardService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        CancellationToken cancellationToken = default)
    {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogDebug("Generating admin dashboard summary.");
var inventoryQuery = _context.Inventories
            .AsNoTracking()
            .Where(inventory => inventory.Product != null);

        var totalProducts = await _context.Products
            .CountAsync(cancellationToken);

        var totalStockUnits = await inventoryQuery
            .SumAsync(inventory => (int?)inventory.AvailableStock, cancellationToken)
            ?? 0;

        var lowStockProducts = await inventoryQuery
            .CountAsync(
                inventory => inventory.AvailableStock <= inventory.ReorderLevel,
                cancellationToken);

        var outOfStockProducts = await inventoryQuery
            .CountAsync(
                inventory => inventory.AvailableStock == 0,
                cancellationToken);

        var inventoryValues = await inventoryQuery
            .Select(inventory => new
            {
                Price = inventory.Product!.Price,
                inventory.AvailableStock
            })
            .ToListAsync(cancellationToken);

        var totalInventoryValue = inventoryValues
            .Sum(item => item.Price * item.AvailableStock);

        var productsByCategory = await _context.Products
            .AsNoTracking()
            .GroupBy(product => new
            {
                product.CategoryId,
                CategoryName = product.Category!.CategoryName
            })
            .Select(group => new CategoryProductCountDto
            {
                CategoryId = group.Key.CategoryId,
                CategoryName = group.Key.CategoryName,
                ProductCount = group.Count()
            })
            .OrderByDescending(item => item.ProductCount)
            .ThenBy(item => item.CategoryName)
            .ToListAsync(cancellationToken);

        var lowStockItems = await inventoryQuery
            .Where(inventory =>
                inventory.AvailableStock <= inventory.ReorderLevel)
            .OrderBy(inventory => inventory.AvailableStock)
            .ThenBy(inventory => inventory.Product!.ProductName)
            .Select(inventory => new LowStockProductDto
            {
                ProductId = inventory.ProductId,
                ProductName = inventory.Product!.ProductName,
                CategoryName = inventory.Product.Category!.CategoryName,
                AvailableStock = inventory.AvailableStock,
                ReorderLevel = inventory.ReorderLevel
            })
            .ToListAsync(cancellationToken);

        stopwatch.Stop();
        _logger.LogInformation("Dashboard summary generated in {ElapsedMilliseconds} ms. Products: {TotalProducts}, LowStock: {LowStockProducts}, OutOfStock: {OutOfStockProducts}.", stopwatch.ElapsedMilliseconds, totalProducts, lowStockProducts, outOfStockProducts);

        return new DashboardSummaryDto
        {
            TotalProducts = totalProducts,
            TotalStockUnits = totalStockUnits,
            LowStockProducts = lowStockProducts,
            OutOfStockProducts = outOfStockProducts,
            TotalInventoryValue = totalInventoryValue,
            ProductsByCategory = productsByCategory,
            LowStockItems = lowStockItems
        };
    }
}
