namespace TicketingSystem.DTOs;

public class CreateTeamRequest
{
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
}