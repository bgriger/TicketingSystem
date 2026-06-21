namespace TicketingSystem.DTOs;

public class CreateCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public int TeamId { get; set; }
}