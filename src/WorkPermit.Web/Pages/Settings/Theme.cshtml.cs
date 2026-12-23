using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.Auth.Commands.UpdateUserTheme;
using WorkPermit.Web.Helpers;

namespace WorkPermit.Web.Pages.Settings;

[Authorize]
public sealed class ThemeModel(IDispatcher dispatcher) : PageModel
{
    public async Task<IActionResult> OnPostAsync([FromForm] string theme, CancellationToken cancellationToken)
    {
        if (!ThemeResolver.TryParseThemeKey(theme, out var parsed))
        {
            return BadRequest();
        }

        var result = await dispatcher.SendAsync(new UpdateUserThemeCommand(parsed), cancellationToken);
        return result.IsSuccess ? new NoContentResult() : BadRequest();
    }
}
