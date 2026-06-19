namespace TicketingSystem.Models;

public class Team
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Organization Organization { get; set; } = null!;
    public ICollection<User> Members { get; set; } = new List<User>();
    public ICollection<Category> Categories { get; set; } = new List<Category>();
}