using ECommerceApp.Api.Data;
using ECommerceApp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ECommerceApp.Tests;

public class DbContextConfigurationTests
{
    private static ECommerceDbContext CreateInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new ECommerceDbContext(options);
    }

    [Fact]
    public void Model_ConfiguresExpectedPrimaryKeysAndUniqueIndexes()
    {
        using var context = CreateInMemoryContext(nameof(Model_ConfiguresExpectedPrimaryKeysAndUniqueIndexes));

        var customerEntity = context.Model.FindEntityType(typeof(Customer))!;
        var categoryEntity = context.Model.FindEntityType(typeof(Category))!;
        var productEntity = context.Model.FindEntityType(typeof(Product))!;
        var orderEntity = context.Model.FindEntityType(typeof(Order))!;
        var orderItemEntity = context.Model.FindEntityType(typeof(OrderItem))!;

        Assert.Equal(nameof(Customer.CustomerId), customerEntity.FindPrimaryKey()!.Properties.Single().Name);
        Assert.Equal(nameof(Category.CategoryId), categoryEntity.FindPrimaryKey()!.Properties.Single().Name);
        Assert.Equal(nameof(Product.ProductId), productEntity.FindPrimaryKey()!.Properties.Single().Name);
        Assert.Equal(nameof(Order.OrderId), orderEntity.FindPrimaryKey()!.Properties.Single().Name);
        Assert.Equal(nameof(OrderItem.OrderItemId), orderItemEntity.FindPrimaryKey()!.Properties.Single().Name);

        var emailIndex = customerEntity.GetIndexes().Single(i => i.Properties.Any(p => p.Name == nameof(Customer.Email)));
        Assert.True(emailIndex.IsUnique);

        var categoryNameIndex = categoryEntity.GetIndexes().Single(i => i.Properties.Any(p => p.Name == nameof(Category.CategoryName)));
        Assert.True(categoryNameIndex.IsUnique);

        var orderItemCompositeIndex = orderItemEntity.GetIndexes().Single(i => i.Properties.Count == 2);
        Assert.True(orderItemCompositeIndex.IsUnique);
    }

    [Fact]
    public void Model_ConfiguresDecimalPrecision_AndCheckConstraints()
    {
        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseSqlServer("Server=.;Database=DesignTimeCheck;")
            .Options;

        using var context = new ECommerceDbContext(options);
        var designTimeModel = context.GetService<IDesignTimeModel>().Model;

        var productEntity = designTimeModel.FindEntityType(typeof(Product))!;
        var orderEntity = designTimeModel.FindEntityType(typeof(Order))!;
        var orderItemEntity = designTimeModel.FindEntityType(typeof(OrderItem))!;

        var productPrice = productEntity.FindProperty(nameof(Product.Price))!;
        var orderTotal = orderEntity.FindProperty(nameof(Order.TotalAmount))!;
        var itemUnitPrice = orderItemEntity.FindProperty(nameof(OrderItem.UnitPrice))!;

        Assert.Equal(18, productPrice.GetPrecision());
        Assert.Equal(2, productPrice.GetScale());
        Assert.Equal(18, orderTotal.GetPrecision());
        Assert.Equal(2, orderTotal.GetScale());
        Assert.Equal(18, itemUnitPrice.GetPrecision());
        Assert.Equal(2, itemUnitPrice.GetScale());

        var productChecks = productEntity.GetCheckConstraints().Select(c => c.ModelName).ToList();
        Assert.Contains("CK_Products_Price", productChecks);
        Assert.Contains("CK_Products_StockQuantity", productChecks);

        var orderChecks = orderEntity.GetCheckConstraints().Select(c => c.ModelName).ToList();
        Assert.Contains("CK_Orders_OrderStatus", orderChecks);
        Assert.Contains("CK_Orders_TotalAmount", orderChecks);
    }

    [Fact]
    public void Model_ConfiguresForeignKeysAndDeleteBehaviors()
    {
        using var context = CreateInMemoryContext(nameof(Model_ConfiguresForeignKeysAndDeleteBehaviors));

        var productEntity = context.Model.FindEntityType(typeof(Product))!;
        var productCategoryFk = productEntity.GetForeignKeys().Single();
        Assert.Equal(DeleteBehavior.Restrict, productCategoryFk.DeleteBehavior);

        var orderEntity = context.Model.FindEntityType(typeof(Order))!;
        var orderCustomerFk = orderEntity.GetForeignKeys().Single();
        Assert.Equal(DeleteBehavior.Restrict, orderCustomerFk.DeleteBehavior);

        var orderItemEntity = context.Model.FindEntityType(typeof(OrderItem))!;
        var orderFk = orderItemEntity.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(Order));
        var productFk = orderItemEntity.GetForeignKeys().Single(fk => fk.PrincipalEntityType.ClrType == typeof(Product));
        Assert.Equal(DeleteBehavior.Cascade, orderFk.DeleteBehavior);
        Assert.Equal(DeleteBehavior.Restrict, productFk.DeleteBehavior);
    }

    [Fact]
    public async Task InMemoryProvider_CanPersistAndQuery_ProductWithCategory()
    {
        await using var context = CreateInMemoryContext(nameof(InMemoryProvider_CanPersistAndQuery_ProductWithCategory));

        var category = new Category { CategoryName = "Electronics", Description = "Devices" };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        context.Products.Add(new Product
        {
            CategoryId = category.CategoryId,
            ProductName = "Laptop",
            Description = "Development Laptop",
            Price = 55000.00m,
            StockQuantity = 5
        });
        await context.SaveChangesAsync();

        var savedProduct = await context.Products.Include(p => p.Category).SingleAsync();
        Assert.Equal("Electronics", savedProduct.Category!.CategoryName);
        Assert.Equal(55000.00m, savedProduct.Price);
    }
}
