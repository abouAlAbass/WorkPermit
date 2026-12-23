using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.EmailTemplates.Commands.SaveEmailTemplate;
using WorkPermit.Application.Features.EmailTemplates.Commands.SendTestEmail;
using WorkPermit.Application.Features.EmailTemplates.Queries.GetEmailTemplates;
using WorkPermit.Domain.Common;
using WorkPermit.Web.Helpers;

namespace WorkPermit.Web.Pages.EmailTemplates;

[Authorize]
public sealed class EditModel(IDispatcher dispatcher) : PageModel
{
    [BindProperty]
    public TemplateInput Input { get; set; } = new();

    [BindProperty]
    public string TestRecipientEmail { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(Guid? id, CancellationToken cancellationToken)
    {
        if (!id.HasValue)
        {
            return Page();
        }

        var result = await dispatcher.QueryAsync(new GetEmailTemplateByIdQuery(id.Value), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : NotFound();
        }

        var dto = result.Value;
        Input = new TemplateInput
        {
            Id = dto.Id,
            Code = dto.Code,
            Language = dto.Language,
            Name = dto.Name,
            SubjectTemplate = dto.SubjectTemplate,
            HtmlBodyTemplate = dto.HtmlBodyTemplate,
            TextBodyTemplate = dto.TextBodyTemplate,
            AllowedVariablesJson = dto.AllowedVariablesJson,
            ContainsSensitiveContent = dto.ContainsSensitiveContent
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new SaveEmailTemplateCommand(
                Input.Id,
                Input.Code,
                Input.Language,
                Input.Name,
                Input.SubjectTemplate,
                Input.HtmlBodyTemplate,
                Input.TextBodyTemplate,
                Input.AllowedVariablesJson,
                Input.ContainsSensitiveContent),
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Code == ErrorCode.Forbidden)
            {
                return RedirectToPage("/Auth/AccessDenied");
            }

            ModelState.AddResultErrors(result.Error, nameof(Input));
            return Page();
        }

        return RedirectToPage("/EmailTemplates/Index");
    }

    public async Task<IActionResult> OnPostSendTestAsync(CancellationToken cancellationToken)
    {
        if (!Input.Id.HasValue)
        {
            return BadRequest();
        }

        var result = await dispatcher.SendAsync(
            new SendTestEmailCommand(Input.Id.Value, TestRecipientEmail),
            cancellationToken);

        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }
        else
        {
            TempData["SuccessMessage"] = "OK";
        }

        return RedirectToPage(new { id = Input.Id });
    }

    public sealed class TemplateInput
    {
        public Guid? Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Language { get; set; } = "fr";

        public string Name { get; set; } = string.Empty;

        public string SubjectTemplate { get; set; } = string.Empty;

        public string HtmlBodyTemplate { get; set; } = string.Empty;

        public string TextBodyTemplate { get; set; } = string.Empty;

        public string AllowedVariablesJson { get; set; } = "[]";

        public bool ContainsSensitiveContent { get; set; }
    }
}
