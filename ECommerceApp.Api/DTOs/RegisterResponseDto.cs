namespace ECommerceApp.Api.DTOs;

public class RegisterResponseDto
{
    public int UserId { get; set; }
    public int CustomerId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
