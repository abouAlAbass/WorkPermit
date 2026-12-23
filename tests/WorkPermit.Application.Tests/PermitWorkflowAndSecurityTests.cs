using NSubstitute;
using Shouldly;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Application.Features.Permits.Commands.CreatePermit;
using WorkPermit.Application.Features.Permits.Queries.GetPermitDetails;
using WorkPermit.Application.Features.Permits.Queries.GetPermits;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;
using Xunit;

namespace WorkPermit.Application.Tests;

public sealed class PermitWorkflowAndSecurityTests
{
    private readonly CreatePermitCommandValidator _validator = new();

    [Fact]
    public void CreatePermitValidator_AllowsPartialHotWorkInDraftMode()
    {
        var now = DateTime.UtcNow;
        var cmd = new CreatePermitCommand(
            PermitType.HotWork,
            "Draft hot work",
            WorkDescription: null,
            Location: null,
            DepartmentId: null,
            AtexZone.Zone2,
            now.AddHours(1),
            now.AddHours(5),
            SubmitImmediately: false);

        var result = _validator.Validate(cmd);
        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void CreatePermitValidator_RejectsHotWorkSubmissionWhenLelExceeds10Pct()
    {
        var now = DateTime.UtcNow;
        var cmd = new CreatePermitCommand(
            PermitType.HotWork,
            "Hot work submit",
            "Grinding on pipe rack",
            "Unit 300",
            Guid.CreateVersion7(),
            AtexZone.Zone1,
            now.AddHours(1),
            now.AddHours(5),
            SubmitImmediately: true,
            IgnitionSource: "Angle grinder",
            LelReadingPct: 12.5m,
            FireWatchUserId: Guid.CreateVersion7(),
            PerimeterRadiusMeters: 10m);

        var result = _validator.Validate(cmd);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreatePermitCommand.LelReadingPct));
    }

    [Fact]
    public void CreatePermitValidator_RejectsConfinedSpaceSubmissionWithUnsafeAtmosphere()
    {
        var now = DateTime.UtcNow;
        var cmd = new CreatePermitCommand(
            PermitType.ConfinedSpace,
            "Tank V-101 internal inspection",
            "Visual weld inspection",
            "Tank Farm",
            Guid.CreateVersion7(),
            AtexZone.Zone1,
            now.AddHours(1),
            now.AddHours(4),
            SubmitImmediately: true,
            EquipmentTag: "V-101",
            OxygenPct: 18.0m,
            H2sPpm: 15.0m,
            StandbyAttendantUserId: Guid.CreateVersion7(),
            RescuePlanRef: "RP-2026-01");

        var result = _validator.Validate(cmd);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreatePermitCommand.OxygenPct));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreatePermitCommand.H2sPpm));
    }

    [Fact]
    public void CreatePermitValidator_RejectsElectricalLotoSubmissionWithoutVoltageAbsenceVerification()
    {
        var now = DateTime.UtcNow;
        var cmd = new CreatePermitCommand(
            PermitType.ElectricalLoto,
            "MCC Breaker replacement",
            "Replace feeder breaker",
            "Substation B",
            Guid.CreateVersion7(),
            AtexZone.None,
            now.AddHours(1),
            now.AddHours(4),
            SubmitImmediately: true,
            VoltageLevel: "6.6 kV",
            LotoTagCode: "LOTO-442",
            VoltageAbsenceVerified: false,
            QualificationCode: "H2V");

        var result = _validator.Validate(cmd);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreatePermitCommand.VoltageAbsenceVerified));
    }

    [Fact]
    public async Task GetPermitsQueryHandler_EnforcesDepartmentIsolationForRequestor()
    {
        var deptA = Guid.CreateVersion7();
        var deptB = Guid.CreateVersion7();

        var readService = Substitute.For<IPermitReadService>();
        readService.GetPagedAsync(
                Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<PermitType?>(), Arg.Any<PermitStatus?>(),
                Arg.Any<string?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<PermitListItemDto>([], 0, 1, 20));

        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.IsAuthenticated.Returns(true);
        currentUser.DepartmentId.Returns(deptA);
        currentUser.HasPermission(Permissions.PermitsReadAllDepartments).Returns(false);

        var handler = new GetPermitsQueryHandler(readService, currentUser);

        // Requesting another department must be Forbidden
        var crossDeptResult = await handler.HandleAsync(new GetPermitsQuery(DepartmentId: deptB), CancellationToken.None);
        crossDeptResult.IsFailure.ShouldBeTrue();
        crossDeptResult.Error.Code.ShouldBe(ErrorCode.Forbidden);

        // Requesting without filter automatically scopes to deptA
        var ownDeptResult = await handler.HandleAsync(new GetPermitsQuery(DepartmentId: null), CancellationToken.None);
        ownDeptResult.IsSuccess.ShouldBeTrue();
        await readService.Received(1).GetPagedAsync(
            deptA, null, null, null, null, 1, 20, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetPermitDetailsQueryHandler_BlocksCrossDepartmentReadForNonAdmin()
    {
        var deptA = Guid.CreateVersion7();
        var deptB = Guid.CreateVersion7();
        var permitId = Guid.CreateVersion7();

        var readService = Substitute.For<IPermitReadService>();
        readService.GetByIdAsync(permitId, Arg.Any<CancellationToken>())
            .Returns(new PermitDetailsDto(
                permitId, "PTW-HW-1", PermitType.HotWork, PermitStatus.Draft,
                "Test", "Desc", "Loc", deptB, "MAINT", "Maintenance",
                Guid.CreateVersion7(), "John", AtexZone.None,
                DateTime.UtcNow, DateTime.UtcNow.AddHours(4),
                Guid.CreateVersion7(), DateTime.UtcNow,
                null, null, null, null, null, null, null,
                null, null, null, null, null, null, [], []));

        var currentUser = Substitute.For<ICurrentUserService>();
        currentUser.IsAuthenticated.Returns(true);
        currentUser.DepartmentId.Returns(deptA);
        currentUser.HasPermission(Permissions.PermitsReadAllDepartments).Returns(false);

        var handler = new GetPermitDetailsQueryHandler(readService, currentUser);
        var result = await handler.HandleAsync(new GetPermitDetailsQuery(permitId), CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(ErrorCode.Forbidden);
    }
}
