using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.Users;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserResponse>> GetUsersAsync(UserQueryRequest query, CancellationToken cancellationToken = default);
    Task<UserResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserResponse> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<UserResponse> UpdateStatusAsync(Guid id, UpdateUserStatusRequest request, CancellationToken cancellationToken = default);
}
