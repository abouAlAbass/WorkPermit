using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Dashboard.Queries.GetDashboardSummary;
using WorkPermit.Domain.Security;

namespace WorkPermit.Web.Pages;

[Authorize]
public sealed class IndexModel(
    IDispatcher dispatcher,
    ICurrentUserService currentUserService) : PageModel
{
    public DashboardSummaryDto? Summary { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (currentUserService.HasPermission(Permissions.DashboardAdmin))
        {
            return RedirectToPage("/Admin/Dashboard");
        }

        if (currentUserService.HasPermission(Permissions.DashboardRequestor))
        {
            return RedirectToPage("/Requestor/Dashboard");
        }

        var result = await dispatcher.QueryAsync(new GetDashboardSummaryQuery(), cancellationToken);
        if (result.IsSuccess)
        {
            Summary = result.Value;
        }

        return Page();
    }
}
