using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Services;

public class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;
    private readonly ILogger<CartService> _logger;

    public CartService(
        ICartRepository cartRepository,
        ILogger<CartService> logger)
    {
        _cartRepository = cartRepository;
        _logger = logger;
    }

    public async Task<CartDto> GetCartAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var cart = await _cartRepository.GetByUserIdAsync(userId, cancellationToken);

        _logger.LogDebug(
            "Cart retrieved for UserId {UserId}. CartExists: {CartExists}",
            userId,
            cart is not null);

        return cart is null ? EmptyCart() : MapToDto(cart);
    }

    public async Task<CartDto> AddItemAsync(
        int userId,
        AddCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ArgumentNullException.ThrowIfNull(request);

        if (request.ProductId <= 0)
            throw new ArgumentException("Product ID must be greater than zero.");

        if (request.Quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.");

        var product = await _cartRepository.GetProductByIdAsync(
            request.ProductId, cancellationToken);

        if (product is null)
        {
            _logger.LogWarning(
                "Cart addition rejected. ProductId {ProductId} was not found.",
                request.ProductId);

            throw new KeyNotFoundException("Product was not found.");
        }

        if ((product.Inventory?.AvailableStock ?? 0) < request.Quantity)
        {
            _logger.LogWarning(
                "Cart addition rejected due to insufficient stock. UserId {UserId}, ProductId {ProductId}",
                userId,
                request.ProductId);

            throw new InvalidOperationException("Requested quantity exceeds available stock.");
        }

        var cart = await _cartRepository.GetByUserIdAsync(userId, cancellationToken);

        if (cart is null)
        {
            cart = new Cart
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _cartRepository.AddCartAsync(cart, cancellationToken);
        }

        var existingItem = cart.Items.FirstOrDefault(
            item => item.ProductId == request.ProductId);

        if (existingItem is not null)
        {
            var newQuantity = existingItem.Quantity + request.Quantity;

            if (newQuantity > (product.Inventory?.AvailableStock ?? 0))
            {
                _logger.LogWarning(
                    "Cart quantity increase rejected due to insufficient stock. UserId {UserId}, ProductId {ProductId}",
                    userId,
                    request.ProductId);

                throw new InvalidOperationException("Requested quantity exceeds available stock.");
            }

            existingItem.Quantity = newQuantity;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                ProductId = product.ProductId,
                Quantity = request.Quantity,
                AddedAt = DateTime.UtcNow,
                Product = product
            });
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Product added to cart. UserId {UserId}, ProductId {ProductId}, QuantityAdded {Quantity}",
            userId,
            request.ProductId,
            request.Quantity);

        return MapToDto(cart);
    }

    public async Task<CartDto> UpdateItemAsync(
        int userId,
        int cartItemId,
        UpdateCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ArgumentNullException.ThrowIfNull(request);

        if (cartItemId <= 0)
            throw new ArgumentException("Cart item ID must be greater than zero.");

        if (request.Quantity <= 0)
            throw new ArgumentException("Quantity must be greater than zero.");

        var cart = await _cartRepository.GetByUserIdAsync(userId, cancellationToken);

        if (cart is null)
            throw new KeyNotFoundException("Cart was not found.");

        var item = cart.Items.FirstOrDefault(i => i.CartItemId == cartItemId);

        if (item is null || item.Product is null)
            throw new KeyNotFoundException("Cart item was not found.");

        if (request.Quantity > (item.Product.Inventory?.AvailableStock ?? 0))
        {
            _logger.LogWarning(
                "Cart item update rejected due to insufficient stock. UserId {UserId}, CartItemId {CartItemId}",
                userId,
                cartItemId);

            throw new InvalidOperationException("Requested quantity exceeds available stock.");
        }

        item.Quantity = request.Quantity;
        cart.UpdatedAt = DateTime.UtcNow;

        await _cartRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Cart item quantity updated. UserId {UserId}, CartItemId {CartItemId}, NewQuantity {Quantity}",
            userId,
            cartItemId,
            request.Quantity);

        return MapToDto(cart);
    }

    public async Task<CartDto> RemoveItemAsync(
        int userId,
        int cartItemId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        if (cartItemId <= 0)
            throw new ArgumentException("Cart item ID must be greater than zero.");

        var cart = await _cartRepository.GetByUserIdAsync(userId, cancellationToken);

        if (cart is null)
            throw new KeyNotFoundException("Cart was not found.");

        var item = cart.Items.FirstOrDefault(i => i.CartItemId == cartItemId);

        if (item is null)
            throw new KeyNotFoundException("Cart item was not found.");

        await _cartRepository.RemoveCartItemAsync(item, cancellationToken);

        cart.UpdatedAt = DateTime.UtcNow;
        await _cartRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Cart item removed. UserId {UserId}, CartItemId {CartItemId}",
            userId,
            cartItemId);

        return MapToDto(cart);
    }

    private static void ValidateUserId(int userId)
    {
        if (userId <= 0)
            throw new ArgumentException("Authenticated user ID is invalid.");
    }

    private static CartDto EmptyCart() => new();

    private static CartDto MapToDto(Cart cart)
    {
        var items = cart.Items
            .Where(i => i.Product is not null)
            .Select(i => new CartItemDto
            {
                CartItemId = i.CartItemId,
                ProductId = i.ProductId,
                ProductName = i.Product!.ProductName,
                UnitPrice = i.Product.Price,
                Quantity = i.Quantity,
                LineTotal = i.Product.Price * i.Quantity,
                AvailableStock = i.Product!.Inventory?.AvailableStock ?? 0
            })
            .ToList();

        return new CartDto
        {
            CartId = cart.CartId,
            Items = items,
            TotalItems = items.Sum(i => i.Quantity),
            TotalAmount = items.Sum(i => i.LineTotal)
        };
    }
}
