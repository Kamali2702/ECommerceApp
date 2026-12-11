USE ECommerceDB;
GO

-- User records
SELECT
    UserId,
    Email,
    NormalizedEmail,
    Role,
    IsActive,
    CustomerId,
    CreatedAt
FROM dbo.Users
ORDER BY UserId;
GO

-- Product stock compared with inventory stock
SELECT
    p.ProductId,
    p.ProductName,
    p.StockQuantity,
    i.AvailableStock,
    i.ReorderLevel,
    i.LastUpdatedAt
FROM dbo.Products p
LEFT JOIN dbo.Inventories i
    ON p.ProductId = i.ProductId
ORDER BY p.ProductId;
GO

-- Inventory summary
SELECT
    COUNT(*) AS TotalProducts,
    SUM(AvailableStock) AS TotalStockUnits,
    SUM(CASE WHEN AvailableStock = 0 THEN 1 ELSE 0 END) AS OutOfStockProducts,
    SUM(CASE WHEN AvailableStock <= ReorderLevel THEN 1 ELSE 0 END) AS LowStockProducts
FROM dbo.Inventories;
GO

-- Products grouped by category
SELECT
    c.CategoryName,
    COUNT(p.ProductId) AS ProductCount
FROM dbo.Categories c
LEFT JOIN dbo.Products p
    ON c.CategoryId = p.CategoryId
GROUP BY c.CategoryName
ORDER BY c.CategoryName;
GO
