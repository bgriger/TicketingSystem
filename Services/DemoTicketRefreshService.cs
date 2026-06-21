using Microsoft.EntityFrameworkCore;
using TicketingSystem.Data;

namespace TicketingSystem.Services;

public class DemoTicketRefreshService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;

    public DemoTicketRefreshService(IServiceProvider serviceProvider)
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

                var demoOrg = await context.Organizations
                    .FirstOrDefaultAsync(o => o.IsDemo, stoppingToken);

                if (demoOrg != null)
                {
                    var demoTickets = await context.Tickets
                        .Where(t => t.OrganizationId == demoOrg.Id && t.DemoKey != null)
                        .ToListAsync(stoppingToken);
                    
                    var now = DateTime.UtcNow;

                    foreach (var ticket in demoTickets)
                    {
                        var timing = DbSeeder.DemoTicketTimings
                            .FirstOrDefault(t => t.DemoKey == ticket.DemoKey);
                        if (timing != null)
                        {
                            DbSeeder.ApplyTiming(ticket, timing, now);
                            ticket.IsEscalated = false;
                        }
                    }

                    await context.SaveChangesAsync(stoppingToken);
                }
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}