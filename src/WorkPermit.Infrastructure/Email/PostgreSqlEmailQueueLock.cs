using Microsoft.EntityFrameworkCore;
using Npgsql;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Enums;
using WorkPermit.Infrastructure.Persistence;

namespace WorkPermit.Infrastructure.Email;

internal sealed class PostgreSqlEmailQueueLock(ApplicationDbContext dbContext) : IEmailQueueLock
{
    public async Task<IReadOnlyList<Guid>> AcquirePendingBatchAsync(
        string workerId,
        int batchSize,
        TimeSpan lockDuration,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var lockUntil = utcNow.Add(lockDuration);

        const string recoverStaleSql = """
            UPDATE "EmailOutboxMessages"
            SET "Status" = @PendingStatus,
                "LockedBy" = NULL,
                "LockedUntilUtc" = NULL
            WHERE "Status" = @ProcessingStatus
              AND "LockedUntilUtc" IS NOT NULL
              AND "LockedUntilUtc" < @UtcNow;
            """;

        const string claimBatchSql = """
            WITH next_batch AS (
                SELECT "Id"
                FROM "EmailOutboxMessages"
                WHERE "Status" = @PendingStatus
                  AND "NextAttemptAtUtc" <= @UtcNow
                ORDER BY "NextAttemptAtUtc" ASC, "CreatedAtUtc" ASC
                LIMIT @BatchSize
                FOR UPDATE SKIP LOCKED
            )
            UPDATE "EmailOutboxMessages" AS m
            SET "Status" = @ProcessingStatus,
                "LockedBy" = @WorkerId,
                "LockedUntilUtc" = @LockUntil
            FROM next_batch
            WHERE m."Id" = next_batch."Id"
            RETURNING m."Id";
            """;

        var ids = new List<Guid>();
        var connection = dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != System.Data.ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using (var recoverCommand = connection.CreateCommand())
            {
                recoverCommand.CommandText = recoverStaleSql;
                recoverCommand.Parameters.Add(new NpgsqlParameter<int>("@PendingStatus", (int)EmailOutboxStatus.Pending));
                recoverCommand.Parameters.Add(new NpgsqlParameter<int>("@ProcessingStatus", (int)EmailOutboxStatus.Processing));
                recoverCommand.Parameters.Add(new NpgsqlParameter<DateTime>("@UtcNow", utcNow));
                await recoverCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await using var claimCommand = connection.CreateCommand();
            claimCommand.CommandText = claimBatchSql;
            claimCommand.Parameters.Add(new NpgsqlParameter<int>("@PendingStatus", (int)EmailOutboxStatus.Pending));
            claimCommand.Parameters.Add(new NpgsqlParameter<int>("@ProcessingStatus", (int)EmailOutboxStatus.Processing));
            claimCommand.Parameters.Add(new NpgsqlParameter<DateTime>("@UtcNow", utcNow));
            claimCommand.Parameters.Add(new NpgsqlParameter<int>("@BatchSize", batchSize));
            claimCommand.Parameters.Add(new NpgsqlParameter<string>("@WorkerId", workerId));
            claimCommand.Parameters.Add(new NpgsqlParameter<DateTime>("@LockUntil", lockUntil));

            await using var reader = await claimCommand.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                ids.Add(reader.GetGuid(0));
            }
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }

        return ids;
    }
}
