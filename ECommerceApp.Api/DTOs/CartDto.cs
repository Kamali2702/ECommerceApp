namespace ECommerceApp.Api.DTOs;

public class CartDto
{
    public int CartId { get; set; }
    public IReadOnlyList<CartItemDto> Items { get; set; } = [];
    public int TotalItems { get; set; }
    public decimal TotalAmount { get; set; }
}
