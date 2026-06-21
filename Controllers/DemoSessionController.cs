using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketingSystem.Data;

namespace TicketingSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DemoSessionController : ControllerBase
{
    private readonly AppDbContext _context;

    public DemoSessionController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus()
    {
        var session = await _context.DemoSessions.FirstAsync();

        var isActive = session.IsActive && session.ExpiresAt > DateTime.UtcNow;

        return Ok(new
        {
            isActive,
            expiresAt = isActive ? session.ExpiresAt : null
        });
    }
}