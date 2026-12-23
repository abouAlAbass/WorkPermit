using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Dashboard.Queries.GetDashboardSummary;

namespace WorkPermit.Web.Pages;

[Authorize]
public sealed class IndexModel(IDispatcher dispatcher) : PageModel
{
    public DashboardSummaryDto? Summary { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetDashboardSummaryQuery(), cancellationToken);
        if (result.IsSuccess)
        {
            Summary = result.Value;
        }
    }
}
