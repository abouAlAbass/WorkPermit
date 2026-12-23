using Microsoft.EntityFrameworkCore;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Infrastructure.Persistence.Services;

internal sealed class NotificationService(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider)
    : INotificationReadService, INotificationWriteService
{
    public async Task<NotificationFeedDto> GetForUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientUserId == userId);

        var total = await query.CountAsync(cancellationToken);
        var unreadCount = await query.CountAsync(n => !n.IsRead, cancellationToken);

        var items = await query
            .OrderByDescending(n => n.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationItemDto(
                n.Id,
                n.Title,
                n.Message,
                n.Category,
                n.LinkUrl,
                n.IsRead,
                n.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new NotificationFeedDto(new PagedResult<NotificationItemDto>(items, total, page, pageSize), unreadCount);
    }

    public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken)
    {
        return dbContext.Notifications
            .AsNoTracking()
            .CountAsync(n => n.RecipientUserId == userId && !n.IsRead, cancellationToken);
    }

    public async Task<Result<IReadOnlyList<DispatchedNotificationDto>>> CreateForTargetAsync(
        NotificationTargetKind targetKind,
        string targetValue,
        string title,
        string message,
        NotificationCategory category,
        string? linkUrl,
        Guid? createdByUserId,
        CancellationToken cancellationToken)
    {
        var recipientIds = await ResolveRecipientIdsAsync(targetKind, targetValue.Trim(), cancellationToken);
        if (recipientIds.Length == 0)
        {
            return Result.Failure<IReadOnlyList<DispatchedNotificationDto>>(
                Error.NotFound("Notification.NoRecipients", "No active recipients matched the selected target."));
        }

        var now = dateTimeProvider.UtcNow;
        var dispatched = new List<DispatchedNotificationDto>(recipientIds.Length);

        foreach (var recipientId in recipientIds)
        {
            var entity = Notification.Create(recipientId, title, message, category, linkUrl, now, createdByUserId);
            dbContext.Notifications.Add(entity);
            dispatched.Add(new DispatchedNotificationDto(
                entity.Id,
                entity.RecipientUserId,
                entity.Title,
                entity.Message,
                entity.Category,
                entity.LinkUrl,
                entity.CreatedAtUtc));
        }

        return Result.Success<IReadOnlyList<DispatchedNotificationDto>>(dispatched);
    }

    public async Task<Result> MarkAsReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken)
    {
        var notification = await dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == userId, cancellationToken);

        if (notification is null)
        {
            return Result.Failure(Error.NotFound("Notification.NotFound", "Notification not found."));
        }

        notification.MarkAsRead(dateTimeProvider.UtcNow);
        return Result.Success();
    }

    public async Task<Result> MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken)
    {
        var unread = await dbContext.Notifications
            .Where(n => n.RecipientUserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        var now = dateTimeProvider.UtcNow;
        foreach (var item in unread)
        {
            item.MarkAsRead(now);
        }

        return Result.Success();
    }

    private async Task<Guid[]> ResolveRecipientIdsAsync(
        NotificationTargetKind targetKind,
        string targetValue,
        CancellationToken cancellationToken)
    {
        switch (targetKind)
        {
            case NotificationTargetKind.User:
                if (Guid.TryParse(targetValue, out var userId))
                {
                    return await dbContext.Users
                        .AsNoTracking()
                        .Where(u => u.Id == userId && u.IsActive)
                        .Select(u => u.Id)
                        .ToArrayAsync(cancellationToken);
                }

                return await dbContext.Users
                    .AsNoTracking()
                    .Where(u => u.Email == targetValue && u.IsActive)
                    .Select(u => u.Id)
                    .ToArrayAsync(cancellationToken);

            case NotificationTargetKind.Role:
                var roleId = await dbContext.Roles
                    .AsNoTracking()
                    .Where(r => r.Name == targetValue)
                    .Select(r => (Guid?)r.Id)
                    .FirstOrDefaultAsync(cancellationToken);

                if (!roleId.HasValue)
                {
                    return [];
                }

                return await dbContext.UserRoles
                    .AsNoTracking()
                    .Where(ur => ur.RoleId == roleId.Value)
                    .Join(dbContext.Users.AsNoTracking().Where(u => u.IsActive), ur => ur.UserId, u => u.Id, (_, u) => u.Id)
                    .Distinct()
                    .ToArrayAsync(cancellationToken);

            case NotificationTargetKind.Department:
                if (!Guid.TryParse(targetValue, out var deptId))
                {
                    return [];
                }

                return await dbContext.Users
                    .AsNoTracking()
                    .Where(u => u.DepartmentId == deptId && u.IsActive)
                    .Select(u => u.Id)
                    .ToArrayAsync(cancellationToken);

            default:
                return [];
        }
    }
}
