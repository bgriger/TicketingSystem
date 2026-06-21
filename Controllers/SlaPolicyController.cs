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
[Authorize(Roles = "Admin")]
public class SlaPoliciesController : ControllerBase
{
    private readonly AppDbContext _context;

    public SlaPoliciesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orgId = User.GetOrganizationId();

        var policies = await _context.SlaPolicies
            .Where(s => s.OrganizationId == orgId)
            .Select(s => new SlaPolicyResponse
            {
                Id = s.Id,
                Priority = s.Priority,
                ResolutionTimeMinutes = s.ResolutionTimeMinutes
            }).ToListAsync();

        return Ok(policies);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateSlaPolicyRequest request)
    {
        var orgId = User.GetOrganizationId();
        var policy = await _context.SlaPolicies
            .FirstOrDefaultAsync(s => s.Id == id && s.OrganizationId == orgId);
        if (policy == null) return NotFound();

        policy.Priority = request.Priority;
        policy.ResolutionTimeMinutes = request.ResolutionTimeMinutes;
        await _context.SaveChangesAsync();

        return Ok(new SlaPolicyResponse
        {
            Id = policy.Id,
            Priority = policy.Priority,
            ResolutionTimeMinutes = policy.ResolutionTimeMinutes
        });
    }
}