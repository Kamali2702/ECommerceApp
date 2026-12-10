namespace ECommerceApp.Api.Interfaces;

public interface IPaymentSimulator
{
    Task<(bool Success, string? TransactionReference)> ProcessAsync(
        decimal amount,
        CancellationToken cancellationToken = default);
}
