using WorkPermit.Domain.Common;

namespace WorkPermit.Domain.Entities;

public sealed class AuditLog : Entity
{
    private AuditLog()
    {
    }

    public DateTime TimestampUtc { get; private set; }

    public Guid? UserId { get; private set; }

    public string? UserName { get; private set; }

    public string Action { get; private set; } = string.Empty;

    public string EntityName { get; private set; } = string.Empty;

    public string EntityId { get; private set; } = string.Empty;

    public string? OldValuesJson { get; private set; }

    public string? NewValuesJson { get; private set; }

    public string CorrelationId { get; private set; } = string.Empty;

    public string? IpAddress { get; private set; }

    public static AuditLog Create(
        DateTime timestampUtc,
        Guid? userId,
        string? userName,
        string action,
        string entityName,
        string entityId,
        string? oldValuesJson,
        string? newValuesJson,
        string correlationId,
        string? ipAddress)
    {
        return new AuditLog
        {
            Id = Guid.CreateVersion7(),
            TimestampUtc = timestampUtc,
            UserId = userId,
            UserName = userName,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            OldValuesJson = oldValuesJson,
            NewValuesJson = newValuesJson,
            CorrelationId = correlationId,
            IpAddress = ipAddress
        };
    }
}
