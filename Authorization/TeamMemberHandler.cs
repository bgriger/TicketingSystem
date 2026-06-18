// Authorization/TeamMemberHandler.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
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

        if (role == "Admin")
        {
            context.Succeed(requirement);
            return;
        }

        var ticket = await _context.Tickets.FindAsync(ticketId);
        if (ticket == null) return;

        switch (role)
        {
            case "Requester" when ticket.RequesterId.ToString() == userId:
                context.Succeed(requirement);
                break;
            case "Agent" when ticket.AssignedAgentId?.ToString() == userId:
                context.Succeed(requirement);
                break;
            case "TeamLead" when !string.IsNullOrEmpty(teamId):
                var team = await _context.Teams.FindAsync(int.Parse(teamId));
                if (team?.CategoryId == ticket.CategoryId)
                    context.Succeed(requirement);
                break;
        }
    }
}