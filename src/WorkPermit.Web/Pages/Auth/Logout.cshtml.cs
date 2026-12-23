using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.Auth.Commands.Logout;

namespace WorkPermit.Web.Pages.Auth;

[Authorize]
public sealed class LogoutModel(IDispatcher dispatcher) : PageModel
{
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await dispatcher.SendAsync(new LogoutCommand(), cancellationToken);
        return RedirectToPage("/Auth/Login");
    }
}
