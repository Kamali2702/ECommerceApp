using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Interfaces;

public interface IProductService
{
    List<Product> GetAllProducts();
}

