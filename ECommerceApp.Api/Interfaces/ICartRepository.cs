using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Interfaces;

public interface ICartRepository
{
    Task<Cart?> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    Task<Product?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default);
    Task<CartItem?> GetCartItemAsync(int cartId, int cartItemId, CancellationToken cancellationToken = default);
    Task AddCartAsync(Cart cart, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task RemoveCartItemAsync(CartItem item, CancellationToken cancellationToken = default);
}
