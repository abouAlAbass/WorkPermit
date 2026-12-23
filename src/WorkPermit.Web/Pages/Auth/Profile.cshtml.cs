using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Auth.Commands.UpdateProfile;
using WorkPermit.Application.Features.Auth.Queries.GetProfile;
using WorkPermit.Web.Helpers;
using WorkPermit.Web.Resources;

namespace WorkPermit.Web.Pages.Auth;

[Authorize]
public sealed class ProfileModel(
    IDispatcher dispatcher,
    IStringLocalizer<SharedResources> localizer) : PageModel
{
    public UserProfileDto? Profile { get; private set; }

    [BindProperty]
    public ProfileInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetProfileQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return RedirectToPage("/Auth/Login");
        }

        Profile = result.Value;
        Input = new ProfileInput
        {
            FirstName = Profile.FirstName,
            LastName = Profile.LastName,
            PhoneNumber = Profile.PhoneNumber
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new UpdateProfileCommand(Input.FirstName, Input.LastName, Input.PhoneNumber),
            cancellationToken);

        if (result.IsFailure)
        {
            ModelState.AddResultErrors(result.Error, nameof(Input));
            var reload = await dispatcher.QueryAsync(new GetProfileQuery(), cancellationToken);
            if (reload.IsSuccess)
            {
                Profile = reload.Value;
            }
            return Page();
        }

        TempData["SuccessMessage"] = localizer["Profile_UpdatedSuccess"].Value;
        return RedirectToPage();
    }

    public sealed class ProfileInput
    {
        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }
    }
}
