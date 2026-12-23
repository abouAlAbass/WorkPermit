using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Dashboard.Queries.GetRequestorDashboard;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Web.Pages.Requestor;

[Authorize]
public sealed class DashboardModel(IDispatcher dispatcher) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public PermitType? PermitType { get; set; }

    [BindProperty(SupportsGet = true)]
    public PermitStatus? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool OnlyMine { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public RequestorDashboardDto? Dashboard { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(
            new GetRequestorDashboardQuery(PermitType, Status, Search, OnlyMine, PageNumber, 15),
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Code == ErrorCode.Forbidden)
            {
                TempData["ErrorMessage"] = result.Error.Message;
                return RedirectToPage("/Auth/AccessDenied");
            }

            TempData["ErrorMessage"] = result.Error.Message;
            return Page();
        }

        Dashboard = result.Value;
        return Page();
    }
}
