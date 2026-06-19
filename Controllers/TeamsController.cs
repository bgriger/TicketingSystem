using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TicketingSystem.Data;
using TicketingSystem.DTOs;
using TicketingSystem.Models;

namespace TicketingSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TeamsController : ControllerBase
{
    private readonly AppDbContext _context;

    public TeamsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateTeam([FromBody] CreateTeamRequest request)
    {
        if (!request.CategoryIds.Any())
            return BadRequest(new { message = "At least one category is required" });

        var categories = await _context.Categories
            .Where(c => request.CategoryIds.Contains(c.Id))
            .ToListAsync();

        if (categories.Count != request.CategoryIds.Count)
            return BadRequest(new { message = "One or more categories not found" });

        if (categories.Any(c => c.TeamId != null))
            return Conflict(new { message = "One or more categories are already assigned to a team" });

        var team = new Team
        {
            OrganizationId = 1,
            Name = request.Name
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        foreach (var category in categories)
            category.TeamId = team.Id;

        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTeam), new { id = team.Id }, new TeamResponse
        {
            Id = team.Id,
            Name = team.Name,
            CategoryIds = categories.Select(c => c.Id).ToList(),
            CategoryNames = categories.Select(c => c.Name).ToList(),
            MemberCount = 0
        });
    }

    [HttpGet]
    [Authorize(Roles = "Admin,TeamLead")]
    public async Task<IActionResult> GetAllTeams()
    {
        var currentRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentTeamId = int.TryParse(User.FindFirst("TeamId")?.Value, out var tid) ? tid : 0;

        IQueryable<Team> query = _context.Teams;

        if (currentRole == "TeamLead")
            query = query.Where(t => t.Id == currentTeamId);

        var teams = await query
            .Include(t => t.Categories)
            .Include(t => t.Members)
            .Select(t => new TeamResponse
            {
                Id = t.Id,
                Name = t.Name,
                CategoryIds = t.Categories.Select(c => c.Id).ToList(),
                CategoryNames = t.Categories.Select(c => c.Name).ToList(),
                MemberCount = t.Members.Count
            }).ToListAsync();

        return Ok(teams);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,TeamLead")]
    public async Task<IActionResult> GetTeam(int id)
    {
        var currentRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentTeamId = int.TryParse(User.FindFirst("TeamId")?.Value, out var tid) ? tid : 0;

        if (currentRole == "TeamLead" && id != currentTeamId)
            return Forbid();

        var team = await _context.Teams
            .Include(t => t.Categories)
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null) return NotFound();

        return Ok(new TeamResponse
        {
            Id = team.Id,
            Name = team.Name,
            CategoryIds = team.Categories.Select(c => c.Id).ToList(),
            CategoryNames = team.Categories.Select(c => c.Name).ToList(),
            MemberCount = team.Members.Count
        });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateTeam(int id, [FromBody] CreateTeamRequest request)
    {
        if (!request.CategoryIds.Any())
            return BadRequest(new { message = "At least one category is required" });

        var team = await _context.Teams
            .Include(t => t.Categories)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null) return NotFound();

        var newCategories = await _context.Categories
            .Where(c => request.CategoryIds.Contains(c.Id))
            .ToListAsync();

        if (newCategories.Count != request.CategoryIds.Count)
            return BadRequest(new { message = "One or more categories not found" });

        if (newCategories.Any(c => c.TeamId != null && c.TeamId != id))
            return Conflict(new { message = "One or more categories are already assigned to another team" });

        // Unassign removed categories
        foreach (var cat in team.Categories.Where(c => !request.CategoryIds.Contains(c.Id)))
            cat.TeamId = null;

        // Assign new categories
        foreach (var cat in newCategories)
            cat.TeamId = team.Id;

        team.Name = request.Name;
        await _context.SaveChangesAsync();

        return Ok(new TeamResponse
        {
            Id = team.Id,
            Name = team.Name,
            CategoryIds = newCategories.Select(c => c.Id).ToList(),
            CategoryNames = newCategories.Select(c => c.Name).ToList(),
            MemberCount = await _context.Users.CountAsync(u => u.TeamId == team.Id)
        });
    }
}