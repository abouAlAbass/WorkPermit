using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Application.Features.Users.Commands.ManageUsers;
using WorkPermit.Application.Features.Users.Queries.GetUsers;
using WorkPermit.Domain.Common;

namespace WorkPermit.Web.Pages.Users;

[Authorize]
public sealed class IndexModel(IDispatcher dispatcher) : PageModel
{
    public PagedResult<UserListItemDto> Users { get; private set; } = new([], 0, 1, 20);

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool? IsActive { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(
            new GetUsersQuery(Search, IsActive, null, null, "DisplayName", SortDirection.Ascending, PageNumber, 20),
            cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : Page();
        }

        Users = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostToggleActiveAsync(Guid id, bool activate, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new SetUserActiveStatusCommand(id, activate), cancellationToken);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUnlockAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new UnlockUserCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }

        return RedirectToPage();
    }
}
