using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.Auth.Commands.ChangePassword;
using WorkPermit.Web.Helpers;
using WorkPermit.Web.Resources;

namespace WorkPermit.Web.Pages.Auth;

[Authorize]
public sealed class ChangePasswordModel(
    IDispatcher dispatcher,
    IStringLocalizer<SharedResources> localizer) : PageModel
{
    [BindProperty]
    public ChangePasswordInput Input { get; set; } = new();

    public bool MustChangePassword => User.HasClaim("workpermit.must_change_password", "true");

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new ChangePasswordCommand(Input.CurrentPassword, Input.NewPassword, Input.ConfirmPassword),
            cancellationToken);

        if (result.IsFailure)
        {
            ModelState.AddResultErrors(result.Error, nameof(Input));
            return Page();
        }

        TempData["SuccessMessage"] = localizer["Auth_PasswordChangedSuccess"].Value;
        return RedirectToPage("/Index");
    }

    public sealed class ChangePasswordInput
    {
        public string CurrentPassword { get; set; } = string.Empty;

        public string NewPassword { get; set; } = string.Empty;

        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
