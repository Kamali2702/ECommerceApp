using ECommerceApp.Api.Data;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;
using ECommerceApp.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ECommerceApp.Tests;

public class OrderServiceTests
{
    private sealed record TestDatabase(
        SqliteConnection Connection,
        ECommerceDbContext Context,
        int UserId,
        int ProductId);

    private sealed class FakePaymentSimulator : IPaymentSimulator
    {
        private readonly bool _success;

        public FakePaymentSimulator(bool success)
        {
            _success = success;
        }

        public Task<(bool Success, string? TransactionReference)> ProcessAsync(
            decimal amount,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult((
                _success,
                _success ? "SIM-TEST-REF" : null));
        }
    }

    private static async Task<TestDatabase> CreateDatabaseAsync(
        int stockQuantity = 10,
        int cartQuantity = 2)
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new ECommerceDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var customer = new Customer
        {
            Name = "Order Test Customer",
            Email = "order-test@example.com",
            CreatedAt = DateTime.UtcNow
        };

        context.Customers.Add(customer);
        await context.SaveChangesAsync();

        var user = new User
        {
            CustomerId = customer.CustomerId,
            Email = "order-test-user@example.com",
            NormalizedEmail = "ORDER-TEST-USER@EXAMPLE.COM",
            PasswordHash = "test-password-hash",
            Role = "Customer",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var category = new Category
        {
            CategoryName = "Order Test Category",
            Description = "Category for order tests"
        };

        context.Users.Add(user);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            CategoryId = category.CategoryId,
            ProductName = "Test Laptop",
            Description = "Laptop for order tests",
            Price = 125m,
            StockQuantity = stockQuantity,
            CreatedAt = DateTime.UtcNow
        };

        context.Products.Add(product);
        await context.SaveChangesAsync();

        context.Inventories.Add(new Inventory
        {
            ProductId = product.ProductId,
            AvailableStock = stockQuantity,
            ReorderLevel = 5,
            LastUpdatedAt = DateTime.UtcNow
        });

        await context.SaveChangesAsync();

        var cart = new Cart
        {
            UserId = user.UserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        cart.Items.Add(new CartItem
        {
            ProductId = product.ProductId,
            Quantity = cartQuantity,
            AddedAt = DateTime.UtcNow
        });

        context.Carts.Add(cart);
        await context.SaveChangesAsync();

        return new TestDatabase(
            connection,
            context,
            user.UserId,
            product.ProductId);
    }

    private static OrderService CreateService(
        ECommerceDbContext context,
        bool paymentSuccess = true)
    {
        return new OrderService(
            context,
            new FakePaymentSimulator(paymentSuccess),
            NullLogger<OrderService>.Instance);
    }

