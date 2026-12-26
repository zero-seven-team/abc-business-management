using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Infrastructure.Authentication;
using AbcBusinessManagement.Infrastructure.Options;
using AbcBusinessManagement.Infrastructure.Persistence;
using AbcBusinessManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rawConnectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(rawConnectionString))
        {
            rawConnectionString = configuration["DATABASE_URL"];
        }

        if (string.IsNullOrWhiteSpace(rawConnectionString))
        {
            throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        }

        var connectionString = NormalizeConnectionString(rawConnectionString);

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<BackgroundWorkersOptions>(configuration.GetSection(BackgroundWorkersOptions.SectionName));
        services.Configure<FileStorageOptions>(configuration.GetSection(FileStorageOptions.SectionName));
        services.Configure<ExpiryAlertsOptions>(configuration.GetSection(ExpiryAlertsOptions.SectionName));
        services.AddHttpContextAccessor();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHashService, PasswordHashService>();

        services.AddScoped<IDocumentCodeGenerator, DocumentCodeGenerator>();
        services.AddScoped<IOutboxService, OutboxService>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddScoped<INotificationDeliveryChannel, InAppNotificationDeliveryChannel>();
        services.AddScoped<IOutboxEventHandler, NotificationOutboxEventHandler>();
        services.AddScoped<IOutboxEventHandler, ActualVolumeNotificationOutboxEventHandler>();
        services.AddScoped<IOutboxEventHandler, DocumentLifecycleNotificationOutboxEventHandler>();
        services.AddScoped<IContractLifecycleService, ContractLifecycleService>();
        services.AddScoped<IDocumentLifecycleService, DocumentLifecycleService>();
        services.AddHostedService<OutboxWorkerBackgroundService>();
        services.AddHostedService<ContractLifecycleBackgroundService>();

        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IContractService, ContractService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IContractAttachmentService, ContractAttachmentService>();
        services.AddScoped<IWorkflowEngineService, WorkflowEngineService>();
        services.AddScoped<IDocumentApprovalHandler, ContractDocumentApprovalHandler>();
        services.AddScoped<IDocumentApprovalHandler, PriceListDocumentApprovalHandler>();
        services.AddScoped<IPriceListService, PriceListService>();
        services.AddScoped<IActualVolumeService, ActualVolumeService>();
        services.AddScoped<IDocumentTypeService, DocumentTypeService>();
        services.AddScoped<IWorkflowDefinitionService, WorkflowDefinitionService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IOutboxAdminService, OutboxAdminService>();

        return services;
    }

    internal static string NormalizeConnectionString(string rawConnectionString)
    {
        var trimmed = rawConnectionString.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            Username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty,
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = uri.Host.Contains('.') ? SslMode.Require : SslMode.Prefer
        };

        if (!string.IsNullOrWhiteSpace(uri.Query))
        {
            var queryPairs = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var pair in queryPairs)
            {
                var kv = pair.Split('=', 2);
                if (kv.Length == 2 && string.Equals(kv[0], "sslmode", StringComparison.OrdinalIgnoreCase))
                {
                    var sslValue = Uri.UnescapeDataString(kv[1]).Replace("-", string.Empty, StringComparison.Ordinal);
                    if (Enum.TryParse<SslMode>(sslValue, ignoreCase: true, out var parsedSslMode))
                    {
                        builder.SslMode = parsedSslMode;
                    }
                }
            }
        }

        return builder.ConnectionString;
    }
}
