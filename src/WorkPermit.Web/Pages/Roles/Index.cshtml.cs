using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Roles.Commands.ManageRoles;
using WorkPermit.Application.Features.Roles.Queries.GetRoles;
using WorkPermit.Domain.Common;

namespace WorkPermit.Web.Pages.Roles;

[Authorize]
public sealed class IndexModel(IDispatcher dispatcher) : PageModel
{
    public IReadOnlyList<RoleListItemDto> Items { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetRolesQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : Page();
        }

        Items = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new DeleteRoleCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }

        return RedirectToPage();
    }
}
