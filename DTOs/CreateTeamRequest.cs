namespace TicketingSystem.DTOs;

public class CreateTeamRequest
{
    public string Name { get; set; } = string.Empty;
    public List<string> CategoryNames { get; set; } = new();
}