using ECommerceApp.Api.DTOs;

namespace ECommerceApp.Api.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(
        CancellationToken cancellationToken = default);
}
