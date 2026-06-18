using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketingSystem.Data;
using TicketingSystem.DTOs;
using TicketingSystem.Models;

namespace TicketingSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CategoriesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest request)
    {
        if (await _context.Categories.AnyAsync(c => c.Name == request.Name))
            return Conflict(new { message = "Category already exists" });

        var category = new Category
        {
            OrganizationId = 1,
            Name = request.Name
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCategory), new { id = category.Id }, new CategoryResponse
        {
            Id = category.Id,
            Name = category.Name
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAllCategories([FromQuery] bool? assignableOnly)
    {
        IQueryable<Category> query = _context.Categories;

        if (assignableOnly == true)
            query = query.Where(c => c.IsAssignable);

        var categories = await query
            .Select(c => new CategoryResponse
            {
                Id = c.Id,
                Name = c.Name
            }).ToListAsync();

        return Ok(categories);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetCategory(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null) return NotFound();

        return Ok(new CategoryResponse
        {
            Id = category.Id,
            Name = category.Name
        });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateCategory(int id, [FromBody] CreateCategoryRequest request)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null) return NotFound();

        if (await _context.Categories.AnyAsync(c => c.Name == request.Name && c.Id != id))
            return Conflict(new { message = "Category already exists" });

        category.Name = request.Name;
        await _context.SaveChangesAsync();

        return Ok(new CategoryResponse
        {
            Id = category.Id,
            Name = category.Name
        });
    }
}