using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Interfaces;

namespace WorkPermit.Web.Pages;

[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ErrorModel(ICorrelationContext correlationContext) : PageModel
{
    public string CorrelationId { get; private set; } = string.Empty;

    public void OnGet()
    {
        CorrelationId = correlationContext.CorrelationId;
    }
}
