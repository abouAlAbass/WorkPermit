using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Domain.Entities;

public sealed class PermitAuditLog : Entity
{
    private PermitAuditLog()
    {
    }

    public Guid PermitId { get; private set; }

    public Guid? ActorUserId { get; private set; }

    public string? ActorUserName { get; private set; }

    public PermitAuditAction Action { get; private set; }

    public PermitStatus? FromStatus { get; private set; }

    public PermitStatus? ToStatus { get; private set; }

    public string? Comment { get; private set; }

    public DateTime OccurredAtUtc { get; private set; }

    public static PermitAuditLog Create(
        Guid permitId,
        Guid? actorUserId,
        string? actorUserName,
        PermitAuditAction action,
        PermitStatus? fromStatus,
        PermitStatus? toStatus,
        string? comment,
        DateTime occurredAtUtc)
    {
        return new PermitAuditLog
        {
            Id = Guid.CreateVersion7(),
            PermitId = permitId,
            ActorUserId = actorUserId,
            ActorUserName = string.IsNullOrWhiteSpace(actorUserName) ? null : actorUserName.Trim(),
            Action = action,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            OccurredAtUtc = occurredAtUtc
        };
    }
}
