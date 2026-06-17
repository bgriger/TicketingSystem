using Microsoft.EntityFrameworkCore;
using TicketingSystem.Data;

namespace TicketingSystem.Services;

public class SlaEscalationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SlaEscalationService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);

    public SlaEscalationService(IServiceScopeFactory scopeFactory, ILogger<SlaEscalationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAndEscalateTickets();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during SLA escalation check");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }
    }

    private async Task CheckAndEscalateTickets()
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var breachedTickets = await context.Tickets
            .Where(t => !t.IsEscalated
                        && t.SlaDeadline != null
                        && t.SlaDeadline < DateTime.UtcNow
                        && t.Status != "Resolved"
                        && t.Status != "Closed")
            .ToListAsync();

        if (breachedTickets.Count == 0) return;

        foreach (var ticket in breachedTickets)
        {
            ticket.IsEscalated = true;
            _logger.LogWarning("Ticket {TicketId} has breached its SLA deadline", ticket.Id);
        }

        await context.SaveChangesAsync();
        _logger.LogInformation("Escalated {Count} tickets", breachedTickets.Count);
    }
}