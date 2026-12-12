using ECommerceApp.Api.Data;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Models;
using ECommerceApp.Api.Repositories;
using ECommerceApp.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ECommerceApp.Tests;

public class CategoryServiceTests
{
    private static ECommerceDbContext CreateContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new ECommerceDbContext(options);
    }

    private static CategoryService CreateService(ECommerceDbContext context)
    {
        return new CategoryService(
            new CategoryRepository(context),
            NullLogger<CategoryService>.Instance);
    }

    [Fact]
    public async Task CreateCategoryAsync_RejectsBlankName()
    {
        await using var context = CreateContext(nameof(CreateCategoryAsync_RejectsBlankName));
        var service = CreateService(context);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateCategoryAsync(new CreateCategoryDto
            {
                CategoryName = "   "
            }));

        Assert.Empty(await context.Categories.ToListAsync());
    }

    [Fact]
    public async Task CreateCategoryAsync_RejectsDuplicateName()
    {
        await using var context = CreateContext(nameof(CreateCategoryAsync_RejectsDuplicateName));

        context.Categories.Add(new Category
        {
            CategoryName = "Electronics"
        });
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateCategoryAsync(new CreateCategoryDto
            {
                CategoryName = "Electronics"
            }));

        Assert.Single(await context.Categories.ToListAsync());
    }

    [Fact]
    public async Task UpdateCategoryAsync_RejectsDuplicateName()
    {
        await using var context = CreateContext(nameof(UpdateCategoryAsync_RejectsDuplicateName));

        context.Categories.AddRange(
            new Category { CategoryName = "Electronics" },
            new Category { CategoryName = "Accessories" });
        await context.SaveChangesAsync();

        var secondCategory = await context.Categories
            .OrderBy(category => category.CategoryId)
            .LastAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.UpdateCategoryAsync(
                secondCategory.CategoryId,
                new UpdateCategoryDto
                {
                    CategoryName = "Electronics"
                }));

        Assert.Equal("Accessories", secondCategory.CategoryName);
    }

    [Fact]
    public async Task CreateCategoryAsync_TrimsNameAndPersistsCategory()
    {
        await using var context = CreateContext(nameof(CreateCategoryAsync_TrimsNameAndPersistsCategory));
        var service = CreateService(context);

        var result = await service.CreateCategoryAsync(new CreateCategoryDto
        {
            CategoryName = "  Home Appliances  ",
            Description = "  Home products  "
        });

        Assert.Equal("Home Appliances", result.CategoryName);
        Assert.Equal("Home products", result.Description);

        var saved = await context.Categories.SingleAsync();
        Assert.Equal("Home Appliances", saved.CategoryName);
    }
}
