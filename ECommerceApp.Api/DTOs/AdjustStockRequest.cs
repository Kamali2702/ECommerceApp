using System.ComponentModel.DataAnnotations;

namespace ECommerceApp.Api.DTOs;

public class AdjustStockRequest
{
    [Required]
    [RegularExpression("^(Increase|Decrease)$",
        ErrorMessage = "AdjustmentType must be Increase or Decrease.")]
    public string AdjustmentType { get; set; } = string.Empty;

    [Range(1, int.MaxValue,
        ErrorMessage = "Quantity must be greater than zero.")]
    public int Quantity { get; set; }

    [Required]
    [StringLength(250, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}
