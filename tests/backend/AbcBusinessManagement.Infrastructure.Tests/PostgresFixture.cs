using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace AbcBusinessManagement.Infrastructure.Tests;

/// <summary>
/// Khởi tạo cơ sở dữ liệu PostgreSQL thật cho Infrastructure.Tests.
/// Ưu tiên sử dụng biến môi trường TEST_POSTGRES_CONNECTION (CI hoặc PostgreSQL cài cục bộ)
/// để không phụ thuộc Docker; tự động dùng Testcontainers khi không có biến môi trường.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string ConnectionEnvironmentVariable = "TEST_POSTGRES_CONNECTION";

    private PostgreSqlContainer? container;
    private string? adminConnectionString;
    private string? databaseName;

    public string ConnectionString { get; private set; } = string.Empty;

    public ApplicationDbContext CreateContext() => new(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        var external = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);

        if (!string.IsNullOrWhiteSpace(external))
        {
            adminConnectionString = external;
            databaseName = $"abc_infra_{Guid.NewGuid():N}"[..30];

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

        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();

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
