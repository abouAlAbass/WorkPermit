using Microsoft.AspNetCore.SignalR;
using WorkPermit.Application.Common.Interfaces;

namespace WorkPermit.Web.Hubs;

internal sealed class SignalRNotificationPublisher(IHubContext<NotificationHub> hubContext) : INotificationPublisher
{
    public async Task PublishAsync(
        IReadOnlyList<DispatchedNotificationDto> notifications,
        CancellationToken cancellationToken)
    {
        foreach (var notification in notifications)
        {
            await hubContext.Clients
                .Group(NotificationHub.UserGroup(notification.RecipientUserId))
                .SendAsync("ReceiveNotification", new
                {
                    id = notification.NotificationId,
                    title = notification.Title,
                    message = notification.Message,
                    category = notification.Category.ToString(),
                    linkUrl = notification.LinkUrl,
                    createdAtUtc = notification.CreatedAtUtc
                }, cancellationToken);
        }
    }
}
