using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.Settings.Commands.UpdateOrganizationSettings;
using WorkPermit.Application.Features.Settings.Queries.GetOrganizationSettings;
using WorkPermit.Domain.Enums;
using WorkPermit.Web.Helpers;
using WorkPermit.Web.Resources;

namespace WorkPermit.Web.Pages.Settings;

[Authorize]
public sealed class IndexModel(
    IDispatcher dispatcher,
    IStringLocalizer<SharedResources> localizer) : PageModel
{
    public IReadOnlyList<string> BrandColorKeys { get; } =
    [
        "indigo", "blue", "teal", "emerald", "amber", "crimson", "purple", "slate"
    ];

    [BindProperty]
    public SettingsInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetOrganizationSettingsQuery(), cancellationToken);
        if (result.IsSuccess)
        {
            Input = new SettingsInput
            {
                DefaultTheme = result.Value.DefaultTheme,
                BrandColorKey = result.Value.BrandColorKey
            };
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new UpdateOrganizationSettingsCommand(Input.DefaultTheme, Input.BrandColorKey),
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Code == WorkPermit.Domain.Common.ErrorCode.Forbidden)
            {
                return RedirectToPage("/Auth/AccessDenied");
            }

            ModelState.AddResultErrors(result.Error, nameof(Input));
            return Page();
        }

        TempData["SuccessMessage"] = localizer["Settings_SavedSuccess"].Value;
        return RedirectToPage();
    }

    public sealed class SettingsInput
    {
        public ThemeMode DefaultTheme { get; set; } = ThemeMode.Light;

        public string BrandColorKey { get; set; } = "indigo";
    }
}
