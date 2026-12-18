using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AbcBusinessManagement.Infrastructure.Authentication;

public sealed class JwtTokenService(IOptions<JwtOptions> optionsAccessor) : ITokenService
{
    private readonly JwtOptions options = optionsAccessor.Value;

    public TokenResult CreateAccessToken(User user)
    {
        if (string.IsNullOrWhiteSpace(options.SigningKey) || options.SigningKey.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be configured with at least 32 characters.");
        }

        var now = DateTime.UtcNow;
        var lifetimeMinutes = options.AccessTokenMinutes > 0 ? options.AccessTokenMinutes : 60;
        var expiresAt = now.AddMinutes(lifetimeMinutes);

        var authStamp = ComputeAuthStamp(user.CreatedAt, user.UpdatedAt);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString("D")),
            new(ClaimTypes.NameIdentifier, user.Id.ToString("D")),
            new(JwtRegisteredClaimNames.UniqueName, user.Username),
            new(ClaimTypes.Name, user.Username),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("employee_code", user.EmployeeCode),
            new("full_name", user.FullName),
            new("department", user.Department),
            new("auth_stamp", authStamp),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        return new TokenResult(accessToken, expiresAt);
    }

    public static string ComputeAuthStamp(DateTime createdAt, DateTime? updatedAt)
    {
        var referenceUtc = (updatedAt ?? createdAt).ToUniversalTime();
        return (referenceUtc.Ticks / 10).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
