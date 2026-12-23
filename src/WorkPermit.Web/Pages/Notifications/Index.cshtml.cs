using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Application.Features.Notifications.Queries.GetNotifications;
using WorkPermit.Domain.Enums;
using WorkPermit.Web.Helpers;

namespace WorkPermit.Web.Pages.Notifications;

[Authorize]
public sealed class IndexModel(IDispatcher dispatcher) : PageModel
{
    public NotificationFeedDto Feed { get; private set; } = new(new PagedResult<NotificationItemDto>([], 0, 1, 20), 0);

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    [BindProperty]
    public SendNotificationInput SendInput { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetMyNotificationsQuery(PageNumber, 20), cancellationToken);
        if (result.IsSuccess)
        {
            Feed = result.Value;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostMarkReadAsync(Guid id, CancellationToken cancellationToken)
    {
        await dispatcher.SendAsync(new MarkNotificationReadCommand(id), cancellationToken);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMarkAllReadAsync(CancellationToken cancellationToken)
    {
        await dispatcher.SendAsync(new MarkAllNotificationsReadCommand(), cancellationToken);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSendAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new SendNotificationCommand(
                SendInput.TargetKind,
                SendInput.TargetValue,
                SendInput.Title,
                SendInput.Message,
                SendInput.Category,
                SendInput.LinkUrl),
            cancellationToken);

        if (result.IsFailure)
        {
            ModelState.AddResultErrors(result.Error, nameof(SendInput));
            var reload = await dispatcher.QueryAsync(new GetMyNotificationsQuery(PageNumber, 20), cancellationToken);
            if (reload.IsSuccess)
            {
                Feed = reload.Value;
            }
            return Page();
        }

        return RedirectToPage();
    }

    public sealed class SendNotificationInput
    {
        public NotificationTargetKind TargetKind { get; set; } = NotificationTargetKind.Role;

        public string TargetValue { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public NotificationCategory Category { get; set; } = NotificationCategory.Info;

        public string? LinkUrl { get; set; }
    }
}
