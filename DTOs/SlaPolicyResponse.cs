namespace TicketingSystem.DTOs;

public class SlaPolicyResponse
{
    public int Id { get; set; }
    public string Priority { get; set; } = string.Empty;
    public int ResolutionTimeMinutes { get; set; }
}