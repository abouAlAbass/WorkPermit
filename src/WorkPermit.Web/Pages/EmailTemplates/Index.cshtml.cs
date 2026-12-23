using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.EmailTemplates.Queries.GetEmailTemplates;
using WorkPermit.Domain.Common;

namespace WorkPermit.Web.Pages.EmailTemplates;

[Authorize]
public sealed class IndexModel(IDispatcher dispatcher) : PageModel
{
    public IReadOnlyList<EmailTemplateListItemDto> Items { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetEmailTemplatesQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : Page();
        }

        Items = result.Value;
        return Page();
    }
}
