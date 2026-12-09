namespace ECommerceApp.Api.Models;

public class User
{
    public int UserId { get; set; }
    public int? CustomerId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Customer";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public Customer? Customer { get; set; }
    public Cart? Cart { get; set; }
}
