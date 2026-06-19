namespace TicketingSystem.DTOs;

public class CreateTeamRequest
{
    public string Name { get; set; } = string.Empty;
    public List<int> CategoryIds { get; set; } = new();
}