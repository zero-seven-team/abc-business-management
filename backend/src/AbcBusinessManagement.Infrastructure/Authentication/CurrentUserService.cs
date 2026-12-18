using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.AspNetCore.Http;

namespace AbcBusinessManagement.Infrastructure.Authentication;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId
    {
        get
        {
            var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? Username =>
        Principal?.FindFirstValue(ClaimTypes.Name)
        ?? Principal?.FindFirstValue(JwtRegisteredClaimNames.UniqueName);

    public string? EmployeeCode => Principal?.FindFirstValue("employee_code");

    public string? FullName => Principal?.FindFirstValue("full_name");

    public string? Role => Principal?.FindFirstValue(ClaimTypes.Role);

    public string ActorDisplay
    {
        get
        {
            if (IsAuthenticated &&
                !string.IsNullOrWhiteSpace(EmployeeCode) &&
                !string.IsNullOrWhiteSpace(FullName))
            {
                var display = $"{EmployeeCode} | {FullName}";
                return display.Length <= 200 ? display : display[..200];
            }

            if (IsAuthenticated && !string.IsNullOrWhiteSpace(Username))
            {
                return Username.Length <= 200 ? Username : Username[..200];
            }

            return AuditConstants.DefaultActor;
        }
    }

    public string? TraceId =>
        Activity.Current?.Id ?? httpContextAccessor.HttpContext?.TraceIdentifier;
}
