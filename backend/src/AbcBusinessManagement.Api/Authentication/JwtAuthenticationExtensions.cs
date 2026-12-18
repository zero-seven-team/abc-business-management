using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AbcBusinessManagement.Api.Errors;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Authentication;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AbcBusinessManagement.Api.Authentication;

public static class JwtAuthenticationExtensions
{
    private const string AuthFailureCodeItemKey = "AbcAuthFailureCode";

    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey) || jwtOptions.SigningKey.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be configured with at least 32 characters.");
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey));

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        if (context.Exception is SecurityTokenExpiredException)
                        {
                            context.HttpContext.Items[AuthFailureCodeItemKey] = "TOKEN_EXPIRED";
                        }

                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var userIdRaw = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                                        ?? context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                        if (!Guid.TryParse(userIdRaw, out var userId))
                        {
                            context.Fail("INVALID_TOKEN_SUBJECT");
                            return;
                        }

                        var dbContext = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                        var userState = await dbContext.Users
                            .AsNoTracking()
                            .Where(x => x.Id == userId)
                            .Select(x => new { x.Status, x.Role, x.CreatedAt, x.UpdatedAt })
                            .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

                        if (userState is null)
                        {
                            context.Fail("USER_NOT_FOUND");
                            return;
                        }

                        if (!string.Equals(userState.Status, User.ActiveStatus, StringComparison.OrdinalIgnoreCase))
                        {
                            context.HttpContext.Items[AuthFailureCodeItemKey] = "ACCOUNT_LOCKED";
                            context.Fail("ACCOUNT_LOCKED");
                            return;
                        }

                        var tokenRole = context.Principal?.FindFirstValue(ClaimTypes.Role);
                        if (!string.Equals(userState.Role, tokenRole, StringComparison.OrdinalIgnoreCase))
                        {
                            context.HttpContext.Items[AuthFailureCodeItemKey] = "TOKEN_REVOKED";
                            context.Fail("TOKEN_REVOKED");
                            return;
                        }

                        var tokenAuthStamp = context.Principal?.FindFirstValue("auth_stamp");
                        var currentAuthStamp = JwtTokenService.ComputeAuthStamp(userState.CreatedAt, userState.UpdatedAt);
                        if (!string.IsNullOrWhiteSpace(tokenAuthStamp) &&
                            !string.Equals(tokenAuthStamp, currentAuthStamp, StringComparison.Ordinal))
                        {
                            context.HttpContext.Items[AuthFailureCodeItemKey] = "TOKEN_REVOKED";
                            context.Fail("TOKEN_REVOKED");
                        }
                    },
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        if (context.Response.HasStarted)
                        {
                            return;
                        }

                        var failureCode = context.HttpContext.Items[AuthFailureCodeItemKey] as string;
                        ProblemDetails problem = failureCode switch
                        {
                            "ACCOUNT_LOCKED" => new ProblemDetails
                            {
                                Status = StatusCodes.Status403Forbidden,
                                Title = "Tài khoản đã bị khóa.",
                                Detail = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị hệ thống.",
                                Extensions = { ["errorCode"] = "ACCOUNT_LOCKED" }
                            },
                            "TOKEN_EXPIRED" => new ProblemDetails
                            {
                                Status = StatusCodes.Status401Unauthorized,
                                Title = "Phiên đăng nhập đã hết hạn.",
                                Detail = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
                                Extensions = { ["errorCode"] = "TOKEN_EXPIRED" }
                            },
                            "TOKEN_REVOKED" => new ProblemDetails
                            {
                                Status = StatusCodes.Status401Unauthorized,
                                Title = "Phiên đăng nhập không còn hiệu lực.",
                                Detail = "Thông tin tài khoản hoặc phân quyền đã thay đổi. Vui lòng đăng nhập lại.",
                                Extensions = { ["errorCode"] = "TOKEN_REVOKED" }
                            },
                            _ => new ProblemDetails
                            {
                                Status = StatusCodes.Status401Unauthorized,
                                Title = "Chưa xác thực truy cập.",
                                Detail = "Vui lòng đăng nhập để sử dụng chức năng này.",
                                Extensions = { ["errorCode"] = "UNAUTHORIZED" }
                            }
                        };

                        await ProblemResponse.WriteAsync(context.HttpContext, problem, context.HttpContext.RequestAborted);
                    },
                    OnForbidden = async context =>
                    {
                        if (context.Response.HasStarted)
                        {
                            return;
                        }

                        var problem = new ProblemDetails
                        {
                            Status = StatusCodes.Status403Forbidden,
                            Title = "Không có quyền truy cập.",
                            Detail = "Bạn không có quyền thực hiện thao tác này.",
                            Extensions = { ["errorCode"] = "FORBIDDEN" }
                        };

                        await ProblemResponse.WriteAsync(context.HttpContext, problem, context.HttpContext.RequestAborted);
                    }
                };
            });

        services.AddAuthorization();
        return services;
    }
}
