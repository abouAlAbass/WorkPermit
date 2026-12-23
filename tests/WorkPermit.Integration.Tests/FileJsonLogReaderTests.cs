using Microsoft.Extensions.Options;
using Shouldly;
using WorkPermit.Infrastructure.Logging;
using Xunit;

namespace WorkPermit.Integration.Tests;

public sealed class FileJsonLogReaderTests
{
    [Fact]
    public async Task QueryAsync_ReadsConcurrentlyWithFileShareReadWrite_AndFiltersByLevelAndCorrelationId()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"wp-logs-{Guid.CreateVersion7():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            var filePath = Path.Combine(tempDir, "workpermit-20261223.json");
            await using (var writerStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            await using (var writer = new StreamWriter(writerStream))
            {
                await writer.WriteLineAsync("""{"timestamp":"2026-12-23T09:00:00Z","level":"Information","requestType":"Query","requestName":"GetUsersQuery","userId":"1","correlationId":"corr-1","durationMs":12,"outcome":"Success","message":"ok"}""");
                await writer.WriteLineAsync("""{"timestamp":"2026-12-23T09:05:00Z","level":"Error","requestType":"Command","requestName":"CreateUserCommand","userId":"2","correlationId":"corr-err","durationMs":55,"outcome":"UnhandledException","message":"boom"}""");
                await writer.FlushAsync();

                var reader = new FileJsonLogReader(Options.Create(new LoggingOptions { Directory = tempDir }));
                var result = await reader.QueryAsync(null, null, "Error", null, null, "corr-err", 1, 10, CancellationToken.None);

                result.TotalCount.ShouldBe(1);
                result.Items[0].RequestName.ShouldBe("CreateUserCommand");
                result.Items[0].CorrelationId.ShouldBe("corr-err");
            }
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
