namespace TicketingSystem.Models;

public class DemoSession
{
    public int Id { get; set; }
    public bool IsActive { get; set; } = false;
    public DateTime? ExpiresAt { get; set; }
}