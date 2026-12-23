using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Dashboard.Queries.GetAdminDashboard;
using WorkPermit.Application.Features.Departments.Queries.GetDepartments;
using WorkPermit.Application.Features.Permits.Commands.ApprovePermit;
using WorkPermit.Application.Features.Permits.Commands.RejectPermit;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Web.Pages.Admin;

[Authorize]
public sealed class DashboardModel(IDispatcher dispatcher) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public Guid? DepartmentId { get; set; }

    [BindProperty(SupportsGet = true)]
    public PermitType? PermitType { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public AdminDashboardDto? Dashboard { get; private set; }

    public IReadOnlyList<DepartmentListItemDto> Departments { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        return await LoadPageAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostApproveAsync(
        Guid permitId,
        Guid concurrencyStamp,
        string? comment,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new ApprovePermitCommand(permitId, concurrencyStamp, comment),
            cancellationToken);

        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }
        else
        {
            TempData["SuccessMessage"] = "Permit approved.";
        }

        return RedirectToPage(new { DepartmentId, PermitType, Search, PageNumber });
    }

    public async Task<IActionResult> OnPostRejectAsync(
        Guid permitId,
        Guid concurrencyStamp,
        string reason,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new RejectPermitCommand(permitId, concurrencyStamp, reason),
            cancellationToken);

        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }
        else
        {
            TempData["SuccessMessage"] = "Permit rejected.";
        }

        return RedirectToPage(new { DepartmentId, PermitType, Search, PageNumber });
    }

    private async Task<IActionResult> LoadPageAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(
            new GetAdminDashboardQuery(DepartmentId, PermitType, Search, PageNumber, 15),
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

        var deptResult = await dispatcher.QueryAsync(new GetDepartmentsQuery(), cancellationToken);
        if (deptResult.IsSuccess)
        {
            Departments = deptResult.Value;
        }

        return Page();
    }
}
