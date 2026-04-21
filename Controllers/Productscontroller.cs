using Microsoft.AspNetCore.Mvc;
using ProductCatalog.DTOs;
using ProductCatalog.Services;

namespace ProductCatalog.Controllers;

/// <summary>Manage products, search, sort, and stock</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _svc;
    public ProductsController(IProductService svc) => _svc = svc;

    /// <summary>
    /// Search and list products with filtering, sorting, and pagination.
    /// </summary>
    /// <remarks>
    /// **Filtering:**
    /// - `search` — matches name, SKU, or description (case-insensitive)
    /// - `categoryId` — filter by category
    /// - `isActive` — true/false
    /// - `minPrice` / `maxPrice` — price range
    /// - `lowStockThreshold` — only items at or below this stock level
    ///
    /// **Sorting** (prefix with `-` for descending):
    /// - `name` (default), `-name`
    /// - `price`, `-price`
    /// - `stock`, `-stock`
    /// - `created`, `-created`
    /// </remarks>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ProductSummaryResponse>), 200)]
    public async Task<IActionResult> GetAll([FromQuery] ProductQueryParams query) =>
        Ok(await _svc.GetProductsAsync(query));

    /// <summary>Get full details of a single product</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProductResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(int id)
    {
        var p = await _svc.GetByIdAsync(id);
        return p is null ? NotFound(new { message = $"Product {id} not found." }) : Ok(p);
    }

    /// <summary>Create a new product</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ProductResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest req)
    {
        try
        {
            var p = await _svc.CreateAsync(req);
            return CreatedAtAction(nameof(GetById), new { id = p.Id }, p);
        }
        catch (ArgumentException ex)      { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    /// <summary>Update product details (does not change stock — use /stock endpoint)</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ProductResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequest req)
    {
        try
        {
            var p = await _svc.UpdateAsync(id, req);
            return p is null ? NotFound(new { message = $"Product {id} not found." }) : Ok(p);
        }
        catch (ArgumentException ex)      { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    /// <summary>Delete a product and its stock history</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _svc.DeleteAsync(id);
        return deleted ? NoContent() : NotFound(new { message = $"Product {id} not found." });
    }

    // ── Stock endpoints ───────────────────────────────────────────────

    /// <summary>
    /// Adjust stock for a product.
    /// Use StockIn to add units, StockOut to remove, Adjustment for corrections.
    /// </summary>
    [HttpPost("{id:int}/stock")]
    [ProducesResponseType(typeof(StockTransactionResponse), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> AdjustStock(int id, [FromBody] StockAdjustRequest req)
    {
        try
        {
            var tx = await _svc.AdjustStockAsync(id, req);
            return tx is null
                ? NotFound(new { message = $"Product {id} not found." })
                : Ok(tx);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>Get the full stock transaction history for a product</summary>
    [HttpGet("{id:int}/stock/history")]
    [ProducesResponseType(typeof(IEnumerable<StockTransactionResponse>), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetStockHistory(int id)
    {
        var history = await _svc.GetStockHistoryAsync(id);
        return Ok(history);
    }

    /// <summary>Get all active products at or below the given stock threshold</summary>
    [HttpGet("low-stock")]
    [ProducesResponseType(typeof(IEnumerable<ProductSummaryResponse>), 200)]
    public async Task<IActionResult> GetLowStock([FromQuery] int threshold = 10) =>
        Ok(await _svc.GetLowStockAsync(threshold));
}