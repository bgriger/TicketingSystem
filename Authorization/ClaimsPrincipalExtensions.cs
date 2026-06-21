using System.Security.Claims;

namespace TicketingSystem.Authorization;

public static class ClaimsPrincipalExtensions
{
    public static int GetOrganizationId(this ClaimsPrincipal user)
    {
        return int.TryParse(user.FindFirst("OrganizationId")?.Value, out var oid) ? oid : 0;
    }

    public static int GetUserId(this ClaimsPrincipal user)
    {
        return int.TryParse(user.FindFirst(ClaimsIdentity.DefaultNameClaimType)?.Value, out var uid) ? uid : 0;
    }

    public static int? GetTeamId(this ClaimsPrincipal user)
    {
        return int.TryParse(user.FindFirst("TeamId")?.Value, out var tid) ? tid : null;
    }

    public static string? GetRole(this ClaimsPrincipal user)
    {
        return user.FindFirst(ClaimTypes.Role)?.Value;
    }
}