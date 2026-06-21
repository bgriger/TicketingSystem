using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TicketingSystem.Data;
using TicketingSystem.DTOs;
using TicketingSystem.Models;
using TicketingSystem.Services;
using TicketingSystem.Authorization;

namespace TicketingSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AuthService _authService;

    public UsersController(AppDbContext context, AuthService authService)
    {
        _context = context;
        _authService = authService;
    }

    [HttpPost]
    [Authorize(Roles = "Admin,TeamLead")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        var currentRole = User.GetRole();
        var currentTeamId = User.GetTeamId();
        var orgId = User.GetOrganizationId();

        if (request.Role != "Requester" && request.Role != "Admin" && request.TeamId == null)
            return BadRequest(new { message = "Team is required for this role" });

        if (request.TeamId != null &&
            !await _context.Teams.AnyAsync(t => t.Id == request.TeamId && t.OrganizationId == orgId))
            return BadRequest(new { message = "Team not found" });

        if (currentRole == "TeamLead")
        {
            if (request.Role != "Agent")
                return Forbid();
            if (request.TeamId != currentTeamId)
                return Forbid();
        }

        if (request.Role == "Admin")
        {
            var currentUserId = User.GetUserId();
            var currentUser = await _context.Users.FindAsync(currentUserId);
            if (currentUser == null || !currentUser.IsSuperAdmin)
                return Forbid();
        }

        if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            return Conflict(new { message = "Email already exists" });

        var tempPassword = Guid.NewGuid().ToString("N")[..12];

        var user = new User
        {
            OrganizationId = orgId,
            TeamId = request.TeamId,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            PasswordHash = _authService.HashPassword(tempPassword),
            Role = request.Role,
            MustChangePassword = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, new
        {
            user = new UserResponse
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                Role = user.Role,
                TeamId = user.TeamId,
                IsSuperAdmin = user.IsSuperAdmin
            },
            temporaryPassword = tempPassword
        });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeactivateUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null || user.OrganizationId != User.GetOrganizationId()) return NotFound();

        if (user.IsSuperAdmin)
            return Forbid();

        user.IsActive = false;
        user.SecurityStamp = Guid.NewGuid().ToString();
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetUser(int id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null || user.OrganizationId != User.GetOrganizationId()) return NotFound();

        return Ok(new UserResponse
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Role = user.Role,
            TeamId = user.TeamId,
            IsSuperAdmin = user.IsSuperAdmin
        });
    }

    [HttpGet]
    [Authorize(Roles = "Admin,TeamLead")]
    public async Task<IActionResult> GetAllUsers()
    {
        var currentRole = User.GetRole();
        var currentTeamId = User.GetTeamId();
        var orgId = User.GetOrganizationId();

        IQueryable<User> query = _context.Users
            .Where(u => u.IsActive && u.OrganizationId == orgId);

        if (currentRole == "TeamLead")
            query = query.Where(u => u.TeamId == currentTeamId);

        var users = await query.Select(u => new UserResponse
        {
            Id = u.Id,
            FirstName = u.FirstName,
            LastName = u.LastName,
            Email = u.Email,
            Role = u.Role,
            TeamId = u.TeamId,
            IsSuperAdmin = u.IsSuperAdmin
        }).ToListAsync();

        return Ok(users);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest request)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null || user.OrganizationId != User.GetOrganizationId()) return NotFound();

        if (user.IsSuperAdmin)
            return Forbid();

        if (request.TeamId != null &&
            !await _context.Teams.AnyAsync(t => t.Id == request.TeamId && t.OrganizationId == User.GetOrganizationId()))
            return BadRequest(new { message = "Team not found" });

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.Role = request.Role;
        user.TeamId = request.TeamId;
        user.SecurityStamp = Guid.NewGuid().ToString();

        await _context.SaveChangesAsync();

        return Ok(new UserResponse
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Role = user.Role,
            TeamId = user.TeamId,
            IsSuperAdmin = user.IsSuperAdmin
        });
    }

    [HttpGet("by-category/{categoryId}")]
    [Authorize(Roles = "Agent,TeamLead,Admin")]
    public async Task<IActionResult> GetUsersByCategory(int categoryId)
    {
        var orgId = User.GetOrganizationId();

        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == categoryId && c.OrganizationId == orgId);
        if (category == null || category.TeamId == null) return NotFound();

        var users = await _context.Users
            .Where(u => u.TeamId == category.TeamId && u.OrganizationId == orgId
                && (u.Role == "Agent" || u.Role == "TeamLead"))
            .Select(u => new UserResponse
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                Role = u.Role,
                TeamId = u.TeamId,
                IsSuperAdmin = u.IsSuperAdmin
            }).ToListAsync();

        return Ok(users);
    }
}