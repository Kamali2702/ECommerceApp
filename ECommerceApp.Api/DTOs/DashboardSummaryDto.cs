namespace ECommerceApp.Api.DTOs;

public class DashboardSummaryDto
{
    public int TotalProducts { get; set; }
    public int TotalStockUnits { get; set; }
    public int LowStockProducts { get; set; }
    public int OutOfStockProducts { get; set; }
    public decimal TotalInventoryValue { get; set; }

    public List<CategoryProductCountDto> ProductsByCategory { get; set; } = [];
    public List<LowStockProductDto> LowStockItems { get; set; } = [];
}
