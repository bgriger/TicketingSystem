using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketingSystem.Data;
using TicketingSystem.DTOs;
using TicketingSystem.Models;
using TicketingSystem.Authorization;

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
        var orgId = User.GetOrganizationId();

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Category name is required" });

        if (!await _context.Teams.AnyAsync(t => t.Id == request.TeamId && t.OrganizationId == orgId))
            return BadRequest(new { message = "Team not found" });

        if (await _context.Categories.AnyAsync(c => c.Name == request.Name && c.OrganizationId == orgId))
            return Conflict(new { message = "Category already exists" });

        var category = new Category
        {
            OrganizationId = orgId,
            Name = request.Name.Trim(),
            TeamId = request.TeamId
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
        var orgId = User.GetOrganizationId();

        IQueryable<Category> query = _context.Categories.Where(c => c.OrganizationId == orgId);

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
        var orgId = User.GetOrganizationId();
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.OrganizationId == orgId);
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
        var orgId = User.GetOrganizationId();
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.OrganizationId == orgId);
        if (category == null) return NotFound();

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Category name is required" });

        if (await _context.Categories.AnyAsync(c => c.Name == request.Name && c.Id != id && c.OrganizationId == orgId))
            return Conflict(new { message = "Category already exists" });

        category.Name = request.Name.Trim();
        await _context.SaveChangesAsync();

        return Ok(new CategoryResponse
        {
            Id = category.Id,
            Name = category.Name
        });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var orgId = User.GetOrganizationId();
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.OrganizationId == orgId);
        if (category == null) return NotFound();

        if (await _context.Tickets.AnyAsync(t => t.CategoryId == id))
            return Conflict(new { message = "Cannot delete a category that has tickets" });

        var team = await _context.Teams
            .Include(t => t.Categories)
            .FirstOrDefaultAsync(t => t.Id == category.TeamId);

        if (team != null && team.Categories.Count == 1)
            return Conflict(new { message = "Cannot delete a team's only category" });

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}