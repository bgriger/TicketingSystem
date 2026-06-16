// Models/SlaPolicy.cs
namespace TicketingSystem.Models;

public class SlaPolicy
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public string Priority { get; set; } = string.Empty;
    public int ResolutionTimeMinutes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Organization Organization { get; set; } = null!;
}