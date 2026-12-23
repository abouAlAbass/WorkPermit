using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Domain.Entities;

public sealed class EmailOutboxMessage : Entity
{
    public const string PurgedMarker = "[PURGED]";

    private EmailOutboxMessage()
    {
    }

    public string TemplateCode { get; private set; } = string.Empty;

    public string RecipientEmail { get; private set; } = string.Empty;

    public string? RecipientName { get; private set; }

    public string Subject { get; private set; } = string.Empty;

    [Sensitive]
    public string HtmlBody { get; private set; } = string.Empty;

    [Sensitive]
    public string TextBody { get; private set; } = string.Empty;

    public bool ContainsSensitiveContent { get; private set; }

    public EmailOutboxStatus Status { get; private set; } = EmailOutboxStatus.Pending;

    public int AttemptCount { get; private set; }

    public int MaxAttempts { get; private set; } = 5;

    public DateTime NextAttemptAtUtc { get; private set; }

    public DateTime? LockedUntilUtc { get; private set; }

    public string? LockedBy { get; private set; }

    public string? LastError { get; private set; }

    public string CorrelationId { get; private set; } = string.Empty;

    public DateTime? SentAtUtc { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public static EmailOutboxMessage Create(
        string templateCode,
        string recipientEmail,
        string? recipientName,
        string subject,
        string htmlBody,
        string textBody,
        bool containsSensitiveContent,
        int maxAttempts,
        string correlationId,
        DateTime createdAtUtc)
    {
        return new EmailOutboxMessage
        {
            Id = Guid.CreateVersion7(),
            TemplateCode = templateCode,
            RecipientEmail = recipientEmail.Trim(),
            RecipientName = string.IsNullOrWhiteSpace(recipientName) ? null : recipientName.Trim(),
            Subject = subject,
            HtmlBody = htmlBody,
            TextBody = textBody,
            ContainsSensitiveContent = containsSensitiveContent,
            Status = EmailOutboxStatus.Pending,
            AttemptCount = 0,
            MaxAttempts = Math.Clamp(maxAttempts, 1, 20),
            NextAttemptAtUtc = createdAtUtc,
            CorrelationId = correlationId,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void MarkProcessing(string workerId, DateTime utcNow, TimeSpan lockDuration)
    {
        Status = EmailOutboxStatus.Processing;
        LockedBy = workerId;
        LockedUntilUtc = utcNow.Add(lockDuration);
    }

    public void MarkSent(DateTime utcNow)
    {
        Status = EmailOutboxStatus.Sent;
        SentAtUtc = utcNow;
        LockedBy = null;
        LockedUntilUtc = null;
        LastError = null;
        PurgeSensitiveBodiesIfNeeded();
    }

    public void MarkAttemptFailed(string error, DateTime utcNow)
    {
        AttemptCount++;
        LastError = error.Length > 2000 ? error[..2000] : error;
        LockedBy = null;
        LockedUntilUtc = null;

        if (AttemptCount >= MaxAttempts)
        {
            Status = EmailOutboxStatus.Failed;
            PurgeSensitiveBodiesIfNeeded();
        }
        else
        {
            Status = EmailOutboxStatus.Pending;
            var backoffSeconds = Math.Pow(2, AttemptCount) * 30;
            NextAttemptAtUtc = utcNow.AddSeconds(Math.Min(backoffSeconds, 3600));
        }
    }

    public void Cancel()
    {
        Status = EmailOutboxStatus.Cancelled;
        LockedBy = null;
        LockedUntilUtc = null;
        PurgeSensitiveBodiesIfNeeded();
    }

    public Result RequeueForRetry(DateTime utcNow)
    {
        if (Status is not (EmailOutboxStatus.Failed or EmailOutboxStatus.Cancelled))
        {
            return Result.Failure(Error.Conflict("EmailQueue.InvalidState", "Only failed or cancelled emails can be retried."));
        }

        if (ContainsSensitiveContent && HtmlBody == PurgedMarker)
        {
            return Result.Failure(Error.Conflict("EmailQueue.SensitiveBodyPurged", "Sensitive email content was purged and cannot be resent."));
        }

        Status = EmailOutboxStatus.Pending;
        AttemptCount = 0;
        NextAttemptAtUtc = utcNow;
        LockedBy = null;
        LockedUntilUtc = null;
        LastError = null;
        return Result.Success();
    }

    private void PurgeSensitiveBodiesIfNeeded()
    {
        if (ContainsSensitiveContent)
        {
            HtmlBody = PurgedMarker;
            TextBody = PurgedMarker;
        }
    }
}
