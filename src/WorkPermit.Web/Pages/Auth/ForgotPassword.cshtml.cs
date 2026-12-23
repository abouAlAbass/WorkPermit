using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.Auth.Commands.ForgotPassword;
using WorkPermit.Web.Helpers;
using WorkPermit.Web.Resources;

namespace WorkPermit.Web.Pages.Auth;

[AllowAnonymous]
[EnableRateLimiting("auth")]
public sealed class ForgotPasswordModel(
    IDispatcher dispatcher,
    IStringLocalizer<SharedResources> localizer) : PageModel
{
    [BindProperty]
    public string Email { get; set; } = string.Empty;

    public bool Submitted { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new ForgotPasswordCommand(Email), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error.ErrorKey == "Auth.AdResetUnsupported")
            {
                ModelState.AddModelError(string.Empty, localizer["Auth_AdResetUnsupported"]);
            }
            else
            {
                ModelState.AddResultErrors(result.Error);
            }

            return Page();
        }

        Submitted = true;
        return Page();
    }
}
