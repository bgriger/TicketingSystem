namespace TicketingSystem.Models;

public class User
{
    public int Id { get; set; }
    public bool IsActive { get; set; } = true;
    public int OrganizationId { get; set; }
    public int? TeamId { get; set; }
    public Team? Team { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool MustChangePassword { get; set; } = true;
    public bool IsSuperAdmin { get; set; } = false;
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Organization Organization { get; set; } = null!;
}