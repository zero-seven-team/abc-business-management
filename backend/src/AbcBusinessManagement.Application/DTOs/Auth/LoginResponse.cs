using AbcBusinessManagement.Application.DTOs.Users;

namespace AbcBusinessManagement.Application.DTOs.Auth;

public sealed class LoginResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public string TokenType { get; init; } = "Bearer";
    public DateTime ExpiresAt { get; init; }
    public UserResponse User { get; init; } = null!;
}
