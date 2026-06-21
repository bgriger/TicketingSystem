
namespace TicketingSystem.DTOs;
public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool IsDemoEntry { get; set; } = false;
}