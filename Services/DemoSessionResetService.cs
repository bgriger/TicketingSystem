using Microsoft.EntityFrameworkCore;
using TicketingSystem.Data;

namespace TicketingSystem.Services;

public class DemoSessionResetService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;

    public DemoSessionResetService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var authService = scope.ServiceProvider.GetRequiredService<AuthService>();

                var session = await context.DemoSessions.FirstAsync(stoppingToken);

                if (session.IsActive && session.ExpiresAt <= DateTime.UtcNow)
                {
                    DbSeeder.ResetAndReseed(context, authService);

                    session.IsActive = false;
                    session.ExpiresAt = null;
                    await context.SaveChangesAsync(stoppingToken);
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}