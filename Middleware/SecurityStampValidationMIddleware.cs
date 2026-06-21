// Middleware/SecurityStampValidationMiddleware.cs
using System.Security.Claims;
using TicketingSystem.Data;

namespace TicketingSystem.Middleware;

public class SecurityStampValidationMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityStampValidationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var userId = int.TryParse(
                context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : 0;
            var tokenStamp = context.User.FindFirst("SecurityStamp")?.Value;

            var user = await dbContext.Users.FindAsync(userId);

            if (user == null || !user.IsActive || user.SecurityStamp != tokenStamp)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { message = "Session expired. Please log in again." });
                return;
            }
        }

        await _next(context);
    }
}