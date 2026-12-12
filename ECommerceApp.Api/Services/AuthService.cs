using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace ECommerceApp.Api.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher<User> passwordHasher,
        IJwtTokenService jwtTokenService,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    public async Task<RegisterResponseDto> RegisterAsync(
        RegisterRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var name = dto.Name.Trim();
        var email = dto.Email.Trim().ToLowerInvariant();
        var normalizedEmail = email.ToUpperInvariant();
        var phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim();

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.");

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.");

        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 8)
            throw new ArgumentException("Password must contain at least 8 characters.");

        if (await _userRepository.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            _logger.LogWarning("Registration rejected because the email is already registered.");
            throw new InvalidOperationException(
                "An account with this email address already exists.");
        }

        var customer = new Customer
        {
            Name = name,
            Email = email,
            Phone = phone
        };

        var user = new User
        {
            Email = email,
            NormalizedEmail = normalizedEmail,
            Role = "Customer",
            IsActive = true,
            Customer = customer
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

        var createdUser = await _userRepository.AddAsync(user, cancellationToken);

        _logger.LogInformation(
            "Customer registration completed. UserId: {UserId}, CustomerId: {CustomerId}",
            createdUser.UserId,
            createdUser.CustomerId);

        return new RegisterResponseDto
        {
            UserId = createdUser.UserId,
            CustomerId = createdUser.CustomerId!.Value,
            Email = createdUser.Email,
            Role = createdUser.Role,
            Message = "Customer registration successful."
        };
    }

    public async Task<LoginResponseDto> LoginAsync(
        LoginRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var normalizedEmail = dto.Email.Trim().ToUpperInvariant();

        var user = await _userRepository.GetByNormalizedEmailAsync(
            normalizedEmail,
            cancellationToken);

        if (user is null || !user.IsActive)
        {
            _logger.LogWarning("Login rejected because the account is unavailable.");
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        var verificationResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            dto.Password);

        if (verificationResult == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning(
                "Login rejected due to invalid credentials. UserId: {UserId}",
                user.UserId);

            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);
            await _userRepository.UpdateAsync(user, cancellationToken);

            _logger.LogInformation(
                "Password hash upgraded after successful login. UserId: {UserId}",
                user.UserId);
        }

        var generatedToken = _jwtTokenService.GenerateToken(user);

        _logger.LogInformation(
            "User login successful. UserId: {UserId}, Role: {Role}",
            user.UserId,
            user.Role);

        return new LoginResponseDto
        {
            AccessToken = generatedToken.Token,
            TokenType = "Bearer",
            ExpiresAtUtc = generatedToken.ExpiresAtUtc,
            UserId = user.UserId,
            CustomerId = user.CustomerId,
            Email = user.Email,
            Role = user.Role
        };
    }
}
