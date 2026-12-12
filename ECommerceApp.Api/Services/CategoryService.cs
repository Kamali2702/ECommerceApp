using Microsoft.Extensions.Logging;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(
        ICategoryRepository categoryRepository,
        ILogger<CategoryService> logger)
    {
        _categoryRepository = categoryRepository;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetAllAsync(cancellationToken);
        _logger.LogDebug("Retrieved {CategoryCount} categories.", categories.Count);
        return categories.Select(MapToDto).ToList();
    }

    public async Task<CategoryDto?> GetCategoryByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            return null;

        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
        return category is null ? null : MapToDto(category);
    }

    public async Task<CategoryDto> CreateCategoryAsync(
        CreateCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var name = dto.CategoryName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name is required.");

        if (await _categoryRepository.ExistsByNameAsync(name, cancellationToken: cancellationToken))
            throw new InvalidOperationException("A category with this name already exists.");

        var category = new Category
        {
            CategoryName = name,
            Description = dto.Description?.Trim()
        };

        var created = await _categoryRepository.AddAsync(category, cancellationToken);
        _logger.LogInformation("Category {CategoryId} created.", created.CategoryId);
        return MapToDto(created);
    }

    public async Task<CategoryDto?> UpdateCategoryAsync(
        int id,
        UpdateCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (id <= 0)
            return null;

        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);

        if (category is null)
            return null;

        var name = dto.CategoryName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name is required.");

        if (await _categoryRepository.ExistsByNameAsync(
            name, id, cancellationToken))
            throw new InvalidOperationException("A category with this name already exists.");

        category.CategoryName = name;
        category.Description = dto.Description?.Trim();

        await _categoryRepository.UpdateAsync(category, cancellationToken);
        _logger.LogInformation("Category {CategoryId} updated.", id);

        return MapToDto(category);
    }

    public async Task<bool> DeleteCategoryAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            return false;

        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);

        if (category is null)
            return false;

        if (await _categoryRepository.HasProductsAsync(id, cancellationToken))
            throw new InvalidOperationException(
                "Cannot delete this category because products are assigned to it.");

        await _categoryRepository.DeleteAsync(category, cancellationToken);
        _logger.LogInformation("Category {CategoryId} deleted.", id);
        return true;
    }

    private static CategoryDto MapToDto(Category category) => new()
    {
        CategoryId = category.CategoryId,
        CategoryName = category.CategoryName,
        Description = category.Description
    };
}
