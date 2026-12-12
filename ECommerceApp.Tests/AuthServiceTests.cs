using ECommerceApp.Api.Data;
using ECommerceApp.Api.Interfaces;
using ECommerceApp.Api.DTOs;
using ECommerceApp.Api.Models;
using ECommerceApp.Api.Repositories;
using ECommerceApp.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ECommerceApp.Tests;

public class AuthServiceTests
{
    private static ECommerceDbContext CreateContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new ECommerceDbContext(options);
    }

    private sealed class FakeJwtTokenService : IJwtTokenService
    {
        public (string Token, DateTime ExpiresAtUtc) GenerateToken(User user)
        {
            return ("test-token", DateTime.UtcNow.AddMinutes(60));
        }
    }

    private static AuthService CreateService(ECommerceDbContext context)
    {
        var repository = new UserRepository(context);
        var passwordHasher = new PasswordHasher<User>();
        var jwtTokenService = new FakeJwtTokenService();

        return new AuthService(repository, passwordHasher, jwtTokenService, NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task RegisterAsync_CreatesCustomerAndUser_WithHashedPassword()
    {
        await using var context = CreateContext(nameof(RegisterAsync_CreatesCustomerAndUser_WithHashedPassword));
        var service = CreateService(context);

        var dto = new RegisterRequestDto
        {
            Name = "  Test Customer  ",
            Email = "  test.customer@example.com  ",
            Phone = "9876543210",
            Password = "SecurePass123!"
        };

        var result = await service.RegisterAsync(dto);

        var savedUser = await context.Users
            .Include(u => u.Customer)
            .SingleAsync();

        Assert.Equal("Test Customer", savedUser.Customer!.Name);
        Assert.Equal("test.customer@example.com", savedUser.Email);
        Assert.Equal("TEST.CUSTOMER@EXAMPLE.COM", savedUser.NormalizedEmail);
        Assert.Equal("Customer", savedUser.Role);
        Assert.True(savedUser.IsActive);

        Assert.NotNull(savedUser.CustomerId);
        Assert.Equal(savedUser.CustomerId, savedUser.Customer.CustomerId);
        Assert.NotEqual(dto.Password, savedUser.PasswordHash);

        var passwordHasher = new PasswordHasher<User>();
        var verification = passwordHasher.VerifyHashedPassword(
            savedUser,
            savedUser.PasswordHash,
            dto.Password);

        Assert.Equal(PasswordVerificationResult.Success, verification);

        Assert.Equal(savedUser.UserId, result.UserId);
        Assert.Equal(savedUser.CustomerId, result.CustomerId);
        Assert.Equal("Customer", result.Role);
    }

    [Fact]
    public async Task RegisterAsync_RejectsDuplicateUserEmail()
    {
        await using var context = CreateContext(nameof(RegisterAsync_RejectsDuplicateUserEmail));

        context.Users.Add(new User
        {
            Email = "existing@example.com",
            NormalizedEmail = "EXISTING@EXAMPLE.COM",
            PasswordHash = "existing-hash",
            Role = "Customer"
        });

        await context.SaveChangesAsync();

        var service = CreateService(context);

        var dto = new RegisterRequestDto
        {
            Name = "Another Customer",
            Email = "EXISTING@example.com",
            Password = "SecurePass123!"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RegisterAsync(dto));

        Assert.Single(await context.Users.ToListAsync());
        Assert.Empty(await context.Customers.ToListAsync());
    }

    [Fact]
    public async Task RegisterAsync_RejectsEmailAlreadyUsedByExistingCustomer()
    {
        await using var context = CreateContext(nameof(RegisterAsync_RejectsEmailAlreadyUsedByExistingCustomer));

        context.Customers.Add(new Customer
        {
            Name = "Existing Customer",
            Email = "existing.customer@example.com"
        });

        await context.SaveChangesAsync();

        var service = CreateService(context);

        var dto = new RegisterRequestDto
        {
            Name = "New Customer",
            Email = "existing.customer@example.com",
            Password = "SecurePass123!"
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RegisterAsync(dto));

        Assert.Empty(await context.Users.ToListAsync());
        Assert.Single(await context.Customers.ToListAsync());
    }

    [Fact]
    public async Task RegisterAsync_RejectsPasswordShorterThanEightCharacters()
    {
        await using var context = CreateContext(nameof(RegisterAsync_RejectsPasswordShorterThanEightCharacters));
        var service = CreateService(context);

        var dto = new RegisterRequestDto
        {
            Name = "Test Customer",
            Email = "short.password@example.com",
            Password = "short"
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.RegisterAsync(dto));

        Assert.Empty(await context.Users.ToListAsync());
        Assert.Empty(await context.Customers.ToListAsync());
    }

    [Fact]
    public async Task RegisterAsync_RejectsBlankCustomerName()
    {
        await using var context = CreateContext(nameof(RegisterAsync_RejectsBlankCustomerName));
        var service = CreateService(context);

        var dto = new RegisterRequestDto
        {
            Name = "   ",
            Email = "blank.name@example.com",
            Password = "SecurePass123!"
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.RegisterAsync(dto));

        Assert.Empty(await context.Users.ToListAsync());
        Assert.Empty(await context.Customers.ToListAsync());
    }

    private static async Task SeedUserAsync(
        ECommerceDbContext context,
        string email,
        string password,
        bool isActive = true)
    {
        var user = new User
        {
            Email = email.ToLowerInvariant(),
            NormalizedEmail = email.Trim().ToUpperInvariant(),
            Role = "Customer",
            IsActive = isActive
        };

        var hasher = new PasswordHasher<User>();
        user.PasswordHash = hasher.HashPassword(user, password);

        context.Users.Add(user);
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task LoginAsync_ReturnsToken_WhenCredentialsAreValid()
    {
        await using var context = CreateContext(nameof(LoginAsync_ReturnsToken_WhenCredentialsAreValid));

        await SeedUserAsync(context, "login@example.com", "SecurePass123!");

        var service = CreateService(context);

        var result = await service.LoginAsync(new LoginRequestDto
        {
            Email = "LOGIN@example.com",
            Password = "SecurePass123!"
        });

        Assert.Equal("test-token", result.AccessToken);
        Assert.Equal("Bearer", result.TokenType);
        Assert.Equal("login@example.com", result.Email);
        Assert.Equal("Customer", result.Role);
        Assert.True(result.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task LoginAsync_RejectsIncorrectPassword()
    {
        await using var context = CreateContext(nameof(LoginAsync_RejectsIncorrectPassword));

        await SeedUserAsync(context, "login@example.com", "SecurePass123!");

        var service = CreateService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.LoginAsync(new LoginRequestDto
            {
                Email = "login@example.com",
                Password = "WrongPassword123!"
            }));
    }

    [Fact]
    public async Task LoginAsync_RejectsUnknownEmail()
    {
        await using var context = CreateContext(nameof(LoginAsync_RejectsUnknownEmail));

        var service = CreateService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.LoginAsync(new LoginRequestDto
            {
                Email = "unknown@example.com",
                Password = "SecurePass123!"
            }));
    }

    [Fact]
    public async Task LoginAsync_RejectsInactiveAccount()
    {
        await using var context = CreateContext(nameof(LoginAsync_RejectsInactiveAccount));

        await SeedUserAsync(
            context,
            "inactive@example.com",
            "SecurePass123!",
            isActive: false);

        var service = CreateService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.LoginAsync(new LoginRequestDto
            {
                Email = "inactive@example.com",
                Password = "SecurePass123!"
            }));
    }

    [Fact]
    public async Task LoginAsync_PersistsPasswordHashUpgrade_WhenLegacyHashNeedsRehash()
    {
        const string databaseName = nameof(LoginAsync_PersistsPasswordHashUpgrade_WhenLegacyHashNeedsRehash);
        const string password = "SecurePass123!";
        const string email = "legacy@example.com";

        await using (var seedContext = CreateContext(databaseName))
        {
            var user = new User
            {
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                Role = "Customer",
                IsActive = true
            };

            var legacyHasher = new PasswordHasher<User>(
                Microsoft.Extensions.Options.Options.Create(
                    new PasswordHasherOptions
                    {
                        CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2
                    }));

            user.PasswordHash = legacyHasher.HashPassword(user, password);
            seedContext.Users.Add(user);
            await seedContext.SaveChangesAsync();
        }

        await using (var loginContext = CreateContext(databaseName))
        {
            var oldHash = await loginContext.Users
                .Select(user => user.PasswordHash)
                .SingleAsync();

            var service = CreateService(loginContext);

            var result = await service.LoginAsync(new LoginRequestDto
            {
                Email = email,
                Password = password
            });

            Assert.Equal("test-token", result.AccessToken);
            Assert.NotEqual(oldHash, loginContext.Users.Single().PasswordHash);
        }

        await using (var verificationContext = CreateContext(databaseName))
        {
            var savedUser = await verificationContext.Users.SingleAsync();
            var currentHasher = new PasswordHasher<User>();

            Assert.Equal(
                PasswordVerificationResult.Success,
                currentHasher.VerifyHashedPassword(
                    savedUser,
                    savedUser.PasswordHash,
                    password));
        }
    }
}