    [Fact]
    public async Task CheckoutAsync_CashOnDelivery_CreatesPendingOrder()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var result = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest
                {
                    PaymentMethod = "CashOnDelivery"
                });

            Assert.Equal("Pending", result.OrderStatus);
            Assert.Equal(250m, result.TotalAmount);
            Assert.Equal("CashOnDelivery", result.Payment!.PaymentMethod);
            Assert.Equal("Pending", result.Payment.PaymentStatus);

            var item = Assert.Single(result.Items);
            Assert.Equal("Test Laptop", item.ProductName);
            Assert.Equal(2, item.Quantity);
            Assert.Equal(125m, item.UnitPrice);
            Assert.Equal(250m, item.LineTotal);

            var product = await database.Context.Products
                .FindAsync(database.ProductId);

            Assert.Equal(8, product!.StockQuantity);
            Assert.Empty(await database.Context.CartItems.ToListAsync());
            Assert.Single(await database.Context.Orders.ToListAsync());
        }
    }

    [Fact]
    public async Task CheckoutAsync_SimulatedOnline_CreatesPaidOrder()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var result = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest
                {
                    PaymentMethod = "SimulatedOnline"
                });

            Assert.Equal("Paid", result.OrderStatus);
            Assert.Equal(250m, result.TotalAmount);
            Assert.Equal("Successful", result.Payment!.PaymentStatus);
            Assert.Equal("SIM-TEST-REF", result.Payment.TransactionReference);
            Assert.NotNull(result.Payment.PaymentDate);

            Assert.Equal(8,
                (await database.Context.Products.FindAsync(database.ProductId))!
                .StockQuantity);
        }
    }

    [Fact]
    public async Task CheckoutAsync_CalculatesTotalUsingDatabaseProductPrice()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var product = await database.Context.Products
                .FindAsync(database.ProductId);

            product!.Price = 175m;
            await database.Context.SaveChangesAsync();

            var service = CreateService(database.Context);

            var result = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest
                {
                    PaymentMethod = "CashOnDelivery"
                });

            Assert.Equal(350m, result.TotalAmount);
            Assert.Equal(175m, Assert.Single(result.Items).UnitPrice);
        }
    }

    [Fact]
    public async Task CheckoutAsync_PaymentFailure_RollsBackAllChanges()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context, paymentSuccess: false);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CheckoutAsync(
                    database.UserId,
                    new CheckoutRequest
                    {
                        PaymentMethod = "SimulatedOnline"
                    }));

            Assert.Contains("Payment simulation failed", exception.Message);

            // Clear tracked entities before checking the actual database state.
            database.Context.ChangeTracker.Clear();

            var product = await database.Context.Products
                .FindAsync(database.ProductId);

            Assert.Equal(10, product!.StockQuantity);
            Assert.Empty(await database.Context.Orders.ToListAsync());
            Assert.Empty(await database.Context.OrderItems.ToListAsync());
            Assert.Empty(await database.Context.Payments.ToListAsync());

            var cartItems = await database.Context.CartItems.ToListAsync();
            Assert.Single(cartItems);
            Assert.Equal(2, cartItems[0].Quantity);
        }
    }

    [Fact]
    public async Task CheckoutAsync_InsufficientStock_RejectsOrder()
    {
        var database = await CreateDatabaseAsync(
            stockQuantity: 1,
            cartQuantity: 2);

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CheckoutAsync(
                    database.UserId,
                    new CheckoutRequest
                    {
                        PaymentMethod = "CashOnDelivery"
                    }));

            Assert.Empty(await database.Context.Orders.ToListAsync());

            var product = await database.Context.Products
                .FindAsync(database.ProductId);

            Assert.Equal(1, product!.StockQuantity);
            Assert.Single(await database.Context.CartItems.ToListAsync());
        }
    }

    [Fact]
    public async Task CancelOrderAsync_PendingOrder_RestoresStock()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var order = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "CashOnDelivery" });

            var cancelled = await service.CancelOrderAsync(
                database.UserId,
                order.OrderId);

            Assert.Equal("Cancelled", cancelled.OrderStatus);
            Assert.Equal("Pending", cancelled.Payment!.PaymentStatus);

            database.Context.ChangeTracker.Clear();

            var product = await database.Context.Products.FindAsync(database.ProductId);
            Assert.Equal(10, product!.StockQuantity);
        }
    }

    [Fact]
    public async Task CancelOrderAsync_PaidOrder_RefundsPaymentAndRestoresStock()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var order = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "SimulatedOnline" });

            Assert.Equal("Paid", order.OrderStatus);

            var cancelled = await service.CancelOrderAsync(
                database.UserId,
                order.OrderId);

            Assert.Equal("Cancelled", cancelled.OrderStatus);
            Assert.Equal("Refunded", cancelled.Payment!.PaymentStatus);

            database.Context.ChangeTracker.Clear();

            var product = await database.Context.Products.FindAsync(database.ProductId);
            Assert.Equal(10, product!.StockQuantity);
        }
    }

    [Fact]
    public async Task CancelOrderAsync_AlreadyCancelled_RejectsSecondCancellation()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var order = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "CashOnDelivery" });

            await service.CancelOrderAsync(database.UserId, order.OrderId);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CancelOrderAsync(database.UserId, order.OrderId));

            database.Context.ChangeTracker.Clear();

            var product = await database.Context.Products.FindAsync(database.ProductId);
            Assert.Equal(10, product!.StockQuantity);
        }
    }

    [Fact]
    public async Task CancelOrderAsync_DifferentCustomer_RejectsCancellation()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var order = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "CashOnDelivery" });

            var otherCustomer = new Customer
            {
                Name = "Other Customer",
                Email = "other-customer@example.com",
                CreatedAt = DateTime.UtcNow
            };

            database.Context.Customers.Add(otherCustomer);
            await database.Context.SaveChangesAsync();

            var otherUser = new User
            {
                CustomerId = otherCustomer.CustomerId,
                Email = "other-user@example.com",
                NormalizedEmail = "OTHER-USER@EXAMPLE.COM",
                PasswordHash = "test-password-hash",
                Role = "Customer",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            database.Context.Users.Add(otherUser);
            await database.Context.SaveChangesAsync();

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.CancelOrderAsync(otherUser.UserId, order.OrderId));

            database.Context.ChangeTracker.Clear();

            var product = await database.Context.Products.FindAsync(database.ProductId);
            Assert.Equal(8, product!.StockQuantity);

            var savedOrder = await database.Context.Orders.FindAsync(order.OrderId);
            Assert.Equal("Pending", savedOrder!.OrderStatus);
        }
    }
    [Fact]
    public async Task UpdateOrderStatusAsync_PaidOrder_CanBeShipped()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var order = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "SimulatedOnline" });

            var result = await service.UpdateOrderStatusAsync(
                order.OrderId, "Shipped");

            Assert.Equal("Shipped", result.OrderStatus);
        }
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_ShippedOrder_CanBeDelivered()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var order = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "SimulatedOnline" });

            await service.UpdateOrderStatusAsync(order.OrderId, "Shipped");

            var result = await service.UpdateOrderStatusAsync(
                order.OrderId, "Delivered");

            Assert.Equal("Delivered", result.OrderStatus);
        }
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_PendingOrder_CannotBeShipped()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var order = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "CashOnDelivery" });

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdateOrderStatusAsync(order.OrderId, "Shipped"));

            Assert.Equal("Pending",
                (await database.Context.Orders.FindAsync(order.OrderId))!
                .OrderStatus);
        }
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_DeliveredOrder_CannotReturnToShipped()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var order = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "SimulatedOnline" });

            await service.UpdateOrderStatusAsync(order.OrderId, "Shipped");
            await service.UpdateOrderStatusAsync(order.OrderId, "Delivered");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.UpdateOrderStatusAsync(order.OrderId, "Shipped"));
        }
    }

    [Fact]
    public async Task UpdateOrderStatusAsync_MissingOrder_ThrowsNotFound()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.UpdateOrderStatusAsync(9999, "Shipped"));
        }
    }
    [Fact]
    public async Task GetOrdersAsync_CustomerWithOrders_ReturnsOrderHistory()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var createdOrder = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "CashOnDelivery" });

            var orders = await service.GetOrdersAsync(database.UserId);

            var result = Assert.Single(orders);
            Assert.Equal(createdOrder.OrderId, result.OrderId);
            Assert.Equal("Pending", result.OrderStatus);
            Assert.Equal(250m, result.TotalAmount);
            Assert.Single(result.Items);
        }
    }

    [Fact]
    public async Task GetOrdersAsync_CustomerWithoutOrders_ReturnsEmptyList()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var customer = new Customer
            {
                Name = "Second Customer",
                Email = "second-customer@example.com",
                CreatedAt = DateTime.UtcNow
            };

            database.Context.Customers.Add(customer);
            await database.Context.SaveChangesAsync();

            var user = new User
            {
                CustomerId = customer.CustomerId,
                Email = "second-user@example.com",
                NormalizedEmail = "SECOND-USER@EXAMPLE.COM",
                PasswordHash = "test-password-hash",
                Role = "Customer",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            database.Context.Users.Add(user);
            await database.Context.SaveChangesAsync();

            var service = CreateService(database.Context);

            var orders = await service.GetOrdersAsync(user.UserId);

            Assert.Empty(orders);
        }
    }

    [Fact]
    public async Task GetOrderByIdAsync_OwnOrder_ReturnsOrderDetails()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var createdOrder = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "SimulatedOnline" });

            var result = await service.GetOrderByIdAsync(
                database.UserId, createdOrder.OrderId);

            Assert.Equal(createdOrder.OrderId, result.OrderId);
            Assert.Equal("Paid", result.OrderStatus);
            Assert.Equal(250m, result.TotalAmount);
            Assert.Equal("Successful", result.Payment!.PaymentStatus);
            Assert.Equal("Test Laptop", Assert.Single(result.Items).ProductName);
        }
    }

    [Fact]
    public async Task GetOrderByIdAsync_DifferentCustomer_RejectsAccess()
    {
        var database = await CreateDatabaseAsync();

        await using (database.Connection)
        await using (database.Context)
        {
            var service = CreateService(database.Context);

            var order = await service.CheckoutAsync(
                database.UserId,
                new CheckoutRequest { PaymentMethod = "CashOnDelivery" });

            var otherCustomer = new Customer
            {
                Name = "Other Customer",
                Email = "other-order-customer@example.com",
                CreatedAt = DateTime.UtcNow
            };

            database.Context.Customers.Add(otherCustomer);
            await database.Context.SaveChangesAsync();

            var otherUser = new User
            {
                CustomerId = otherCustomer.CustomerId,
                Email = "other-order-user@example.com",
                NormalizedEmail = "OTHER-ORDER-USER@EXAMPLE.COM",
                PasswordHash = "test-password-hash",
                Role = "Customer",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            database.Context.Users.Add(otherUser);
            await database.Context.SaveChangesAsync();

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.GetOrderByIdAsync(
                    otherUser.UserId, order.OrderId));
        }
    }
}
