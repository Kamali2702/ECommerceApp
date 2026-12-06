using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Services;

public class ProductService : IProductService
{
    private readonly List<Product> _products = new()
    {
        new Product
        {
            Id = 1,
            Name = "Laptop",
            Description = "Development Laptop",
            Price = 55000
        },
        new Product
        {
            Id = 2,
            Name = "Keyboard",
            Description = "Mechanical Keyboard",
            Price = 1500
        }
    };

    public List<Product> GetAllProducts()
    {
        return _products;
    }
}

