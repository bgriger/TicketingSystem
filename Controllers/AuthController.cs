// Controllers/AuthController.cs

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketingSystem.Data;
using TicketingSystem.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using TicketingSystem.DTOs;
using TicketingSystem.Models;


namespace TicketingSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly AuthService _authService;

    private static readonly string[] DemoAccountEmails = new[]
    {
        "admin@acme.com",
        "itlead@acme.com",
        "itagent@acme.com",
        "faclead@acme.com",
        "facagent@acme.com",
        "requester@acme.com"
    };

    public AuthController(AppDbContext context, AuthService authService)
    {
        _context = context;
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (request.IsDemoEntry)
        {
            var session = await _context.DemoSessions.FirstAsync();
            if (session.IsActive && session.ExpiresAt > DateTime.UtcNow)
            {
                return Conflict(new
                {
                    message = "Demo is currently in use.",
                    expiresAt = session.ExpiresAt
                });
            }
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null || !user.IsActive || !_authService.VerifyPassword(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password" });

        if (request.IsDemoEntry)
        {
            var session = await _context.DemoSessions.FirstAsync();
            session.IsActive = true;
            session.ExpiresAt = DateTime.UtcNow.AddMinutes(10);
            await _context.SaveChangesAsync();
        }

        var token = _authService.GenerateToken(user);

        return Ok(new
        {
            token,
            mustChangePassword = user.MustChangePassword,
            demoExpiresAt = request.IsDemoEntry ? (DateTime?)DateTime.UtcNow.AddMinutes(10) : null
        });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var user = await _context.Users.FindAsync(userId);

        if (user == null)
            return NotFound();

        if (!user.MustChangePassword)
        {
            if (string.IsNullOrEmpty(request.CurrentPassword))
                return BadRequest(new { message = "Current password is required" });

            if (!_authService.VerifyPassword(request.CurrentPassword, user.PasswordHash))
                return BadRequest(new { message = "Current password is incorrect" });
        }

        var passwordError = _authService.ValidatePassword(request.NewPassword);
        if (passwordError != null)
            return BadRequest(new { message = passwordError });

        user.PasswordHash = _authService.HashPassword(request.NewPassword);
        user.MustChangePassword = false;
        await _context.SaveChangesAsync();

        var token = _authService.GenerateToken(user);

        return Ok(new { token });
    }

    [HttpPost("switch-role")]
    [Authorize]
    public async Task<IActionResult> SwitchRole([FromBody] SwitchRoleRequest request)
    {
        if (!DemoAccountEmails.Contains(request.Email))
            return Forbid();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (user == null || !user.IsActive)
            return NotFound();

        var token = _authService.GenerateToken(user);

        return Ok(new
        {
            token,
            mustChangePassword = user.MustChangePassword
        });
    }

    // in AuthController.cs

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.OrganizationName))
            return BadRequest(new { message = "Organization name is required" });

        if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            return Conflict(new { message = "Email already exists" });

        var passwordError = _authService.ValidatePassword(request.Password);
        if (passwordError != null)
            return BadRequest(new { message = passwordError });

        var org = new Organization { Name = request.OrganizationName.Trim() };
        _context.Organizations.Add(org);
        await _context.SaveChangesAsync();

        var category = new Category { OrganizationId = org.Id, Name = "General" };
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        var team = new Team { OrganizationId = org.Id, Name = "General" };
        _context.Teams.Add(team);
        await _context.SaveChangesAsync();

        category.TeamId = team.Id;
        await _context.SaveChangesAsync();

        var admin = new User
        {
            OrganizationId = org.Id,
            TeamId = null,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            PasswordHash = _authService.HashPassword(request.Password),
            Role = "Admin",
            MustChangePassword = false,
            IsSuperAdmin = true
        };
        _context.Users.Add(admin);
        await _context.SaveChangesAsync();

        var policies = new List<SlaPolicy>
        {
            new() { OrganizationId = org.Id, Priority = "Critical", ResolutionTimeMinutes = 60 },
            new() { OrganizationId = org.Id, Priority = "High", ResolutionTimeMinutes = 240 },
            new() { OrganizationId = org.Id, Priority = "Medium", ResolutionTimeMinutes = 480 },
            new() { OrganizationId = org.Id, Priority = "Low", ResolutionTimeMinutes = 1440 }
        };
        _context.SlaPolicies.AddRange(policies);
        await _context.SaveChangesAsync();

        var token = _authService.GenerateToken(admin);

        return Ok(new { token, mustChangePassword = admin.MustChangePassword });
    }
}