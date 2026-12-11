namespace ECommerceApp.Api.DTOs;

public class CategoryProductCountDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int ProductCount { get; set; }
}
