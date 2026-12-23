using System.Globalization;
using System.Text.Json;
using Serilog.Events;
using Serilog.Formatting;

namespace WorkPermit.Infrastructure.Logging;

public sealed class WorkPermitJsonFormatter : ITextFormatter
{
    private static readonly string[] SensitivePropertyFragments =
    [
        "password",
        "secret",
        "token",
        "cookie",
        "securitystamp",
        "authorization",
        "connectionstring"
    ];

    public void Format(LogEvent logEvent, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(output);

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();

            writer.WriteString("timestamp", logEvent.Timestamp.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture));
            writer.WriteString("level", MapLevel(logEvent.Level));

            WriteOptionalStringProperty(writer, logEvent, "RequestType", "requestType");
            WriteOptionalStringProperty(writer, logEvent, "RequestName", "requestName");
            WriteOptionalStringProperty(writer, logEvent, "UserId", "userId");
            WriteOptionalStringProperty(writer, logEvent, "CorrelationId", "correlationId");
            WriteOptionalLongProperty(writer, logEvent, "DurationMs", "durationMs");
            WriteOptionalStringProperty(writer, logEvent, "Outcome", "outcome");

            if (logEvent.Properties.TryGetValue("Errors", out var errorsValue) && errorsValue is SequenceValue sequence)
            {
                writer.WritePropertyName("errors");
                writer.WriteStartArray();
                foreach (var item in sequence.Elements)
                {
                    if (item is StructureValue structure)
                    {
                        writer.WriteStartObject();
                        var field = GetStructureString(structure, "Field");
                        var code = GetStructureString(structure, "Code");
                        writer.WriteString("field", field ?? string.Empty);
                        writer.WriteString("code", code ?? string.Empty);
                        writer.WriteEndObject();
                    }
                }
                writer.WriteEndArray();
            }

            writer.WriteString("message", logEvent.RenderMessage(CultureInfo.InvariantCulture));

            if (logEvent.Exception is not null)
            {
                writer.WritePropertyName("exception");
                writer.WriteStartObject();
                writer.WriteString("type", logEvent.Exception.GetType().FullName);
                writer.WriteString("message", logEvent.Exception.Message);
                writer.WriteString("stackTrace", logEvent.Exception.ToString());
                writer.WriteEndObject();
            }

            writer.WriteEndObject();
        }

        output.WriteLine(System.Text.Encoding.UTF8.GetString(stream.ToArray()));
    }

    internal static bool IsSensitivePropertyName(string propertyName)
    {
        foreach (var fragment in SensitivePropertyFragments)
        {
            if (propertyName.Contains(fragment, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string MapLevel(LogEventLevel level) => level switch
    {
        LogEventLevel.Verbose => "Verbose",
        LogEventLevel.Debug => "Debug",
        LogEventLevel.Information => "Information",
        LogEventLevel.Warning => "Warning",
        LogEventLevel.Error => "Error",
        LogEventLevel.Fatal => "Fatal",
        _ => level.ToString()
    };

    private static void WriteOptionalStringProperty(
        Utf8JsonWriter writer,
        LogEvent logEvent,
        string sourceName,
        string jsonName)
    {
        if (!logEvent.Properties.TryGetValue(sourceName, out var value))
        {
            return;
        }

        if (IsSensitivePropertyName(sourceName))
        {
            writer.WriteString(jsonName, "[REDACTED]");
            return;
        }

        if (value is ScalarValue scalar && scalar.Value is not null)
        {
            writer.WriteString(jsonName, Convert.ToString(scalar.Value, CultureInfo.InvariantCulture));
        }
    }

    private static void WriteOptionalLongProperty(
        Utf8JsonWriter writer,
        LogEvent logEvent,
        string sourceName,
        string jsonName)
    {
        if (logEvent.Properties.TryGetValue(sourceName, out var value) &&
            value is ScalarValue scalar &&
            scalar.Value is not null)
        {
            if (scalar.Value is long longVal)
            {
                writer.WriteNumber(jsonName, longVal);
            }
            else if (scalar.Value is int intVal)
            {
                writer.WriteNumber(jsonName, intVal);
            }
            else if (long.TryParse(Convert.ToString(scalar.Value, CultureInfo.InvariantCulture), out var parsed))
            {
                writer.WriteNumber(jsonName, parsed);
            }
        }
    }

    private static string? GetStructureString(StructureValue structure, string propertyName)
    {
        var prop = structure.Properties.FirstOrDefault(p => string.Equals(p.Name, propertyName, StringComparison.OrdinalIgnoreCase));
        return prop?.Value is ScalarValue scalar ? Convert.ToString(scalar.Value, CultureInfo.InvariantCulture) : null;
    }
}
