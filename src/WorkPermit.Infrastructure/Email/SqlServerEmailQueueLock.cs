using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Enums;
using WorkPermit.Infrastructure.Persistence;

namespace WorkPermit.Infrastructure.Email;

internal sealed class SqlServerEmailQueueLock(ApplicationDbContext dbContext) : IEmailQueueLock
{
    public async Task<IReadOnlyList<Guid>> AcquirePendingBatchAsync(
        string workerId,
        int batchSize,
        TimeSpan lockDuration,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var lockUntil = utcNow.Add(lockDuration);

        // Recover stale Processing locks first, then atomically claim Pending messages with UPDLOCK, READPAST, ROWLOCK
        const string sql = """
            UPDATE EmailOutboxMessages
            SET Status = @PendingStatus,
                LockedBy = NULL,
                LockedUntilUtc = NULL
            WHERE Status = @ProcessingStatus
              AND LockedUntilUtc IS NOT NULL
              AND LockedUntilUtc < @UtcNow;

            ;WITH NextBatch AS (
                SELECT TOP (@BatchSize) Id, Status, LockedBy, LockedUntilUtc
                FROM EmailOutboxMessages WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE Status = @PendingStatus
                  AND NextAttemptAtUtc <= @UtcNow
                ORDER BY NextAttemptAtUtc ASC, CreatedAtUtc ASC
            )
            UPDATE NextBatch
            SET Status = @ProcessingStatus,
                LockedBy = @WorkerId,
                LockedUntilUtc = @LockUntil
            OUTPUT INSERTED.Id;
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
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.Add(new SqlParameter("@PendingStatus", (int)EmailOutboxStatus.Pending));
            command.Parameters.Add(new SqlParameter("@ProcessingStatus", (int)EmailOutboxStatus.Processing));
            command.Parameters.Add(new SqlParameter("@UtcNow", utcNow));
            command.Parameters.Add(new SqlParameter("@BatchSize", batchSize));
            command.Parameters.Add(new SqlParameter("@WorkerId", workerId));
            command.Parameters.Add(new SqlParameter("@LockUntil", lockUntil));

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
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
