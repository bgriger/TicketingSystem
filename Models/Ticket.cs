namespace TicketingSystem.Models;

public class Ticket
{
    public int Id { get; set; }
    public int OrganizationId { get; set; }
    public int CategoryId { get; set; }
    public int RequesterId { get; set; }
    public int? AssignedAgentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";
    public string Priority { get; set; } = "Medium";
    public bool IsEscalated { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SlaDeadline { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public bool IsArchived { get; set; } = false;
    public Organization Organization { get; set; } = null!;
    public Category Category { get; set; } = null!;
    public User Requester { get; set; } = null!;
    public User? AssignedAgent { get; set; }
    public string? DemoKey { get; set; }
}