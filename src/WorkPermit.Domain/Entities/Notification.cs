using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Domain.Entities;

public sealed class Notification : Entity
{
    private Notification()
    {
    }

    public Guid RecipientUserId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Message { get; private set; } = string.Empty;

    public NotificationCategory Category { get; private set; }

    public string? LinkUrl { get; private set; }

    public bool IsRead { get; private set; }

    public DateTime? ReadAtUtc { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public Guid? CreatedByUserId { get; private set; }

    public static Notification Create(
        Guid recipientUserId,
        string title,
        string message,
        NotificationCategory category,
        string? linkUrl,
        DateTime createdAtUtc,
        Guid? createdByUserId)
    {
        return new Notification
        {
            Id = Guid.CreateVersion7(),
            RecipientUserId = recipientUserId,
            Title = title.Trim(),
            Message = message.Trim(),
            Category = category,
            LinkUrl = string.IsNullOrWhiteSpace(linkUrl) ? null : linkUrl.Trim(),
            IsRead = false,
            CreatedAtUtc = createdAtUtc,
            CreatedByUserId = createdByUserId
        };
    }

    public void MarkAsRead(DateTime readAtUtc)
    {
        if (!IsRead)
        {
            IsRead = true;
            ReadAtUtc = readAtUtc;
        }
    }
}
