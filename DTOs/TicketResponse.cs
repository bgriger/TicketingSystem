namespace TicketingSystem.DTOs;

public class TicketResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int RequesterId { get; set; }
    public string RequesterName { get; set; } = string.Empty;
    public int? AssignedAgentId { get; set; }
    public string? AssignedAgentName { get; set; }
    public bool IsEscalated { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SlaDeadline { get; set; }
    public DateTime? ResolvedAt { get; set; }
}