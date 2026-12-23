using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.Roles.Commands.ManageRoles;
using WorkPermit.Application.Features.Roles.Queries.GetRoles;
using WorkPermit.Domain.Common;
using WorkPermit.Web.Helpers;

namespace WorkPermit.Web.Pages.Roles;

[Authorize]
public sealed class EditModel(IDispatcher dispatcher) : PageModel
{
    [BindProperty]
    public RoleInput Input { get; set; } = new();

    public bool IsSystemRole { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid? id, CancellationToken cancellationToken)
    {
        if (!id.HasValue)
        {
            return Page();
        }

        var result = await dispatcher.QueryAsync(new GetRoleByIdQuery(id.Value), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : NotFound();
        }

        var r = result.Value;
        IsSystemRole = r.IsSystemRole;
        Input = new RoleInput
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description,
            PermissionsList = r.Permissions.ToList()
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        WorkPermit.Domain.Common.IResult result = Input.Id.HasValue
            ? await dispatcher.SendAsync(
                new UpdateRoleCommand(Input.Id.Value, Input.Name, Input.Description, Input.PermissionsList),
                cancellationToken)
            : await dispatcher.SendAsync(
                new CreateRoleCommand(Input.Name, Input.Description, Input.PermissionsList),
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

        return RedirectToPage("/Roles/Index");
    }

    public sealed class RoleInput
    {
        public Guid? Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public List<string> PermissionsList { get; set; } = [];
    }
}
