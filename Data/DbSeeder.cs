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

        var category = new Category { OrganizationId = org.Id, Name = "IT" };
        context.Categories.Add(category);
        context.SaveChanges();

        var team = new Team
        {
            OrganizationId = org.Id,
            Name = "IT Support",
            CategoryId = category.Id
        };
        context.Teams.Add(team);
        context.SaveChanges();

        var admin = new User
        {
            OrganizationId = org.Id,
            TeamId = team.Id,
            FirstName = "System",
            LastName = "Admin",
            Email = "admin@acme.com",
            PasswordHash = authService.HashPassword("TempPassword123!"),
            Role = "Admin",
            MustChangePassword = true
        };
        context.Users.Add(admin);
        context.SaveChanges();
    }
}