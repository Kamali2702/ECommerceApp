using ECommerceApp.Api.DTOs;

namespace ECommerceApp.Api.Interfaces;

public interface IOrderService
{
    Task<OrderDto> CheckoutAsync(
        int userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default);

    Task<List<OrderDto>> GetOrdersAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<OrderDto> GetOrderByIdAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default);

    Task<OrderDto> CancelOrderAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default);

    Task<OrderDto> UpdateOrderStatusAsync(
        int orderId,
        string status,
        CancellationToken cancellationToken = default);
}
