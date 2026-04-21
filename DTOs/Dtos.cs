using System.ComponentModel.DataAnnotations;
using ProductCatalog.Models;

namespace ProductCatalog.DTOs;

// ── Category ──────────────────────────────────────────────────────────────

public record CategoryResponse(
    int Id,
    string Name,
    string? Description,
    int ProductCount,
    DateTime CreatedAt
);

public record CreateCategoryRequest(
    [Required, StringLength(100)] string Name,
    [StringLength(500)] string? Description
);

public record UpdateCategoryRequest(
    [Required, StringLength(100)] string Name,
    [StringLength(500)] string? Description
);

// ── Product ───────────────────────────────────────────────────────────────

public record ProductResponse(
    int Id,
    string Name,
    string? Description,
    string SKU,
    decimal Price,
    int Stock,
    bool IsActive,
    int CategoryId,
    string CategoryName,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record ProductSummaryResponse(
    int Id,
    string Name,
    string SKU,
    decimal Price,
    int Stock,
    bool IsActive,
    string CategoryName
);

public record CreateProductRequest(
    [Required, StringLength(200)] string Name,
    [StringLength(1000)] string? Description,
    [Required, StringLength(50)] string SKU,
    [Range(0, 999999.99)] decimal Price,
    [Range(0, int.MaxValue)] int Stock,
    bool IsActive,
    [Required] int CategoryId
);

public record UpdateProductRequest(
    [Required, StringLength(200)] string Name,
    [StringLength(1000)] string? Description,
    [Required, StringLength(50)] string SKU,
    [Range(0, 999999.99)] decimal Price,
    bool IsActive,
    [Required] int CategoryId
);

// ── Stock ─────────────────────────────────────────────────────────────────

public record StockAdjustRequest(
    TransactionType Type,
    [Range(1, int.MaxValue)] int Quantity,
    string? Note
);

public record StockTransactionResponse(
    int Id,
    int ProductId,
    string ProductName,
    TransactionType Type,
    int Quantity,
    int StockAfter,
    string? Note,
    DateTime CreatedAt
);

// ── Shared ────────────────────────────────────────────────────────────────

/// <summary>Generic paged response wrapper</summary>
public record PagedResponse<T>(
    IEnumerable<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages
);

public record ProductQueryParams
{
    /// <summary>Search by name, description, or SKU</summary>
    public string? Search { get; init; }

    /// <summary>Filter by category ID</summary>
    public int? CategoryId { get; init; }

    /// <summary>Filter by active status</summary>
    public bool? IsActive { get; init; }

    /// <summary>Minimum price</summary>
    public decimal? MinPrice { get; init; }

    /// <summary>Maximum price</summary>
    public decimal? MaxPrice { get; init; }

    /// <summary>Only show low-stock items (stock &lt;= threshold)</summary>
    public int? LowStockThreshold { get; init; }

    /// <summary>name | price | stock | created. Prefix with - for descending: -price</summary>
    public string SortBy { get; init; } = "name";

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}