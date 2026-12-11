using ECommerceApp.Api.Data;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Api.Repositories;

public class CartRepository : ICartRepository
{
    private readonly ECommerceDbContext _context;

    public CartRepository(ECommerceDbContext context)
    {
        _context = context;
    }

    public Task<Cart?> GetByUserIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return _context.Carts
            .Include(c => c.Items)
            .ThenInclude(i => i.Product)
            .ThenInclude(p => p!.Inventory)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
    }

    public Task<Product?> GetProductByIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        return _context.Products
            .Include(p => p.Inventory)
            .FirstOrDefaultAsync(p => p.ProductId == productId, cancellationToken);
    }

    public Task<CartItem?> GetCartItemAsync(
        int cartId,
        int cartItemId,
        CancellationToken cancellationToken = default)
    {
        return _context.CartItems
            .Include(i => i.Product)
            .ThenInclude(p => p!.Inventory)
            .FirstOrDefaultAsync(
                i => i.CartId == cartId && i.CartItemId == cartItemId,
                cancellationToken);
    }

    public async Task AddCartAsync(
        Cart cart,
        CancellationToken cancellationToken = default)
    {
        await _context.Carts.AddAsync(cart, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveCartItemAsync(
        CartItem item,
        CancellationToken cancellationToken = default)
    {
        _context.CartItems.Remove(item);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
