using System.ComponentModel.DataAnnotations;

namespace ECommerceApp.Api.DTOs;

public class UpdateProductDto
{
    [Range(1, int.MaxValue, ErrorMessage = "CategoryId must be positive.")]
    public int CategoryId { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 1)]
    public string ProductName { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "9999999999999999")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }
}
