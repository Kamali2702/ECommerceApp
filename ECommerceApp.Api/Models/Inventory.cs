namespace ECommerceApp.Api.Models;

public class Inventory
{
    public int ProductId { get; set; }
    public int AvailableStock { get; set; }
    public int ReorderLevel { get; set; } = 5;
    public DateTime LastUpdatedAt { get; set; }

    public Product? Product { get; set; }
}
