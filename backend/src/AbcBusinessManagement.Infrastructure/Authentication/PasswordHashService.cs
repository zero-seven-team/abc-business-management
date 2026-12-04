using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace AbcBusinessManagement.Infrastructure.Authentication;

public sealed class PasswordHashService : IPasswordHashService
{
    private readonly PasswordHasher<User> hasher = new();

    public string HashPassword(User user, string plainPassword) =>
        hasher.HashPassword(user, plainPassword);

    public bool VerifyPassword(User user, string hashedPassword, string providedPassword)
    {
        if (string.IsNullOrWhiteSpace(hashedPassword) || string.IsNullOrEmpty(providedPassword))
        {
            return false;
        }

        var result = hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
