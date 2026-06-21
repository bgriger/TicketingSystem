using TicketingSystem.Models;
using TicketingSystem.Services;

namespace TicketingSystem.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext context, AuthService authService)
    {
        if (!context.DemoSessions.Any())
        {
            context.DemoSessions.Add(new DemoSession { IsActive = false, ExpiresAt = null });
            context.SaveChanges();
        }

        if (context.Organizations.Any()) return;

        SeedData(context, authService);
    }

    public static void ResetAndReseed(AppDbContext context, AuthService authService)
    {
        context.TicketComments.RemoveRange(context.TicketComments);
        context.Tickets.RemoveRange(context.Tickets);
        context.Users.RemoveRange(context.Users);
        context.Categories.RemoveRange(context.Categories);
        context.Teams.RemoveRange(context.Teams);
        context.SlaPolicies.RemoveRange(context.SlaPolicies);
        context.Organizations.RemoveRange(context.Organizations);
        context.SaveChanges();

        SeedData(context, authService);
    }

    private static void SeedData(AppDbContext context, AuthService authService)
    {
        var org = new Organization { Name = "Acme Corp" };
        context.Organizations.Add(org);
        context.SaveChanges();

        // Categories
        var network = new Category { OrganizationId = org.Id, Name = "Network" };
        var hardware = new Category { OrganizationId = org.Id, Name = "Hardware" };
        var software = new Category { OrganizationId = org.Id, Name = "Software" };
        var maintenance = new Category { OrganizationId = org.Id, Name = "Maintenance" };
        var supplies = new Category { OrganizationId = org.Id, Name = "Supplies" };
        context.Categories.AddRange(network, hardware, software, maintenance, supplies);
        context.SaveChanges();

        // Teams
        var itTeam = new Team { OrganizationId = org.Id, Name = "IT Support" };
        var facilitiesTeam = new Team { OrganizationId = org.Id, Name = "Facilities" };
        context.Teams.AddRange(itTeam, facilitiesTeam);
        context.SaveChanges();

        network.TeamId = itTeam.Id;
        hardware.TeamId = itTeam.Id;
        software.TeamId = itTeam.Id;
        maintenance.TeamId = facilitiesTeam.Id;
        supplies.TeamId = facilitiesTeam.Id;
        context.SaveChanges();

        // Users
        var demoPassword = authService.HashPassword("DemoPass123!");

        var admin = new User
        {
            OrganizationId = org.Id,
            TeamId = null,
            FirstName = "System",
            LastName = "Admin",
            Email = "admin@acme.com",
            PasswordHash = authService.HashPassword("TempPassword123!"),
            Role = "Admin",
            MustChangePassword = true,
            IsSuperAdmin = true
        };

        var itLead = new User
        {
            OrganizationId = org.Id,
            TeamId = itTeam.Id,
            FirstName = "Dana",
            LastName = "Reyes",
            Email = "itlead@acme.com",
            PasswordHash = demoPassword,
            Role = "TeamLead",
            MustChangePassword = false
        };

        var itAgent = new User
        {
            OrganizationId = org.Id,
            TeamId = itTeam.Id,
            FirstName = "Sam",
            LastName = "Park",
            Email = "itagent@acme.com",
            PasswordHash = demoPassword,
            Role = "Agent",
            MustChangePassword = false
        };

        var facLead = new User
        {
            OrganizationId = org.Id,
            TeamId = facilitiesTeam.Id,
            FirstName = "Morgan",
            LastName = "Lee",
            Email = "faclead@acme.com",
            PasswordHash = demoPassword,
            Role = "TeamLead",
            MustChangePassword = false
        };

        var facAgent = new User
        {
            OrganizationId = org.Id,
            TeamId = facilitiesTeam.Id,
            FirstName = "Jordan",
            LastName = "Blake",
            Email = "facagent@acme.com",
            PasswordHash = demoPassword,
            Role = "Agent",
            MustChangePassword = false
        };

        var requester = new User
        {
            OrganizationId = org.Id,
            TeamId = null,
            FirstName = "Casey",
            LastName = "Nguyen",
            Email = "requester@acme.com",
            PasswordHash = demoPassword,
            Role = "Requester",
            MustChangePassword = false
        };

        context.Users.AddRange(admin, itLead, itAgent, facLead, facAgent, requester);
        context.SaveChanges();

        // SLA Policies
        var policies = new List<SlaPolicy>
        {
            new() { OrganizationId = org.Id, Priority = "Critical", ResolutionTimeMinutes = 60 },
            new() { OrganizationId = org.Id, Priority = "High", ResolutionTimeMinutes = 240 },
            new() { OrganizationId = org.Id, Priority = "Medium", ResolutionTimeMinutes = 480 },
            new() { OrganizationId = org.Id, Priority = "Low", ResolutionTimeMinutes = 1440 }
        };
        context.SlaPolicies.AddRange(policies);
        context.SaveChanges();

        // Tickets
        var now = DateTime.UtcNow;

        var tickets = new List<Ticket>
        {
            new()
            {
                OrganizationId = org.Id, CategoryId = network.Id, RequesterId = requester.Id,
                Title = "Can't connect to office WiFi",
                Description = "WiFi keeps dropping every few minutes on the 3rd floor.",
                Status = "Open", Priority = "Medium", CreatedAt = now.AddHours(-2),
                SlaDeadline = now.AddHours(-2).AddMinutes(480)
            },
            new()
            {
                OrganizationId = org.Id, CategoryId = hardware.Id, RequesterId = requester.Id,
                Title = "Laptop won't power on",
                Description = "Pressed power button multiple times, no response, fully charged.",
                Status = "Assigned", Priority = "High", AssignedAgentId = itAgent.Id, CreatedAt = now.AddHours(-5),
                SlaDeadline = now.AddHours(-5).AddMinutes(240)
            },
            new()
            {
                OrganizationId = org.Id, CategoryId = software.Id, RequesterId = requester.Id,
                Title = "Need access to design software license",
                Description = "Requesting a license seat for Figma for the new design hire.",
                Status = "Waiting", Priority = "Low", AssignedAgentId = itAgent.Id, CreatedAt = now.AddDays(-1),
                SlaDeadline = now.AddDays(-1).AddMinutes(1440)
            },
            new()
            {
                OrganizationId = org.Id, CategoryId = network.Id, RequesterId = requester.Id,
                Title = "VPN connection failing for remote work",
                Description = "Getting a timeout error when trying to connect to the VPN from home.",
                Status = "InProgress", Priority = "Critical", AssignedAgentId = itAgent.Id,
                CreatedAt = now.AddMinutes(-50),
                SlaDeadline = now.AddMinutes(-50).AddMinutes(60), IsEscalated = true
            },
            new()
            {
                OrganizationId = org.Id, CategoryId = hardware.Id, RequesterId = requester.Id,
                Title = "Monitor flickering",
                Description = "External monitor flickers intermittently, replaced cable already.",
                Status = "Resolved", Priority = "Medium", AssignedAgentId = itAgent.Id, CreatedAt = now.AddDays(-3),
                SlaDeadline = now.AddDays(-3).AddMinutes(480), ResolvedAt = now.AddDays(-2)
            },
            new()
            {
                OrganizationId = org.Id, CategoryId = maintenance.Id, RequesterId = requester.Id,
                Title = "AC not working in conference room B",
                Description = "Room is uncomfortably warm, AC unit seems unresponsive.",
                Status = "Open", Priority = "Medium", CreatedAt = now.AddHours(-3),
                SlaDeadline = now.AddHours(-3).AddMinutes(480)
            },
            new()
            {
                OrganizationId = org.Id, CategoryId = supplies.Id, RequesterId = requester.Id,
                Title = "Out of coffee in the break room",
                Description = "Coffee supply ran out, could use a restock soon.",
                Status = "Assigned", Priority = "Low", AssignedAgentId = facAgent.Id, CreatedAt = now.AddHours(-6),
                SlaDeadline = now.AddHours(-6).AddMinutes(1440)
            },
            new()
            {
                OrganizationId = org.Id, CategoryId = maintenance.Id, RequesterId = requester.Id,
                Title = "Leaking pipe under kitchen sink",
                Description = "Noticed water pooling under the break room sink this morning.",
                Status = "Resolved", Priority = "High", AssignedAgentId = facAgent.Id, CreatedAt = now.AddDays(-4),
                SlaDeadline = now.AddDays(-4).AddMinutes(240), ResolvedAt = now.AddDays(-3)
            }
        };

        context.Tickets.AddRange(tickets);
        context.SaveChanges();
    }
}