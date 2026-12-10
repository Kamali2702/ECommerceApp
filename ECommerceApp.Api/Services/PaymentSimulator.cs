using ECommerceApp.Api.Interfaces;

namespace ECommerceApp.Api.Services;

public class PaymentSimulator : IPaymentSimulator
{
    public Task<(bool Success, string? TransactionReference)> ProcessAsync(
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        if (amount <= 0)
        {
            return Task.FromResult<(bool, string?)>((false, null));
        }

        var reference = $"SIM-{Guid.NewGuid():N}".ToUpperInvariant();

        return Task.FromResult<(bool, string?)>((true, reference));
    }
}
