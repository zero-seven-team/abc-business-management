using AbcBusinessManagement.Application.DTOs.Auth;
using AbcBusinessManagement.Application.DTOs.Users;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<UserResponse> GetCurrentUserAsync(CancellationToken cancellationToken = default);
}
