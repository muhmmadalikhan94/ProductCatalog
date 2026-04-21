using Microsoft.AspNetCore.Mvc;
using ProductCatalog.DTOs;
using ProductCatalog.Services;

namespace ProductCatalog.Controllers;

/// <summary>Manage product categories</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _svc;
    public CategoriesController(ICategoryService svc) => _svc = svc;

    /// <summary>Get all categories with product counts</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CategoryResponse>), 200)]
    public async Task<IActionResult> GetAll() =>
        Ok(await _svc.GetAllAsync());

    /// <summary>Get a single category by ID</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CategoryResponse), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(int id)
    {
        var cat = await _svc.GetByIdAsync(id);
        return cat is null ? NotFound(new { message = $"Category {id} not found." }) : Ok(cat);
    }

    /// <summary>Create a new category</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CategoryResponse), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest req)
    {
        try
        {
            var cat = await _svc.CreateAsync(req);
            return CreatedAtAction(nameof(GetById), new { id = cat.Id }, cat);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>Update an existing category</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CategoryResponse), 200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryRequest req)
    {
        try
        {
            var cat = await _svc.UpdateAsync(id, req);
            return cat is null ? NotFound(new { message = $"Category {id} not found." }) : Ok(cat);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>Delete a category (only if it has no products)</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _svc.DeleteAsync(id);
        if (error != null) return Conflict(new { message = error });
        return success ? NoContent() : NotFound(new { message = $"Category {id} not found." });
    }
}