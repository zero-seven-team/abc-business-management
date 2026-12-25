using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace AbcBusinessManagement.IntegrationTests;

/// <summary>
/// Khởi tạo PostgreSQL thật cho integration test và host API qua WebApplicationFactory.
/// - Nếu có biến môi trường TEST_POSTGRES_CONNECTION (CI service container hoặc PostgreSQL cài trên máy):
///   tạo một database riêng tên abc_it_xxx, chạy migration, xóa database khi kết thúc.
/// - Nếu không có: tự khởi động container postgres:17-alpine bằng Testcontainers (cần Docker).
/// </summary>
public sealed class ApiDatabaseFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string ConnectionEnvironmentVariable = "TEST_POSTGRES_CONNECTION";

    private readonly string tempUploadDirectory =
        Path.Combine(Path.GetTempPath(), $"abc-it-uploads-{Guid.NewGuid():N}");

    private PostgreSqlContainer? container;
    private string? adminConnectionString;
    private string? databaseName;
    private string salesAccessToken = string.Empty;

    public string ConnectionString { get; private set; } = string.Empty;
    public string UploadDirectory => tempUploadDirectory;

    public ApplicationDbContext CreateDbContext() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(ConnectionString).Options);

    public HttpClient CreateSalesClient()
    {
        var httpClient = CreateClient();
        if (!string.IsNullOrWhiteSpace(salesAccessToken))
        {
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", salesAccessToken);
        }

        return httpClient;
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(string username, string password)
    {
        var httpClient = CreateClient();
        var token = await LoginAndGetTokenAsync(httpClient, username, password);
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return httpClient;
    }

    public async Task<string> LoginAndGetTokenAsync(HttpClient httpClient, string username, string password)
    {
        var response = await httpClient.PostAsJsonAsync("/api/auth/login", new { username, password });
        response.EnsureSuccessStatusCode();
        using var payload = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return payload.RootElement.GetProperty("accessToken").GetString()
            ?? throw new InvalidOperationException("Login response did not contain accessToken.");
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        Directory.CreateDirectory(tempUploadDirectory);

        var external = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);

        if (!string.IsNullOrWhiteSpace(external))
        {
            adminConnectionString = external;
            databaseName = $"abc_it_{Guid.NewGuid():N}"[..30];

            await using (var admin = new NpgsqlConnection(adminConnectionString))
            {
                await admin.OpenAsync();
                await using var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin);
                await create.ExecuteNonQueryAsync();
            }

            ConnectionString = new NpgsqlConnectionStringBuilder(adminConnectionString)
            {
                Database = databaseName
            }.ConnectionString;
        }
        else
        {
            container = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await container.StartAsync();
            ConnectionString = container.GetConnectionString();
        }

        await using var context = CreateDbContext();
        await context.Database.MigrateAsync();

        using var authClient = CreateClient();
        salesAccessToken = await LoginAndGetTokenAsync(authClient, "an.nguyen", "Sales@123");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.UseSetting("FileStorage:UploadPath", tempUploadDirectory);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();

        try
        {
            if (Directory.Exists(tempUploadDirectory))
            {
                Directory.Delete(tempUploadDirectory, recursive: true);
            }
        }
        catch
        {
            // Bỏ qua lỗi dọn thư mục tạm nếu OS còn giữ handle ngắn hạn
        }

        if (container is not null)
        {
            await container.DisposeAsync();
            return;
        }

        if (adminConnectionString is not null && databaseName is not null)
        {
            await using var admin = new NpgsqlConnection(adminConnectionString);
            await admin.OpenAsync();
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
