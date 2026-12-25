using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Infrastructure.Authentication;
using AbcBusinessManagement.Infrastructure.Options;
using AbcBusinessManagement.Infrastructure.Persistence;
using AbcBusinessManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AbcBusinessManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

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
}
