using ECommerceApp.Api.Data;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Api.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ECommerceDbContext _context;

    public ProductRepository(ECommerceDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Product>> GetAllWithCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .OrderBy(p => p.ProductId)
            .ToListAsync(cancellationToken);
    }

    public async Task<Product?> GetByIdWithCategoryAsync(int productId, CancellationToken cancellationToken = default)
    {
        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.ProductId == productId, cancellationToken);
    }

    public async Task<bool> CategoryExistsAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return await _context.Categories
            .AnyAsync(c => c.CategoryId == categoryId, cancellationToken);
    }

    public async Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        _context.Products.Add(product);
        await _context.SaveChangesAsync(cancellationToken);

        return await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstAsync(p => p.ProductId == product.ProductId, cancellationToken);
    }
}
