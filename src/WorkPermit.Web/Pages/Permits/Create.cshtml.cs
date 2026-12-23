using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Departments.Queries.GetDepartments;
using WorkPermit.Application.Features.Permits.Commands.CreatePermit;
using WorkPermit.Application.Features.Users.Queries.GetUsers;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;
using WorkPermit.Web.Helpers;

namespace WorkPermit.Web.Pages.Permits;

[Authorize]
public sealed class CreateModel(
    IDispatcher dispatcher,
    ICurrentUserService currentUserService) : PageModel
{
    [BindProperty]
    public CreatePermitInput Input { get; set; } = new();

    public IReadOnlyList<DepartmentListItemDto> Departments { get; private set; } = [];

    public IReadOnlyList<UserListItemDto> Users { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!currentUserService.HasPermission(Permissions.PermitsCreate))
        {
            return RedirectToPage("/Auth/AccessDenied");
        }

        var now = DateTime.UtcNow;
        Input.PlannedStartUtc = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0, DateTimeKind.Utc).AddHours(1);
        Input.PlannedEndUtc = Input.PlannedStartUtc.AddHours(8);
        Input.DepartmentId = currentUserService.DepartmentId;

        await LoadLookupsAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(bool submitImmediately, CancellationToken cancellationToken)
    {
        var command = new CreatePermitCommand(
            Input.PermitType,
            Input.Title,
            Input.WorkDescription,
            Input.Location,
            Input.DepartmentId,
            Input.AtexZone,
            DateTime.SpecifyKind(Input.PlannedStartUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(Input.PlannedEndUtc, DateTimeKind.Utc),
            submitImmediately,
            Input.IgnitionSource,
            Input.LelReadingPct,
            Input.FireWatchUserId,
            Input.PerimeterRadiusMeters,
            Input.WorkCategory,
            Input.HasResidualHydrocarbons,
            Input.ToolingSummary,
            Input.EquipmentTag,
            Input.OxygenPct,
            Input.H2sPpm,
            Input.StandbyAttendantUserId,
            Input.RescuePlanRef,
            Input.MaxDepthMeters,
            Input.UtilityPlansVerified,
            Input.ShoringMethod,
            Input.GasTestRequired,
            Input.VoltageLevel,
            Input.LotoTagCode,
            Input.VoltageAbsenceVerified,
            Input.QualificationCode,
            Input.SourceType,
            Input.ExclusionRadiusMeters,
            Input.OffShiftWindow,
            Input.RadiationOfficerUserId,
            Input.InitialCertificates);

        var result = await dispatcher.SendAsync(command, cancellationToken);
        if (result.IsFailure)
        {
            ModelState.AddResultErrors(result.Error, nameof(Input));
            await LoadLookupsAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Permits/Details", new { id = result.Value });
    }

    private async Task LoadLookupsAsync(CancellationToken cancellationToken)
    {
        if (currentUserService.HasPermission(Permissions.DepartmentsRead))
        {
            var depts = await dispatcher.QueryAsync(new GetDepartmentsQuery(), cancellationToken);
            if (depts.IsSuccess)
            {
                Departments = depts.Value;
            }
        }

        if (currentUserService.HasPermission(Permissions.UsersRead))
        {
            var users = await dispatcher.QueryAsync(
                new GetUsersQuery(Search: null, IsActive: true, DepartmentId: null, RoleName: null, Page: 1, PageSize: 100),
                cancellationToken);
            if (users.IsSuccess)
            {
                Users = users.Value.Items;
            }
        }
    }

    public sealed class CreatePermitInput
    {
        public PermitType PermitType { get; set; } = PermitType.HotWork;
        public string Title { get; set; } = string.Empty;
        public string? WorkDescription { get; set; }
        public string? Location { get; set; }
        public Guid? DepartmentId { get; set; }
        public AtexZone AtexZone { get; set; } = AtexZone.None;
        public DateTime PlannedStartUtc { get; set; }
        public DateTime PlannedEndUtc { get; set; }

        // HotWork
        public string? IgnitionSource { get; set; }
        public decimal? LelReadingPct { get; set; }
        public Guid? FireWatchUserId { get; set; }
        public decimal? PerimeterRadiusMeters { get; set; }

        // ColdWork
        public string? WorkCategory { get; set; }
        public bool HasResidualHydrocarbons { get; set; }
        public string? ToolingSummary { get; set; }

        // ConfinedSpace
        public string? EquipmentTag { get; set; }
        public decimal? OxygenPct { get; set; }
        public decimal? H2sPpm { get; set; }
        public Guid? StandbyAttendantUserId { get; set; }
        public string? RescuePlanRef { get; set; }

        // Excavation
        public decimal? MaxDepthMeters { get; set; }
        public bool UtilityPlansVerified { get; set; }
        public string? ShoringMethod { get; set; }
        public bool GasTestRequired { get; set; }

        // ElectricalLoto
        public string? VoltageLevel { get; set; }
        public string? LotoTagCode { get; set; }
        public bool VoltageAbsenceVerified { get; set; }
        public string? QualificationCode { get; set; }

        // Radiography
        public string? SourceType { get; set; }
        public decimal? ExclusionRadiusMeters { get; set; }
        public string? OffShiftWindow { get; set; }
        public Guid? RadiationOfficerUserId { get; set; }

        public List<PermitCertificateType> InitialCertificates { get; set; } = [];
    }
}
