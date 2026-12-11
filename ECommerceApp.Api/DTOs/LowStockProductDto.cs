namespace ECommerceApp.Api.DTOs;

public class LowStockProductDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int AvailableStock { get; set; }
    public int ReorderLevel { get; set; }
}
