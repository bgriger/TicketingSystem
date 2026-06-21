using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TicketingSystem.Data;

namespace TicketingSystem.Authorization;

public class TeamMemberHandler : AuthorizationHandler<TeamMemberRequirement, int>
{
    private readonly AppDbContext _context;

    public TeamMemberHandler(AppDbContext context)
    {
        _context = context;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        TeamMemberRequirement requirement,
        int ticketId)
    {
        var role = context.User.FindFirst(ClaimTypes.Role)?.Value;
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var teamId = context.User.FindFirst("TeamId")?.Value;
        var orgId = context.User.GetOrganizationId();

        var ticket = await _context.Tickets.FindAsync(ticketId);
        if (ticket == null) return;

        if (ticket.OrganizationId != orgId) return;

        if (role == "Admin")
        {
            context.Succeed(requirement);
            return;
        }

        switch (role)
        {
            case "Requester" when ticket.RequesterId.ToString() == userId:
                context.Succeed(requirement);
                break;
            case "Agent" when ticket.AssignedAgentId?.ToString() == userId:
                context.Succeed(requirement);
                break;
            case "TeamLead" when !string.IsNullOrEmpty(teamId):
                var teamCategoryIds = await _context.Categories
                    .Where(c => c.TeamId == int.Parse(teamId))
                    .Select(c => c.Id)
                    .ToListAsync();
                if (teamCategoryIds.Contains(ticket.CategoryId))
                    context.Succeed(requirement);
                break;
        }
    }
}
