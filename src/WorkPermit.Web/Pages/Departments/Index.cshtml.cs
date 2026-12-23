using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Departments.Commands.ManageDepartments;
using WorkPermit.Application.Features.Departments.Queries.GetDepartments;
using WorkPermit.Domain.Common;

namespace WorkPermit.Web.Pages.Departments;

[Authorize]
public sealed class IndexModel(IDispatcher dispatcher) : PageModel
{
    public IReadOnlyList<DepartmentListItemDto> Items { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetDepartmentsQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : Page();
        }

        Items = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new DeleteDepartmentCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }

        return RedirectToPage();
    }
}
