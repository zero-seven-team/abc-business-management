using AbcBusinessManagement.Domain.Entities;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IPasswordHashService
{
    string HashPassword(User user, string plainPassword);
    bool VerifyPassword(User user, string hashedPassword, string providedPassword);
}
