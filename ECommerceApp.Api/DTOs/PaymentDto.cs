namespace ECommerceApp.Api.DTOs;

public class PaymentDto
{
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
    public DateTime? PaymentDate { get; set; }
}
