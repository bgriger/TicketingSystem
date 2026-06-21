using TicketingSystem.Models;
using TicketingSystem.Services;

namespace TicketingSystem.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext context, AuthService authService)
    {
        if (context.Organizations.Any()) return;
        SeedData(context, authService);
    }

    public record DemoTicketTiming(
        string DemoKey,
        int CreatedOffsetMinutes,
        int SlaDurationMinutes,
        int? ResolvedOffsetMinutes
    );

    public static readonly DemoTicketTiming[] DemoTicketTimings =
    {
        new("wifi", -120, 480, null),
        new("laptop", -300, 240, null),
        new("license", -1440, 1440, null),
        new("vpn", -50, 60, null),
        new("monitor", -4320, 480, -2880),
        new("ac", -180, 480, null),
        new("coffee", -360, 1440, null),
        new("pipe", -5760, 240, -4320)
    };

    public static void ApplyTiming(Ticket ticket, DemoTicketTiming timing, DateTime now)
    {
        ticket.CreatedAt = now.AddMinutes(timing.CreatedOffsetMinutes);
        ticket.SlaDeadline = ticket.CreatedAt.AddMinutes(timing.SlaDurationMinutes);
        ticket.ResolvedAt = timing.ResolvedOffsetMinutes.HasValue
            ? now.AddMinutes(timing.ResolvedOffsetMinutes.Value)
            : null;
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
        var org = new Organization { Name = "Acme Corp", IsDemo = true };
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
            MustChangePassword = false,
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

        var ticketData =
            new (string DemoKey, string Title, int CategoryId, int? AgentId, string Status, string Priority, bool
                IsEscalated)[]
                {
                    ("wifi", "Can't connect to office WiFi", network.Id, null, "Open", "Medium", false),
                    ("laptop", "Laptop won't power on", hardware.Id, itAgent.Id, "Assigned", "High", false),
                    ("license", "Need access to design software license", software.Id, itAgent.Id, "Waiting", "Low",
                        false),
                    ("vpn", "VPN connection failing for remote work", network.Id, itAgent.Id, "InProgress", "Critical",
                        true),
                    ("monitor", "Monitor flickering", hardware.Id, itAgent.Id, "Resolved", "Medium", false),
                    ("ac", "AC not working in conference room B", maintenance.Id, null, "Open", "Medium", false),
                    ("coffee", "Out of coffee in the break room", supplies.Id, facAgent.Id, "Assigned", "Low", false),
                    ("pipe", "Leaking pipe under kitchen sink", maintenance.Id, facAgent.Id, "Resolved", "High", false)
                };

        var descriptions = new Dictionary<string, string>
        {
            ["wifi"] = "WiFi keeps dropping every few minutes on the 3rd floor.",
            ["laptop"] = "Pressed power button multiple times, no response, fully charged.",
            ["license"] = "Requesting a license seat for Figma for the new design hire.",
            ["vpn"] = "Getting a timeout error when trying to connect to the VPN from home.",
            ["monitor"] = "External monitor flickers intermittently, replaced cable already.",
            ["ac"] = "Room is uncomfortably warm, AC unit seems unresponsive.",
            ["coffee"] = "Coffee supply ran out, could use a restock soon.",
            ["pipe"] = "Noticed water pooling under the break room sink this morning."
        };

        var tickets = new List<Ticket>();
        foreach (var data in ticketData)
        {
            var timing = DemoTicketTimings.First(t => t.DemoKey == data.DemoKey);
            var ticket = new Ticket
            {
                OrganizationId = org.Id,
                CategoryId = data.CategoryId,
                RequesterId = requester.Id,
                DemoKey = data.DemoKey,
                Title = data.Title,
                Description = descriptions[data.DemoKey],
                Status = data.Status,
                Priority = data.Priority,
                AssignedAgentId = data.AgentId,
                IsEscalated = data.IsEscalated
            };
            ApplyTiming(ticket, timing, now);
            tickets.Add(ticket);
        }

        context.Tickets.AddRange(tickets);
        context.SaveChanges();

        // Comments — reference seeded tickets by DemoKey, demonstrate public + internal
        var vpnTicket = tickets.First(t => t.DemoKey == "vpn");
        var laptopTicket = tickets.First(t => t.DemoKey == "laptop");
        var wifiTicket = tickets.First(t => t.DemoKey == "wifi");

        var comments = new List<TicketComment>
        {
            new()
            {
                TicketId = vpnTicket.Id, AuthorId = requester.Id,
                Content = "This is blocking me from working remotely today — any update?",
                IsInternal = false, CreatedAt = now.AddMinutes(-40)
            },
            new()
            {
                TicketId = vpnTicket.Id, AuthorId = itAgent.Id,
                Content = "Looking into it now. Can you tell me which VPN client version you're on?",
                IsInternal = false, CreatedAt = now.AddMinutes(-30)
            },
            new()
            {
                TicketId = vpnTicket.Id, AuthorId = itAgent.Id,
                Content = "Escalating — looks like the auth server is rejecting tokens for the whole remote group, not just this user.",
                IsInternal = true, CreatedAt = now.AddMinutes(-25)
            },
            new()
            {
                TicketId = laptopTicket.Id, AuthorId = itAgent.Id,
                Content = "Tried a different charger, still no power light. Likely a board issue — ordering a replacement unit.",
                IsInternal = true, CreatedAt = now.AddMinutes(-120)
            },
            new()
            {
                TicketId = wifiTicket.Id, AuthorId = requester.Id,
                Content = "It seems worse near the south windows if that helps.",
                IsInternal = false, CreatedAt = now.AddMinutes(-90)
            }
        };

        context.TicketComments.AddRange(comments);
        context.SaveChanges();
    }
}