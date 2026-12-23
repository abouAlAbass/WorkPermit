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
public sealed class AuditModel(IDispatcher dispatcher) : PageModel
{
    public PagedResult<AuditLogItemDto> Items { get; private set; } = new([], 0, 1, 25);

    [BindProperty(SupportsGet = true)]
    public string? EntityName { get; set; }

    [BindProperty(SupportsGet = true, Name = "action")]
    public string? ActionFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? CorrelationId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(
            new GetAuditLogsQuery(null, null, EntityName, ActionFilter, null, CorrelationId, PageNumber, 25),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : Page();
        }

        Items = result.Value;
        return Page();
    }
}
