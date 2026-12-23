using System.Text.Json;
using Serilog;
using Serilog.Events;
using Shouldly;
using WorkPermit.Domain.Security;
using WorkPermit.Infrastructure.Logging;
using Xunit;

namespace WorkPermit.Integration.Tests;

public sealed class JsonFormatterTests
{
    [Fact]
    public void Formatter_ProducesExpectedJsonSchema_AndMasksSensitiveData()
    {
        var output = new StringWriter();
        var formatter = new WorkPermitJsonFormatter();

        using var logger = new LoggerConfiguration()
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Sink(new TextWriterSink(output, formatter))
            .CreateLogger();

        var errors = new[] { new { Field = "Email", Code = "Duplicate" } };

        logger.Warning(
            "Handled {RequestType} {RequestName} for user {UserId} with correlation {CorrelationId} in {DurationMs}ms with outcome {Outcome} and errors {@Errors}",
            "Command",
            "CreateUserCommand",
            "42",
            "a1b2c3",
            87L,
            "ValidationFailed",
            errors);

        var line = output.ToString().Trim();
        using var doc = JsonDocument.Parse(line);
        var root = doc.RootElement;

        root.GetProperty("level").GetString().ShouldBe("Warning");
        root.GetProperty("requestType").GetString().ShouldBe("Command");
        root.GetProperty("requestName").GetString().ShouldBe("CreateUserCommand");
        root.GetProperty("userId").GetString().ShouldBe("42");
        root.GetProperty("correlationId").GetString().ShouldBe("a1b2c3");
        root.GetProperty("durationMs").GetInt64().ShouldBe(87);
        root.GetProperty("outcome").GetString().ShouldBe("ValidationFailed");
        root.GetProperty("errors")[0].GetProperty("field").GetString().ShouldBe("Email");
        root.GetProperty("errors")[0].GetProperty("code").GetString().ShouldBe("Duplicate");
    }

    [Fact]
    public void SensitiveDataDestructuringPolicy_RedactsSensitiveProperties()
    {
        var output = new StringWriter();
        var formatter = new WorkPermitJsonFormatter();

        using var logger = new LoggerConfiguration()
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Sink(new TextWriterSink(output, formatter))
            .CreateLogger();

        var payload = new SecretPayload("alice@example.com", "SuperSecret123!", "token-xyz");
        logger.Information("Processing {@Payload}", payload);

        var text = output.ToString();
        text.ShouldContain("alice@example.com");
        text.ShouldNotContain("SuperSecret123!");
        text.ShouldNotContain("token-xyz");
        text.ShouldContain("[REDACTED]");
    }

    private sealed record SecretPayload(
        string Email,
        [property: Sensitive] string Password,
        string ResetToken);

    private sealed class TextWriterSink(TextWriter writer, WorkPermitJsonFormatter formatter) : Serilog.Core.ILogEventSink
    {
        public void Emit(LogEvent logEvent) => formatter.Format(logEvent, writer);
    }
}
