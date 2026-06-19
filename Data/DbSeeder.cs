// Data/DbSeeder.cs

using TicketingSystem.Models;
using TicketingSystem.Services;

namespace TicketingSystem.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext context, AuthService authService)
    {
        if (context.Organizations.Any()) return;

        var org = new Organization { Name = "Acme Corp" };
        context.Organizations.Add(org);
        context.SaveChanges();

        var itCategory = new Category { OrganizationId = org.Id, Name = "IT" };
        context.Categories.Add(itCategory);
        context.SaveChanges();

        var itTeam = new Team { OrganizationId = org.Id, Name = "IT Support" };
        context.Teams.Add(itTeam);
        context.SaveChanges();

        itCategory.TeamId = itTeam.Id;
        context.SaveChanges();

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
        context.Users.Add(admin);
        context.SaveChanges();

        var policies = new List<SlaPolicy>
        {
            new() { OrganizationId = org.Id, Priority = "Critical", ResolutionTimeMinutes = 60 },
            new() { OrganizationId = org.Id, Priority = "High", ResolutionTimeMinutes = 240 },
            new() { OrganizationId = org.Id, Priority = "Medium", ResolutionTimeMinutes = 480 },
            new() { OrganizationId = org.Id, Priority = "Low", ResolutionTimeMinutes = 1440 }
        };
        context.SlaPolicies.AddRange(policies);
        context.SaveChanges();
    }
}