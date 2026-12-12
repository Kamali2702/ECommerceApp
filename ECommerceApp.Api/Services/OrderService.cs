using ECommerceApp.Api.Data;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Api.Services;

public class OrderService : IOrderService
{
    private readonly ECommerceDbContext _context;
    private readonly IPaymentSimulator _paymentSimulator;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        ECommerceDbContext context,
        IPaymentSimulator paymentSimulator,
        ILogger<OrderService> logger)
    {
        _context = context;
        _paymentSimulator = paymentSimulator;
        _logger = logger;
    }

    public async Task<OrderDto> CheckoutAsync(
        int userId,
        CheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            throw new ArgumentException("Authenticated user ID is invalid.");

        ArgumentNullException.ThrowIfNull(request);

        var paymentMethod = request.PaymentMethod?.Trim();

        if (paymentMethod is not ("CashOnDelivery" or "SimulatedOnline"))
            throw new ArgumentException("Unsupported payment method.");

        await using var transaction = await _context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            var user = await _context.Users
                .Include(u => u.Customer)
                .FirstOrDefaultAsync(
                    u => u.UserId == userId && u.IsActive && u.Role == "Customer",
                    cancellationToken);

            if (user?.Customer is null)
                throw new InvalidOperationException(
                    "The authenticated user does not have an active customer profile.");

            var cart = await _context.Carts
                .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p!.Inventory)
                .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

            if (cart is null || cart.Items.Count == 0)
                throw new InvalidOperationException("Your cart is empty.");

            foreach (var item in cart.Items)
            {
                if (item.Product is null)
                    throw new InvalidOperationException(
                        "A product in your cart is no longer available.");

                if (item.Quantity <= 0 ||
                    item.Product.Inventory is null ||
                    item.Product.Inventory.AvailableStock < item.Quantity)
                {
                    throw new InvalidOperationException(
                        $"Insufficient stock for {item.Product.ProductName}.");
                }
            }

            var totalAmount = cart.Items.Sum(
                item => item.Product!.Price * item.Quantity);

            if (totalAmount <= 0)
                throw new InvalidOperationException("Order total must be greater than zero.");

            var order = new Order
            {
                CustomerId = user.Customer.CustomerId,
                OrderDate = DateTime.UtcNow,
                OrderStatus = "Pending",
                TotalAmount = totalAmount
            };

            foreach (var item in cart.Items)
            {
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.Product!.Price,
                    Product = item.Product
                });
            }

            var payment = new Payment
            {
                PaymentMethod = paymentMethod,
                Amount = totalAmount,
                PaymentStatus = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            order.Payment = payment;
            _context.Orders.Add(order);

            foreach (var item in cart.Items)
            {
                var inventory = item.Product!.Inventory!;

                inventory.AvailableStock -= item.Quantity;
                inventory.LastUpdatedAt = DateTime.UtcNow;
                item.Product.StockQuantity = inventory.AvailableStock;
            }

            _context.CartItems.RemoveRange(cart.Items);
            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            if (paymentMethod == "SimulatedOnline")
            {
                var result = await _paymentSimulator.ProcessAsync(
                    totalAmount, cancellationToken);

                if (!result.Success)
                {
                    _logger.LogWarning(
                        "Payment simulation failed during checkout for UserId {UserId}. Transaction will be rolled back.",
                        userId);

                    throw new InvalidOperationException(
                        "Payment simulation failed. Your order was not placed.");
                }

                payment.PaymentStatus = "Successful";
                payment.TransactionReference = result.TransactionReference;
                payment.PaymentDate = DateTime.UtcNow;
                order.OrderStatus = "Paid";

                await _context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Checkout completed. OrderId: {OrderId}, UserId: {UserId}, PaymentMethod: {PaymentMethod}, TotalAmount: {TotalAmount}",
                order.OrderId,
                userId,
                paymentMethod,
                totalAmount);

            return MapToDto(order);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<List<OrderDto>> GetOrdersAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0)
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        var customerId = await _context.Users
            .Where(user =>
                user.UserId == userId &&
                user.IsActive &&
                user.Role == "Customer")
            .Select(user => user.CustomerId)
            .FirstOrDefaultAsync(cancellationToken);

        if (customerId is null)
            throw new InvalidOperationException(
                "Active customer profile was not found.");

        var orders = await _context.Orders
            .Where(order => order.CustomerId == customerId.Value)
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Product)
            .Include(order => order.Payment)
            .OrderByDescending(order => order.OrderDate)
            .ToListAsync(cancellationToken);

        return orders.Select(MapToDto).ToList();
    }

    public async Task<OrderDto> GetOrderByIdAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0 || orderId <= 0)
            throw new ArgumentException("Invalid user or order ID.");

        var customerId = await _context.Users
            .Where(user =>
                user.UserId == userId &&
                user.IsActive &&
                user.Role == "Customer")
            .Select(user => user.CustomerId)
            .FirstOrDefaultAsync(cancellationToken);

        if (customerId is null)
            throw new InvalidOperationException(
                "Active customer profile was not found.");

        var order = await _context.Orders
            .Where(order =>
                order.OrderId == orderId &&
                order.CustomerId == customerId.Value)
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Product)
            .Include(order => order.Payment)
            .FirstOrDefaultAsync(cancellationToken);

        if (order is null)
            throw new KeyNotFoundException("Order was not found.");

        return MapToDto(order);
    }

    public async Task<OrderDto> CancelOrderAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default)
    {
        if (userId <= 0 || orderId <= 0)
            throw new ArgumentException("Invalid user or order ID.");

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

        try
        {
            var customerId = await _context.Users
                .Where(user =>
                    user.UserId == userId &&
                    user.IsActive &&
                    user.Role == "Customer")
                .Select(user => user.CustomerId)
                .FirstOrDefaultAsync(cancellationToken);

            if (customerId is null)
                throw new InvalidOperationException(
                    "Active customer profile was not found.");

            var order = await _context.Orders
                .Where(order =>
                    order.OrderId == orderId &&
                    order.CustomerId == customerId.Value)
                .Include(order => order.OrderItems)
                    .ThenInclude(item => item.Product)
                    .ThenInclude(product => product!.Inventory)
                .Include(order => order.Payment)
                .FirstOrDefaultAsync(cancellationToken);

            if (order is null)
                throw new KeyNotFoundException("Order was not found.");

            if (order.OrderStatus is not ("Pending" or "Paid"))
                throw new InvalidOperationException(
                    "Only pending or paid orders can be cancelled.");

            foreach (var item in order.OrderItems)
            {
                if (item.Product is null)
                    throw new InvalidOperationException(
                        $"Product {item.ProductId} was not found.");

                if (item.Product.Inventory is null)
                    throw new InvalidOperationException(
                        $"Inventory for product {item.ProductId} was not found.");

                item.Product.Inventory.AvailableStock += item.Quantity;
                item.Product.Inventory.LastUpdatedAt = DateTime.UtcNow;

                item.Product.StockQuantity =
                    item.Product.Inventory.AvailableStock;
            }

            order.OrderStatus = "Cancelled";

            if (order.Payment?.PaymentStatus == "Successful")
                order.Payment.PaymentStatus = "Refunded";

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Order cancelled and inventory restored. OrderId: {OrderId}, UserId: {UserId}",
                orderId,
                userId);

            return MapToDto(order);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<OrderDto> UpdateOrderStatusAsync(
        int orderId,
        string status,
        CancellationToken cancellationToken = default)
    {
        if (orderId <= 0)
            throw new ArgumentException("Invalid order ID.", nameof(orderId));

        if (string.IsNullOrWhiteSpace(status))
            throw new ArgumentException("Order status is required.", nameof(status));

        status = status.Trim();

        if (status is not ("Shipped" or "Delivered"))
            throw new InvalidOperationException(
                "Administrators can only update orders to Shipped or Delivered.");

        var order = await _context.Orders
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Product)
            .Include(order => order.Payment)
            .FirstOrDefaultAsync(
                order => order.OrderId == orderId,
                cancellationToken);

        if (order is null)
            throw new KeyNotFoundException("Order was not found.");

        var previousStatus = order.OrderStatus;

        var validTransition =
            (previousStatus == "Paid" && status == "Shipped") ||
            (previousStatus == "Shipped" && status == "Delivered");

        if (!validTransition)
            throw new InvalidOperationException(
                $"Cannot change order status from {previousStatus} to {status}.");

        order.OrderStatus = status;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Order status updated. OrderId: {OrderId}, PreviousStatus: {PreviousStatus}, NewStatus: {NewStatus}",
            orderId,
            previousStatus,
            status);

        return MapToDto(order);
    }

    private static OrderDto MapToDto(Order order)
    {
        return new OrderDto
        {
            OrderId = order.OrderId,
            OrderDate = order.OrderDate,
            OrderStatus = order.OrderStatus,
            TotalAmount = order.TotalAmount,
            Items = order.OrderItems.Select(item => new OrderItemDto
            {
                ProductId = item.ProductId,
                ProductName = item.Product?.ProductName ?? string.Empty,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.UnitPrice * item.Quantity
            }).ToList(),
            Payment = order.Payment is null ? null : new PaymentDto
            {
                PaymentMethod = order.Payment.PaymentMethod,
                Amount = order.Payment.Amount,
                PaymentStatus = order.Payment.PaymentStatus,
                TransactionReference = order.Payment.TransactionReference,
                PaymentDate = order.Payment.PaymentDate
            }
        };
    }
}
