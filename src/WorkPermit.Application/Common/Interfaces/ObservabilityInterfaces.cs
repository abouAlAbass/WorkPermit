using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Application.Common.Interfaces;

public enum NotificationTargetKind
{
    User = 0,
    Role = 1,
    Department = 2
}

public interface INotificationReadService
{
    Task<NotificationFeedDto> GetForUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken);
}

public interface INotificationWriteService
{
    Task<Result<IReadOnlyList<DispatchedNotificationDto>>> CreateForTargetAsync(
        NotificationTargetKind targetKind,
        string targetValue,
        string title,
        string message,
        NotificationCategory category,
        string? linkUrl,
        Guid? createdByUserId,
        CancellationToken cancellationToken);

    Task<Result> MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken);

    Task<Result> MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken);
}

public interface INotificationPublisher
{
    Task PublishAsync(
        IReadOnlyList<DispatchedNotificationDto> notifications,
        CancellationToken cancellationToken);
}

public sealed record NotificationItemDto(
    Guid Id,
    string Title,
    string Message,
    NotificationCategory Category,
    string? LinkUrl,
    bool IsRead,
    DateTime CreatedAtUtc);

public sealed record NotificationFeedDto(
    PagedResult<NotificationItemDto> Page,
    int UnreadCount);

public sealed record DispatchedNotificationDto(
    Guid NotificationId,
    Guid RecipientUserId,
    string Title,
    string Message,
    NotificationCategory Category,
    string? LinkUrl,
    DateTime CreatedAtUtc);

public interface ILogReader
{
    Task<PagedResult<JsonLogEntryDto>> QueryAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        string? level,
        string? userId,
        string? requestName,
        string? correlationId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}

public sealed record JsonLogEntryDto(
    DateTime TimestampUtc,
    string Level,
    string? RequestType,
    string? RequestName,
    string? UserId,
    string? CorrelationId,
    long? DurationMs,
    string? Outcome,
    string? Message,
    string? ExceptionDetail);

public interface IAuditLogReadService
{
    Task<PagedResult<AuditLogItemDto>> GetPagedAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        string? entityName,
        string? action,
        string? userName,
        string? correlationId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}

public sealed record AuditLogItemDto(
    Guid Id,
    DateTime TimestampUtc,
    string? UserName,
    string Action,
    string EntityName,
    string EntityId,
    string? OldValuesJson,
    string? NewValuesJson,
    string CorrelationId,
    string? IpAddress);

public interface IDashboardReadService
{
    Task<DashboardMetricsDto> GetMetricsAsync(CancellationToken cancellationToken);
}

public sealed record DashboardMetricsDto(
    int ActiveUsersCount,
    int DepartmentsCount,
    int FailedEmailsCount,
    int PendingEmailsCount);

public sealed record DashboardSummaryDto(
    int ActiveUsersCount,
    int DepartmentsCount,
    int FailedEmailsCount,
    int PendingEmailsCount,
    IReadOnlyList<JsonLogEntryDto> RecentErrors);
