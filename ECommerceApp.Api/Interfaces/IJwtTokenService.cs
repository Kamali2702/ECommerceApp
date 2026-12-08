using ECommerceApp.Api.Models;

namespace ECommerceApp.Api.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(User user);
}
