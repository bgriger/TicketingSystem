using TicketingSystem.Data;

namespace TicketingSystem.Middleware;

public class DemoWriteBlockMiddleware
{
    private readonly RequestDelegate _next;
    private static readonly string[] BlockedMethods = { "POST", "PUT", "DELETE", "PATCH" };

    public DemoWriteBlockMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
    {
        var path = context.Request.Path.Value ?? "";

        if (BlockedMethods.Contains(context.Request.Method)
            && context.User.Identity?.IsAuthenticated == true
            && !path.StartsWith("/api/Auth", StringComparison.OrdinalIgnoreCase))
        {
            var orgIdClaim = context.User.FindFirst("OrganizationId")?.Value;
            if (int.TryParse(orgIdClaim, out var orgId))
            {
                var org = await dbContext.Organizations.FindAsync(orgId);
                if (org != null && org.IsDemo)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new
                    {
                        message = "This is a live demo — saving is disabled. Feel free to explore!"
                    });
                    return;
                }
            }
        }

        await _next(context);
    }
}