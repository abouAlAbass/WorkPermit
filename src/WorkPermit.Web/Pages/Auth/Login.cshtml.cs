using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.Auth.Commands.Login;
using WorkPermit.Web.Helpers;
using WorkPermit.Web.Resources;

namespace WorkPermit.Web.Pages.Auth;

[AllowAnonymous]
[EnableRateLimiting("auth")]
public sealed class LoginModel(
    IDispatcher dispatcher,
    IStringLocalizer<SharedResources> localizer) : PageModel
{
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToPage("/Index");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new LoginCommand(Input.EmailOrUserName, Input.Password, Input.RememberMe),
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.ErrorKey == "Auth.LockedOut")
            {
                ModelState.AddModelError(string.Empty, localizer["Auth_LockedOut"]);
            }
            else if (result.Error.ValidationErrors is { Count: > 0 })
            {
                ModelState.AddResultErrors(result.Error, nameof(Input));
            }
            else
            {
                ModelState.AddModelError(string.Empty, localizer["Auth_InvalidCredentials"]);
            }

            return Page();
        }

        if (result.Value.MustChangePassword)
        {
            return RedirectToPage("/Auth/ChangePassword");
        }

        if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
        {
            return LocalRedirect(ReturnUrl);
        }

        return RedirectToPage("/Index");
    }

    public sealed class LoginInput
    {
        public string EmailOrUserName { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}
