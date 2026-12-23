using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Application.Features.Logs.Queries;
using WorkPermit.Domain.Common;

namespace WorkPermit.Web.Pages.Logs;

[Authorize]
public sealed class IndexModel(IDispatcher dispatcher) : PageModel
{
    public PagedResult<JsonLogEntryDto> Entries { get; private set; } = new([], 0, 1, 25);

    [BindProperty(SupportsGet = true)]
    public string? Level { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? UserId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? RequestName { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? CorrelationId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(
            new GetJsonLogsQuery(null, null, Level, UserId, RequestName, CorrelationId, PageNumber, 25),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : Page();
        }

        Entries = result.Value;
        return Page();
    }
}
