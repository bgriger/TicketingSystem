namespace TicketingSystem.DTOs;

public class CreateSlaPolicyRequest
{
    public string Priority { get; set; } = string.Empty;
    public int ResolutionTimeMinutes { get; set; }
}