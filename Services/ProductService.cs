using Microsoft.EntityFrameworkCore;
using ProductCatalog.Data;
using ProductCatalog.DTOs;
using ProductCatalog.Models;

namespace ProductCatalog.Services;

public interface IProductService
{
    Task<PagedResponse<ProductSummaryResponse>> GetProductsAsync(ProductQueryParams q);
    Task<ProductResponse?> GetByIdAsync(int id);
    Task<ProductResponse> CreateAsync(CreateProductRequest req);
    Task<ProductResponse?> UpdateAsync(int id, UpdateProductRequest req);
    Task<bool> DeleteAsync(int id);
    Task<StockTransactionResponse?> AdjustStockAsync(int id, StockAdjustRequest req);
    Task<IEnumerable<StockTransactionResponse>> GetStockHistoryAsync(int id);
    Task<IEnumerable<ProductSummaryResponse>> GetLowStockAsync(int threshold);
}

public class ProductService : IProductService
{
    private readonly CatalogContext _db;
    public ProductService(CatalogContext db) => _db = db;

    // ── List / search / sort / page ──────────────────────────────────
    public async Task<PagedResponse<ProductSummaryResponse>> GetProductsAsync(ProductQueryParams q)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .AsQueryable();

        // Filters
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var s = q.Search.ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(s) ||
                p.SKU.ToLower().Contains(s) ||
                (p.Description != null && p.Description.ToLower().Contains(s)));
        }

        if (q.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == q.CategoryId.Value);

        if (q.IsActive.HasValue)
            query = query.Where(p => p.IsActive == q.IsActive.Value);

        if (q.MinPrice.HasValue)
            query = query.Where(p => p.Price >= q.MinPrice.Value);

        if (q.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= q.MaxPrice.Value);

        if (q.LowStockThreshold.HasValue)
            query = query.Where(p => p.Stock <= q.LowStockThreshold.Value);

        // Sorting — prefix "-" = descending
        query = q.SortBy.TrimStart('-') switch
        {
            "price"   => q.SortBy.StartsWith('-') ? query.OrderByDescending(p => p.Price)   : query.OrderBy(p => p.Price),
            "stock"   => q.SortBy.StartsWith('-') ? query.OrderByDescending(p => p.Stock)   : query.OrderBy(p => p.Stock),
            "created" => q.SortBy.StartsWith('-') ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _         => q.SortBy.StartsWith('-') ? query.OrderByDescending(p => p.Name)    : query.OrderBy(p => p.Name),
        };

        var total    = await query.CountAsync();
        var pageSize = Math.Clamp(q.PageSize, 1, 100);
        var page     = Math.Max(1, q.Page);
        var items    = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => ToSummary(p))
            .ToListAsync();

        return new PagedResponse<ProductSummaryResponse>(
            items, page, pageSize, total,
            (int)Math.Ceiling(total / (double)pageSize));
    }

    // ── Single product ────────────────────────────────────────────────
    public async Task<ProductResponse?> GetByIdAsync(int id)
    {
        var p = await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        return p is null ? null : ToResponse(p);
    }

    // ── Create ────────────────────────────────────────────────────────
    public async Task<ProductResponse> CreateAsync(CreateProductRequest req)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == req.CategoryId))
            throw new ArgumentException($"Category {req.CategoryId} not found.");

        if (await _db.Products.AnyAsync(p => p.SKU == req.SKU))
            throw new InvalidOperationException($"SKU '{req.SKU}' already exists.");

        var product = new Product
        {
            Name        = req.Name,
            Description = req.Description,
            SKU         = req.SKU.ToUpper(),
            Price       = req.Price,
            Stock       = req.Stock,
            IsActive    = req.IsActive,
            CategoryId  = req.CategoryId,
            CreatedAt   = DateTime.UtcNow,
            UpdatedAt   = DateTime.UtcNow,
        };

        _db.Products.Add(product);

        // Record initial stock as a transaction
        if (req.Stock > 0)
        {
            _db.StockTransactions.Add(new StockTransaction
            {
                Product    = product,
                Type       = TransactionType.StockIn,
                Quantity   = req.Stock,
                StockAfter = req.Stock,
                Note       = "Initial stock on creation",
                CreatedAt  = DateTime.UtcNow,
            });
        }

        await _db.SaveChangesAsync();
        await _db.Entry(product).Reference(p => p.Category).LoadAsync();
        return ToResponse(product);
    }

    // ── Update ────────────────────────────────────────────────────────
    public async Task<ProductResponse?> UpdateAsync(int id, UpdateProductRequest req)
    {
        var product = await _db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return null;

        if (!await _db.Categories.AnyAsync(c => c.Id == req.CategoryId))
            throw new ArgumentException($"Category {req.CategoryId} not found.");

        if (await _db.Products.AnyAsync(p => p.SKU == req.SKU && p.Id != id))
            throw new InvalidOperationException($"SKU '{req.SKU}' is used by another product.");

        product.Name        = req.Name;
        product.Description = req.Description;
        product.SKU         = req.SKU.ToUpper();
        product.Price       = req.Price;
        product.IsActive    = req.IsActive;
        product.CategoryId  = req.CategoryId;
        product.UpdatedAt   = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        await _db.Entry(product).Reference(p => p.Category).LoadAsync();
        return ToResponse(product);
    }

    // ── Delete ────────────────────────────────────────────────────────
    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return false;

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return true;
    }

    // ── Stock adjustment ──────────────────────────────────────────────
    public async Task<StockTransactionResponse?> AdjustStockAsync(int id, StockAdjustRequest req)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null) return null;

        int delta = req.Type == TransactionType.StockOut ? -req.Quantity : req.Quantity;

        if (product.Stock + delta < 0)
            throw new InvalidOperationException(
                $"Insufficient stock. Current: {product.Stock}, requested out: {req.Quantity}.");

        product.Stock     += delta;
        product.UpdatedAt  = DateTime.UtcNow;

        var tx = new StockTransaction
        {
            ProductId  = id,
            Type       = req.Type,
            Quantity   = delta,
            StockAfter = product.Stock,
            Note       = req.Note,
            CreatedAt  = DateTime.UtcNow,
        };

        _db.StockTransactions.Add(tx);
        await _db.SaveChangesAsync();

        return new StockTransactionResponse(tx.Id, tx.ProductId, product.Name,
            tx.Type, tx.Quantity, tx.StockAfter, tx.Note, tx.CreatedAt);
    }

    // ── Stock history ─────────────────────────────────────────────────
    public async Task<IEnumerable<StockTransactionResponse>> GetStockHistoryAsync(int id)
    {
        if (!await _db.Products.AnyAsync(p => p.Id == id)) return Enumerable.Empty<StockTransactionResponse>();

        return await _db.StockTransactions
            .Include(t => t.Product)
            .Where(t => t.ProductId == id)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new StockTransactionResponse(
                t.Id, t.ProductId, t.Product.Name,
                t.Type, t.Quantity, t.StockAfter, t.Note, t.CreatedAt))
            .ToListAsync();
    }

    // ── Low stock ─────────────────────────────────────────────────────
    public async Task<IEnumerable<ProductSummaryResponse>> GetLowStockAsync(int threshold)
    {
        return await _db.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.Stock <= threshold)
            .OrderBy(p => p.Stock)
            .Select(p => ToSummary(p))
            .ToListAsync();
    }

    // ── Mappers ───────────────────────────────────────────────────────
    private static ProductResponse ToResponse(Product p) => new(
        p.Id, p.Name, p.Description, p.SKU, p.Price, p.Stock,
        p.IsActive, p.CategoryId, p.Category.Name, p.CreatedAt, p.UpdatedAt);

    private static ProductSummaryResponse ToSummary(Product p) => new(
        p.Id, p.Name, p.SKU, p.Price, p.Stock, p.IsActive, p.Category.Name);
}