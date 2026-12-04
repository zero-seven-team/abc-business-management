using AbcBusinessManagement.Domain.Entities;

namespace AbcBusinessManagement.Application.Interfaces;

public sealed record TokenResult(string AccessToken, DateTime ExpiresAt);

public interface ITokenService
{
    TokenResult CreateAccessToken(User user);
}
