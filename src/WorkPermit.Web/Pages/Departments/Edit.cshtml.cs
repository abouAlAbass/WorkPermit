using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Departments.Commands.ManageDepartments;
using WorkPermit.Application.Features.Departments.Queries.GetDepartments;
using WorkPermit.Domain.Common;
using WorkPermit.Web.Helpers;

namespace WorkPermit.Web.Pages.Departments;

[Authorize]
public sealed class EditModel(IDispatcher dispatcher) : PageModel
{
    [BindProperty]
    public DepartmentInput Input { get; set; } = new();

    public IReadOnlyList<DepartmentListItemDto> AllDepartments { get; private set; } = [];

    public IReadOnlyList<DepartmentMemberDto> Members { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(Guid? id, CancellationToken cancellationToken)
    {
        var allResult = await dispatcher.QueryAsync(new GetDepartmentsQuery(), cancellationToken);
        if (allResult.IsSuccess)
        {
            AllDepartments = allResult.Value;
        }

        if (!id.HasValue)
        {
            return Page();
        }

        var result = await dispatcher.QueryAsync(new GetDepartmentByIdQuery(id.Value), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.Code == ErrorCode.Forbidden ? RedirectToPage("/Auth/AccessDenied") : NotFound();
        }

        var d = result.Value;
        Input = new DepartmentInput
        {
            Id = d.Id,
            Code = d.Code,
            Name = d.Name,
            Description = d.Description,
            ParentDepartmentId = d.ParentDepartmentId,
            ManagerUserId = d.ManagerUserId
        };
        Members = d.Members;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        WorkPermit.Domain.Common.IResult result = Input.Id.HasValue
            ? await dispatcher.SendAsync(
                new UpdateDepartmentCommand(Input.Id.Value, Input.Code, Input.Name, Input.Description, Input.ParentDepartmentId, Input.ManagerUserId),
                cancellationToken)
            : await dispatcher.SendAsync(
                new CreateDepartmentCommand(Input.Code, Input.Name, Input.Description, Input.ParentDepartmentId, Input.ManagerUserId),
                cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Code == ErrorCode.Forbidden)
            {
                return RedirectToPage("/Auth/AccessDenied");
            }

            ModelState.AddResultErrors(result.Error, nameof(Input));
            var allResult = await dispatcher.QueryAsync(new GetDepartmentsQuery(), cancellationToken);
            if (allResult.IsSuccess)
            {
                AllDepartments = allResult.Value;
            }
            return Page();
        }

        return RedirectToPage("/Departments/Index");
    }

    public sealed class DepartmentInput
    {
        public Guid? Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public Guid? ParentDepartmentId { get; set; }

        public Guid? ManagerUserId { get; set; }
    }
}
