using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Application.Features.EmailQueue.Commands.ManageEmailQueue;
using WorkPermit.Application.Features.EmailQueue.Queries.GetEmailQueue;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Web.Pages.EmailQueue;

[Authorize]
public sealed class IndexModel(IDispatcher dispatcher) : PageModel
{
    public PagedResult<EmailQueueItemDto> Items { get; private set; } = new([], 0, 1, 20);

    [BindProperty(SupportsGet = true)]
    public EmailOutboxStatus? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(
            new GetEmailQueueQuery(Status, Search, PageNumber, 20),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : Page();
        }

        Items = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostRetryAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new RetryEmailCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new CancelEmailCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }

        return RedirectToPage();
    }
}
