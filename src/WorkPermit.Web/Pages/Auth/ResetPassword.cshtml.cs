using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.Auth.Commands.ResetPassword;
using WorkPermit.Web.Helpers;
using WorkPermit.Web.Resources;

namespace WorkPermit.Web.Pages.Auth;

[AllowAnonymous]
public sealed class ResetPasswordModel(
    IDispatcher dispatcher,
    IStringLocalizer<SharedResources> localizer) : PageModel
{
    [BindProperty]
    public ResetPasswordInput Input { get; set; } = new();

    public void OnGet(string? email, string? token)
    {
        Input.Email = email ?? string.Empty;
        Input.Token = token ?? string.Empty;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new ResetPasswordCommand(Input.Email, Input.Token, Input.NewPassword, Input.ConfirmPassword),
            cancellationToken);

        if (result.IsFailure)
        {
            ModelState.AddResultErrors(result.Error, nameof(Input));
            return Page();
        }

        TempData["SuccessMessage"] = localizer["Auth_ResetPasswordSuccess"].Value;
        return RedirectToPage("/Auth/Login");
    }

    public sealed class ResetPasswordInput
    {
        public string Email { get; set; } = string.Empty;

        public string Token { get; set; } = string.Empty;

        public string NewPassword { get; set; } = string.Empty;

        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
