// Controllers/TeamsController.cs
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
        if (!await _context.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return BadRequest(new { message = "Category not found" });

        if (await _context.Teams.AnyAsync(t => t.CategoryId == request.CategoryId))
            return Conflict(new { message = "A team is already assigned to this category" });

        var team = new Team
        {
            OrganizationId = 1,
            Name = request.Name,
            CategoryId = request.CategoryId
        };

        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTeam), new { id = team.Id }, new TeamResponse
        {
            Id = team.Id,
            Name = team.Name,
            CategoryId = team.CategoryId,
            CategoryName = (await _context.Categories.FindAsync(team.CategoryId))!.Name,
            MemberCount = 0
        });
    }

    [HttpGet]
    [Authorize(Roles = "Admin,TeamLead")]
    public async Task<IActionResult> GetAllTeams()
    {
        var currentRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentTeamId = User.FindFirst("TeamId")?.Value;

        IQueryable<Team> query = _context.Teams;

        if (currentRole == "TeamLead")
            query = query.Where(t => t.Id.ToString() == currentTeamId);

        var teams = await query.Select(t => new TeamResponse
        {
            Id = t.Id,
            Name = t.Name,
            CategoryId = t.CategoryId,
            CategoryName = t.Category.Name,
            MemberCount = t.Members.Count
        }).ToListAsync();

        return Ok(teams);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,TeamLead")]
    public async Task<IActionResult> GetTeam(int id)
    {
        var team = await _context.Teams
            .Include(t => t.Category)
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null) return NotFound();

        var currentRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentTeamId = User.FindFirst("TeamId")?.Value;

        if (currentRole == "TeamLead" && team.Id.ToString() != currentTeamId)
            return Forbid();

        return Ok(new TeamResponse
        {
            Id = team.Id,
            Name = team.Name,
            CategoryId = team.CategoryId,
            CategoryName = team.Category.Name,
            MemberCount = team.Members.Count
        });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateTeam(int id, [FromBody] CreateTeamRequest request)
    {
        var team = await _context.Teams
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (team == null) return NotFound();

        if (request.CategoryId != team.CategoryId)
        {
            if (!await _context.Categories.AnyAsync(c => c.Id == request.CategoryId))
                return BadRequest(new { message = "Category not found" });

            if (await _context.Teams.AnyAsync(t => t.CategoryId == request.CategoryId && t.Id != id))
                return Conflict(new { message = "A team is already assigned to this category" });
        }

        team.Name = request.Name;
        team.CategoryId = request.CategoryId;
        await _context.SaveChangesAsync();

        return Ok(new TeamResponse
        {
            Id = team.Id,
            Name = team.Name,
            CategoryId = team.CategoryId,
            CategoryName = (await _context.Categories.FindAsync(team.CategoryId))!.Name,
            MemberCount = await _context.Users.CountAsync(u => u.TeamId == team.Id)
        });
    }
}