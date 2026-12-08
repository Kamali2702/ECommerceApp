using ECommerceApp.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ECommerceApp.Api.Data;

public static class AdminBootstrapper
{
    public static async Task EnsureAdminAsync(
        ECommerceDbContext context,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        if (await context.Users.AnyAsync(
            u => u.Role == "Admin",
            cancellationToken))
        {
            Console.WriteLine("Admin account already exists. Bootstrap skipped.");
            return;
        }

        var email = configuration["AdminBootstrap:Email"];
        var password = configuration["AdminBootstrap:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Configure AdminBootstrap:Email and AdminBootstrap:Password using User Secrets before starting the API.");
        }

        email = email.Trim();

        if (email.Length > 255 ||
            !System.Net.Mail.MailAddress.TryCreate(email, out var address) ||
            !string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The Admin bootstrap email is invalid.");
        }

        if (password.Length < 12 || password.Length > 100)
        {
            throw new InvalidOperationException(
                "The Admin bootstrap password must contain between 12 and 100 characters.");
        }

        var normalizedEmail = email.ToUpperInvariant();

        var emailAlreadyUsed =
            await context.Users.AnyAsync(
                u => u.NormalizedEmail == normalizedEmail,
                cancellationToken)
            ||
            await context.Customers.AnyAsync(
                c => c.Email.ToUpper() == normalizedEmail,
                cancellationToken);

        if (emailAlreadyUsed)
        {
            throw new InvalidOperationException(
                "The configured Admin email is already registered. Choose a different email.");
        }

        var admin = new User
        {
            Email = email,
            NormalizedEmail = normalizedEmail,
            Role = "Admin",
            CustomerId = null,
            IsActive = true
        };

        var passwordHasher = new PasswordHasher<User>();
        admin.PasswordHash = passwordHasher.HashPassword(admin, password);

        await context.Users.AddAsync(admin, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        Console.WriteLine("Initial Admin account created successfully.");
    }
}
