using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Departments.Queries.GetDepartments;
using WorkPermit.Application.Features.Roles.Queries.GetRoles;
using WorkPermit.Application.Features.Users.Commands.ManageUsers;
using WorkPermit.Application.Features.Users.Queries.GetUsers;
using WorkPermit.Domain.Common;
using WorkPermit.Web.Helpers;

namespace WorkPermit.Web.Pages.Users;

[Authorize]
public sealed class EditModel(IDispatcher dispatcher) : PageModel
{
    [BindProperty]
    public UserInput Input { get; set; } = new();

    public IReadOnlyList<DepartmentListItemDto> Departments { get; private set; } = [];

    public IReadOnlyList<RoleListItemDto> AvailableRoles { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(Guid? id, CancellationToken cancellationToken)
    {
        await LoadLookupsAsync(cancellationToken);

        if (!id.HasValue)
        {
            return Page();
        }

        var result = await dispatcher.QueryAsync(new GetUserByIdQuery(id.Value), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : NotFound();
        }

        var u = result.Value;
        Input = new UserInput
        {
            Id = u.Id,
            Email = u.Email,
            FirstName = u.FirstName,
            LastName = u.LastName,
            PhoneNumber = u.PhoneNumber,
            DepartmentId = u.DepartmentId,
            Roles = u.Roles.ToList()
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        WorkPermit.Domain.Common.IResult result = Input.Id.HasValue
            ? await dispatcher.SendAsync(
                new UpdateUserCommand(Input.Id.Value, Input.FirstName, Input.LastName, Input.PhoneNumber, Input.DepartmentId, Input.Roles),
                cancellationToken)
            : await dispatcher.SendAsync(
                new CreateUserCommand(Input.Email, Input.FirstName, Input.LastName, Input.PhoneNumber, Input.DepartmentId, Input.Roles),
                cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Code == ErrorCode.Forbidden)
            {
                return RedirectToPage("/Auth/AccessDenied");
            }

            ModelState.AddResultErrors(result.Error, nameof(Input));
            await LoadLookupsAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Users/Index");
    }

    private async Task LoadLookupsAsync(CancellationToken cancellationToken)
    {
        var deptResult = await dispatcher.QueryAsync(new GetDepartmentsQuery(), cancellationToken);
        if (deptResult.IsSuccess)
        {
            Departments = deptResult.Value;
        }

        var roleResult = await dispatcher.QueryAsync(new GetRolesQuery(), cancellationToken);
        if (roleResult.IsSuccess)
        {
            AvailableRoles = roleResult.Value;
        }
    }

    public sealed class UserInput
    {
        public Guid? Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }

        public Guid? DepartmentId { get; set; }

        public List<string> Roles { get; set; } = [];
    }
}
