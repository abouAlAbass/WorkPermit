using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;

namespace WorkPermit.Infrastructure.Logging;

public sealed class FileJsonLogReader(IOptions<LoggingOptions> options) : ILogReader
{
    private const int MaxLinesPerQuery = 10_000;

    public async Task<PagedResult<JsonLogEntryDto>> QueryAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        string? level,
        string? userId,
        string? requestName,
        string? correlationId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var directory = options.Value.Directory;
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return new PagedResult<JsonLogEntryDto>([], 0, page, pageSize);
        }

        var files = Directory.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .ToArray();

        var matches = new List<JsonLogEntryDto>();
        var scannedLines = 0;

        foreach (var file in files)
        {
            if (scannedLines >= MaxLinesPerQuery)
            {
                break;
            }

            await using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);

            var fileLines = new List<string>();
            while (await reader.ReadLineAsync(cancellationToken) is { } line)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    fileLines.Add(line);
                }
            }

            for (var i = fileLines.Count - 1; i >= 0 && scannedLines < MaxLinesPerQuery; i--)
            {
                cancellationToken.ThrowIfCancellationRequested();
                scannedLines++;

                var entry = TryParseEntry(fileLines[i]);
                if (entry is null)
                {
                    continue;
                }

                if (fromUtc.HasValue && entry.TimestampUtc < fromUtc.Value)
                {
                    continue;
                }

                if (toUtc.HasValue && entry.TimestampUtc > toUtc.Value)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(level) &&
                    !string.Equals(entry.Level, level.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(userId) &&
                    (entry.UserId is null || !entry.UserId.Contains(userId.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(requestName) &&
                    (entry.RequestName is null || !entry.RequestName.Contains(requestName.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(correlationId) &&
                    (entry.CorrelationId is null || !entry.CorrelationId.Contains(correlationId.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                matches.Add(entry);
            }
        }

        var ordered = matches.OrderByDescending(m => m.TimestampUtc).ToArray();
        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToArray();

        return new PagedResult<JsonLogEntryDto>(items, ordered.Length, page, pageSize);
    }

    private static JsonLogEntryDto? TryParseEntry(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;

            var tsRaw = GetString(root, "timestamp");
            var ts = DateTime.TryParse(tsRaw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var parsedTs)
                ? parsedTs
                : DateTime.MinValue;

            string? exceptionDetail = null;
            if (root.TryGetProperty("exception", out var exElem) && exElem.ValueKind == JsonValueKind.Object)
            {
                exceptionDetail = GetString(exElem, "stackTrace") ?? GetString(exElem, "message");
            }

            long? durationMs = null;
            if (root.TryGetProperty("durationMs", out var durElem) && durElem.TryGetInt64(out var parsedDur))
            {
                durationMs = parsedDur;
            }

            return new JsonLogEntryDto(
                ts,
                GetString(root, "level") ?? "Information",
                GetString(root, "requestType"),
                GetString(root, "requestName"),
                GetString(root, "userId"),
                GetString(root, "correlationId"),
                durationMs,
                GetString(root, "outcome"),
                GetString(root, "message"),
                exceptionDetail);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }
}
