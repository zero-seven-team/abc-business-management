using System.Data;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class DocumentCodeGenerator(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IDocumentCodeGenerator
{
    public async Task<string> GenerateNextCodeAsync(
        string documentTypeCode,
        string prefix,
        CancellationToken cancellationToken = default)
    {
        var normalizedType = documentTypeCode.Trim().ToUpperInvariant();
        var normalizedPrefix = prefix.Trim().ToUpperInvariant();
        var year = dateTimeProvider.TodayVietnam.Year;
        var nowUtc = dateTimeProvider.UtcNow;

        var connection = dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = dbContext.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = @"
                INSERT INTO document_code_sequences (document_type_code, year, last_number, updated_at)
                VALUES (@documentTypeCode, @year, 1, @updatedAt)
                ON CONFLICT (document_type_code, year) DO UPDATE
                SET last_number = document_code_sequences.last_number + 1,
                    updated_at = EXCLUDED.updated_at
                RETURNING last_number;";

            var pType = command.CreateParameter();
            pType.ParameterName = "@documentTypeCode";
            pType.Value = normalizedType;
            command.Parameters.Add(pType);

            var pYear = command.CreateParameter();
            pYear.ParameterName = "@year";
            pYear.Value = year;
            command.Parameters.Add(pYear);

            var pUpdatedAt = command.CreateParameter();
            pUpdatedAt.ParameterName = "@updatedAt";
            pUpdatedAt.Value = nowUtc;
            command.Parameters.Add(pUpdatedAt);

            var scalar = await command.ExecuteScalarAsync(cancellationToken);
            var nextNumber = Convert.ToInt32(scalar);
            return $"{normalizedPrefix}-{year}-{nextNumber:D3}";
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }
}
