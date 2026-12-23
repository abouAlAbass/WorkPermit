using Shouldly;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;
using Xunit;

namespace WorkPermit.Domain.Tests;

public sealed class EmailOutboxMessageTests
{
    [Fact]
    public void MarkSent_PurgesSensitiveBody()
    {
        var now = DateTime.UtcNow;
        var msg = EmailOutboxMessage.Create(
            "password-reset", "user@example.com", "Alice", "Reset",
            "<a href='secret-token'>Reset</a>", "secret-token",
            containsSensitiveContent: true, maxAttempts: 3, correlationId: "c1", createdAtUtc: now);

        msg.MarkSent(now.AddSeconds(5));

        msg.Status.ShouldBe(EmailOutboxStatus.Sent);
        msg.HtmlBody.ShouldBe(EmailOutboxMessage.PurgedMarker);
        msg.TextBody.ShouldBe(EmailOutboxMessage.PurgedMarker);
    }

    [Fact]
    public void MarkAttemptFailed_SchedulesExponentialBackoff_AndPurgesOnTerminalFailure()
    {
        var now = DateTime.UtcNow;
        var msg = EmailOutboxMessage.Create(
            "password-reset", "user@example.com", "Alice", "Reset",
            "secret-html", "secret-text",
            containsSensitiveContent: true, maxAttempts: 2, correlationId: "c2", createdAtUtc: now);

        msg.MarkAttemptFailed("SMTP timeout", now);
        msg.Status.ShouldBe(EmailOutboxStatus.Pending);
        msg.AttemptCount.ShouldBe(1);
        msg.NextAttemptAtUtc.ShouldBeGreaterThan(now);
        msg.HtmlBody.ShouldBe("secret-html");

        msg.MarkAttemptFailed("SMTP refused", now.AddMinutes(2));
        msg.Status.ShouldBe(EmailOutboxStatus.Failed);
        msg.AttemptCount.ShouldBe(2);
        msg.HtmlBody.ShouldBe(EmailOutboxMessage.PurgedMarker);
        msg.TextBody.ShouldBe(EmailOutboxMessage.PurgedMarker);

        var retryResult = msg.RequeueForRetry(now.AddMinutes(5));
        retryResult.IsFailure.ShouldBeTrue();
    }

    [Fact]
    public void Cancel_PurgesSensitiveBody()
    {
        var now = DateTime.UtcNow;
        var msg = EmailOutboxMessage.Create(
            "user-invitation", "user@example.com", null, "Invite",
            "secret-invite", "secret-invite",
            containsSensitiveContent: true, maxAttempts: 3, correlationId: "c3", createdAtUtc: now);

        msg.Cancel();

        msg.Status.ShouldBe(EmailOutboxStatus.Cancelled);
        msg.HtmlBody.ShouldBe(EmailOutboxMessage.PurgedMarker);
        msg.TextBody.ShouldBe(EmailOutboxMessage.PurgedMarker);
    }
}
