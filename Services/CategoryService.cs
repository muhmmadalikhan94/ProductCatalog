using Microsoft.EntityFrameworkCore;
using ProductCatalog.Data;
using ProductCatalog.DTOs;
using ProductCatalog.Models;

namespace ProductCatalog.Services;

public interface ICategoryService
{
    Task<IEnumerable<CategoryResponse>> GetAllAsync();
    Task<CategoryResponse?> GetByIdAsync(int id);
    Task<CategoryResponse> CreateAsync(CreateCategoryRequest req);
    Task<CategoryResponse?> UpdateAsync(int id, UpdateCategoryRequest req);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}

public class CategoryService : ICategoryService
{
    private readonly CatalogContext _db;
    public CategoryService(CatalogContext db) => _db = db;

    public async Task<IEnumerable<CategoryResponse>> GetAllAsync()
    {
        return await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(
                c.Id, c.Name, c.Description,
                c.Products.Count,
                c.CreatedAt))
            .ToListAsync();
    }

    public async Task<CategoryResponse?> GetByIdAsync(int id)
    {
        var c = await _db.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id);

        return c is null ? null
            : new CategoryResponse(c.Id, c.Name, c.Description, c.Products.Count, c.CreatedAt);
    }

    public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest req)
    {
        if (await _db.Categories.AnyAsync(c => c.Name == req.Name))
            throw new InvalidOperationException($"Category '{req.Name}' already exists.");

        var cat = new Category
        {
            Name        = req.Name,
            Description = req.Description,
            CreatedAt   = DateTime.UtcNow,
        };

        _db.Categories.Add(cat);
        await _db.SaveChangesAsync();
        return new CategoryResponse(cat.Id, cat.Name, cat.Description, 0, cat.CreatedAt);
    }

    public async Task<CategoryResponse?> UpdateAsync(int id, UpdateCategoryRequest req)
    {
        var cat = await _db.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
        if (cat is null) return null;

        if (await _db.Categories.AnyAsync(c => c.Name == req.Name && c.Id != id))
            throw new InvalidOperationException($"Category '{req.Name}' already exists.");

        cat.Name        = req.Name;
        cat.Description = req.Description;
        await _db.SaveChangesAsync();

        return new CategoryResponse(cat.Id, cat.Name, cat.Description, cat.Products.Count, cat.CreatedAt);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var cat = await _db.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);
        if (cat is null) return (false, null);

        if (cat.Products.Count > 0)
            return (false, $"Cannot delete '{cat.Name}' — it has {cat.Products.Count} product(s). Reassign or delete them first.");

        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync();
        return (true, null);
    }
}