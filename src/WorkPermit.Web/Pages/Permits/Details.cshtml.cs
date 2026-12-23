using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Permits.Commands.AddPermitCertificate;
using WorkPermit.Application.Features.Permits.Commands.ApprovePermit;
using WorkPermit.Application.Features.Permits.Commands.RejectPermit;
using WorkPermit.Application.Features.Permits.Commands.SubmitPermit;
using WorkPermit.Application.Features.Permits.Queries.GetPermitDetails;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Web.Pages.Permits;

[Authorize]
public sealed class DetailsModel(IDispatcher dispatcher) : PageModel
{
    public PermitDetailsDto? Permit { get; private set; }

    [BindProperty]
    public AddCertificateInput NewCertificate { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.QueryAsync(new GetPermitDetailsQuery(id), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error.Code == ErrorCode.Forbidden)
            {
                return RedirectToPage("/Auth/AccessDenied");
            }

            if (result.Error.Code == ErrorCode.NotFound)
            {
                return NotFound();
            }

            TempData["ErrorMessage"] = result.Error.Message;
            return RedirectToPage("/Index");
        }

        Permit = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostSubmitAsync(
        Guid id,
        Guid concurrencyStamp,
        string? comment,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new SubmitPermitCommand(id, concurrencyStamp, comment), cancellationToken);
        SetFeedback(result, "Permit submitted for approval.");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostApproveAsync(
        Guid id,
        Guid concurrencyStamp,
        string? comment,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new ApprovePermitCommand(id, concurrencyStamp, comment), cancellationToken);
        SetFeedback(result, "Permit approved.");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRejectAsync(
        Guid id,
        Guid concurrencyStamp,
        string reason,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(new RejectPermitCommand(id, concurrencyStamp, reason), cancellationToken);
        SetFeedback(result, "Permit rejected.");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAddCertificateAsync(
        Guid id,
        Guid concurrencyStamp,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.SendAsync(
            new AddPermitCertificateCommand(
                id,
                concurrencyStamp,
                NewCertificate.CertificateType,
                NewCertificate.CertificateNumber,
                DateTime.UtcNow,
                NewCertificate.ExpiresAtUtc.HasValue
                    ? DateTime.SpecifyKind(NewCertificate.ExpiresAtUtc.Value, DateTimeKind.Utc)
                    : null,
                NewCertificate.Notes),
            cancellationToken);

        SetFeedback(result, "Certificate attached.");
        return RedirectToPage(new { id });
    }

    private void SetFeedback(WorkPermit.Domain.Common.IResult result, string successMessage)
    {
        if (result.IsSuccess)
        {
            TempData["SuccessMessage"] = successMessage;
            return;
        }

        if (result.Error.ValidationErrors is { Count: > 0 })
        {
            TempData["ErrorMessage"] = string.Join(" | ", result.Error.ValidationErrors.Select(e => e.Message));
        }
        else
        {
            TempData["ErrorMessage"] = result.Error.Message;
        }
    }

    public sealed class AddCertificateInput
    {
        public PermitCertificateType CertificateType { get; set; } = PermitCertificateType.GasTest;
        public string CertificateNumber { get; set; } = string.Empty;
        public DateTime? ExpiresAtUtc { get; set; }
        public string? Notes { get; set; }
    }
}
