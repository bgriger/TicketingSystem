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
        var orgId = User.GetOrganizationId();

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Team name is required" });

        var names = request.CategoryNames
            .Select(n => n.Trim())
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .ToList();

        if (!names.Any())
            return BadRequest(new { message = "At least one category is required" });

        if (names.Select(n => n.ToLower()).Distinct().Count() != names.Count)
            return BadRequest(new { message = "Duplicate category names in request" });

        var existing = await _context.Categories
            .Where(c => c.OrganizationId == orgId && names.Contains(c.Name))
            .Select(c => c.Name)
            .ToListAsync();

        if (existing.Any())
            return Conflict(new { message = $"Category already exists: {string.Join(", ", existing)}" });

        var team = new Team
        {
            OrganizationId = orgId,
            Name = request.Name
        };
        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        var categories = names.Select(n => new Category
        {
            OrganizationId = orgId,
            Name = n,
            TeamId = team.Id
        }).ToList();

        _context.Categories.AddRange(categories);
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
        var currentRole = User.GetRole();
        var currentTeamId = User.GetTeamId();
        var orgId = User.GetOrganizationId();

        IQueryable<Team> query = _context.Teams.Where(t => t.OrganizationId == orgId);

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
        var currentRole = User.GetRole();
        var currentTeamId = User.GetTeamId();
        var orgId = User.GetOrganizationId();

        if (currentRole == "TeamLead" && id != currentTeamId)
            return Forbid();

        var team = await _context.Teams
            .Include(t => t.Categories)
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == id && t.OrganizationId == orgId);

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
    public async Task<IActionResult> UpdateTeam(int id, [FromBody] UpdateTeamRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Team name is required" });

        var orgId = User.GetOrganizationId();

        var team = await _context.Teams
            .Include(t => t.Categories)
            .FirstOrDefaultAsync(t => t.Id == id && t.OrganizationId == orgId);

        if (team == null) return NotFound();

        team.Name = request.Name;
        await _context.SaveChangesAsync();

        return Ok(new TeamResponse
        {
            Id = team.Id,
            Name = team.Name,
            CategoryIds = team.Categories.Select(c => c.Id).ToList(),
            CategoryNames = team.Categories.Select(c => c.Name).ToList(),
            MemberCount = await _context.Users.CountAsync(u => u.TeamId == team.Id)
        });
    }

    [HttpGet("with-categories")]
    public async Task<IActionResult> GetTeamsWithCategories()
    {
        var orgId = User.GetOrganizationId();

        var teams = await _context.Teams
            .Where(t => t.OrganizationId == orgId)
            .Include(t => t.Categories)
            .Select(t => new TeamResponse
            {
                Id = t.Id,
                Name = t.Name,
                CategoryIds = t.Categories.Where(c => c.IsAssignable).Select(c => c.Id).ToList(),
                CategoryNames = t.Categories.Where(c => c.IsAssignable).Select(c => c.Name).ToList(),
                MemberCount = t.Members.Count
            }).ToListAsync();

        return Ok(teams);
    }
}