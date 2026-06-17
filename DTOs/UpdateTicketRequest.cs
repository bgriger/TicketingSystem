namespace TicketingSystem.DTOs;

public class UpdateTicketRequest
{
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public int? AssignedAgentId { get; set; }
}