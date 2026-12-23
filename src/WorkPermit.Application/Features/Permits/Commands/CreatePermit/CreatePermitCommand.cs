using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Permits.Commands.CreatePermit;

public sealed record CreatePermitCommand(
    PermitType PermitType,
    string Title,
    string? WorkDescription,
    string? Location,
    Guid? DepartmentId,
    AtexZone AtexZone,
    DateTime PlannedStartUtc,
    DateTime PlannedEndUtc,
    bool SubmitImmediately,
    string? IgnitionSource = null,
    decimal? LelReadingPct = null,
    Guid? FireWatchUserId = null,
    decimal? PerimeterRadiusMeters = null,
    string? WorkCategory = null,
    bool HasResidualHydrocarbons = false,
    string? ToolingSummary = null,
    string? EquipmentTag = null,
    decimal? OxygenPct = null,
    decimal? H2sPpm = null,
    Guid? StandbyAttendantUserId = null,
    string? RescuePlanRef = null,
    decimal? MaxDepthMeters = null,
    bool UtilityPlansVerified = false,
    string? ShoringMethod = null,
    bool GasTestRequired = false,
    string? VoltageLevel = null,
    string? LotoTagCode = null,
    bool VoltageAbsenceVerified = false,
    string? QualificationCode = null,
    string? SourceType = null,
    decimal? ExclusionRadiusMeters = null,
    string? OffShiftWindow = null,
    Guid? RadiationOfficerUserId = null,
    IReadOnlyList<PermitCertificateType>? InitialCertificates = null)
    : ICommand<Result<Guid>>, IAuthorizedRequest
{
    public string RequiredPermission => SubmitImmediately
        ? Permissions.PermitsSubmit
        : Permissions.PermitsCreate;
}

public sealed class CreatePermitCommandValidator : AbstractValidator<CreatePermitCommand>
{
    public CreatePermitCommandValidator()
    {
        RuleFor(x => x.PermitType).IsInEnum();
        RuleFor(x => x.AtexZone).IsInEnum();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.WorkDescription).MaximumLength(4000);
        RuleFor(x => x.Location).MaximumLength(200);

        RuleFor(x => x.PlannedEndUtc)
            .GreaterThan(x => x.PlannedStartUtc)
            .WithMessage("Planned end date must be strictly after planned start date.");

        RuleFor(x => x)
            .Must(x => (x.PlannedEndUtc - x.PlannedStartUtc) <= TimeSpan.FromDays(14))
            .WithName(nameof(CreatePermitCommand.PlannedEndUtc))
            .WithMessage("Permit validity window cannot exceed 14 days.");

        // Optional sanity bounds even in Draft mode when values are provided
        When(x => x.LelReadingPct.HasValue, () =>
        {
            RuleFor(x => x.LelReadingPct!.Value).InclusiveBetween(0m, 100m);
        });
        When(x => x.PerimeterRadiusMeters.HasValue, () =>
        {
            RuleFor(x => x.PerimeterRadiusMeters!.Value).GreaterThan(0m);
        });
        When(x => x.OxygenPct.HasValue, () =>
        {
            RuleFor(x => x.OxygenPct!.Value).InclusiveBetween(0m, 100m);
        });
        When(x => x.H2sPpm.HasValue, () =>
        {
            RuleFor(x => x.H2sPpm!.Value).GreaterThanOrEqualTo(0m);
        });
        When(x => x.MaxDepthMeters.HasValue, () =>
        {
            RuleFor(x => x.MaxDepthMeters!.Value).GreaterThan(0m);
        });
        When(x => x.ExclusionRadiusMeters.HasValue, () =>
        {
            RuleFor(x => x.ExclusionRadiusMeters!.Value).GreaterThan(0m);
        });

        // Strict submission rules when SubmitImmediately == true
        When(x => x.SubmitImmediately, () =>
        {
            RuleFor(x => x.WorkDescription).NotEmpty();
            RuleFor(x => x.Location).NotEmpty();

            When(x => x.PermitType == PermitType.HotWork, () =>
            {
                RuleFor(x => x.IgnitionSource).NotEmpty().MaximumLength(200);
                RuleFor(x => x.LelReadingPct)
                    .NotNull()
                    .InclusiveBetween(0m, 10m)
                    .WithMessage("LEL reading must be between 0% and 10% for Hot Work submission.");
                RuleFor(x => x.PerimeterRadiusMeters)
                    .NotNull()
                    .GreaterThan(0m);
                RuleFor(x => x.FireWatchUserId)
                    .NotNull()
                    .NotEqual(Guid.Empty);
            });

            When(x => x.PermitType == PermitType.ColdWork, () =>
            {
                RuleFor(x => x.WorkCategory).NotEmpty().MaximumLength(150);
                RuleFor(x => x.ToolingSummary).NotEmpty().MaximumLength(500);
            });

            When(x => x.PermitType == PermitType.ConfinedSpace, () =>
            {
                RuleFor(x => x.EquipmentTag).NotEmpty().MaximumLength(100);
                RuleFor(x => x.OxygenPct)
                    .NotNull()
                    .InclusiveBetween(19.5m, 23.5m)
                    .WithMessage("Oxygen level must be between 19.5% and 23.5% for Confined Space entry.");
                RuleFor(x => x.H2sPpm)
                    .NotNull()
                    .InclusiveBetween(0m, 10m)
                    .WithMessage("H2S concentration must be between 0 and 10 ppm.");
                RuleFor(x => x.StandbyAttendantUserId)
                    .NotNull()
                    .NotEqual(Guid.Empty);
                RuleFor(x => x.RescuePlanRef).NotEmpty().MaximumLength(200);
            });

            When(x => x.PermitType == PermitType.Excavation, () =>
            {
                RuleFor(x => x.MaxDepthMeters).NotNull().GreaterThan(0m);
                RuleFor(x => x.UtilityPlansVerified)
                    .Equal(true)
                    .WithMessage("Underground utility plans must be verified before submission.");
                RuleFor(x => x.ShoringMethod)
                    .NotEmpty()
                    .MaximumLength(200)
                    .When(x => x.MaxDepthMeters is >= 1.2m)
                    .WithMessage("Shoring method is required for excavations of 1.2m or deeper.");
            });

            When(x => x.PermitType == PermitType.ElectricalLoto, () =>
            {
                RuleFor(x => x.VoltageLevel).NotEmpty().MaximumLength(100);
                RuleFor(x => x.LotoTagCode).NotEmpty().MaximumLength(100);
                RuleFor(x => x.VoltageAbsenceVerified)
                    .Equal(true)
                    .WithMessage("Voltage absence must be verified before submission.");
                RuleFor(x => x.QualificationCode).NotEmpty().MaximumLength(100);
            });

            When(x => x.PermitType == PermitType.Radiography, () =>
            {
                RuleFor(x => x.SourceType).NotEmpty().MaximumLength(150);
                RuleFor(x => x.ExclusionRadiusMeters).NotNull().GreaterThan(0m);
                RuleFor(x => x.OffShiftWindow).NotEmpty().MaximumLength(150);
                RuleFor(x => x.RadiationOfficerUserId)
                    .NotNull()
                    .NotEqual(Guid.Empty);
            });
        });
    }
}

internal sealed class CreatePermitCommandHandler(
    IPermitWriteService permitWriteService,
    ICurrentUserService currentUserService)
    : ICommandHandler<CreatePermitCommand, Result<Guid>>
{
    public async Task<Result<Guid>> HandleAsync(CreatePermitCommand command, CancellationToken cancellationToken)
    {
        if (!currentUserService.UserId.HasValue)
        {
            return Result.Failure<Guid>(Error.Unauthorized());
        }

        if (command.SubmitImmediately && !currentUserService.HasPermission(Permissions.PermitsCreate))
        {
            return Result.Failure<Guid>(Error.Forbidden(
                "Auth.MissingPermission",
                $"Missing required permission '{Permissions.PermitsCreate}'."));
        }

        var departmentResult = DepartmentScopeGuard.ResolveWriteDepartment(currentUserService, command.DepartmentId);
        if (departmentResult.IsFailure)
        {
            return Result.Failure<Guid>(departmentResult.Error);
        }

        var request = new CreatePermitRequest(
            command.PermitType,
            command.Title,
            command.WorkDescription,
            command.Location,
            departmentResult.Value,
            currentUserService.UserId.Value,
            currentUserService.UserName,
            command.AtexZone,
            command.PlannedStartUtc,
            command.PlannedEndUtc,
            command.SubmitImmediately,
            command.PermitType == PermitType.HotWork
                ? new HotWorkDetailsDto(command.IgnitionSource, command.LelReadingPct, command.FireWatchUserId, null, command.PerimeterRadiusMeters)
                : null,
            command.PermitType == PermitType.ColdWork
                ? new ColdWorkDetailsDto(command.WorkCategory, command.HasResidualHydrocarbons, command.ToolingSummary)
                : null,
            command.PermitType == PermitType.ConfinedSpace
                ? new ConfinedSpaceDetailsDto(command.EquipmentTag, command.OxygenPct, command.H2sPpm, command.StandbyAttendantUserId, null, command.RescuePlanRef)
                : null,
            command.PermitType == PermitType.Excavation
                ? new ExcavationDetailsDto(command.MaxDepthMeters, command.UtilityPlansVerified, command.ShoringMethod, command.GasTestRequired)
                : null,
            command.PermitType == PermitType.ElectricalLoto
                ? new ElectricalLotoDetailsDto(command.VoltageLevel, command.LotoTagCode, command.VoltageAbsenceVerified, command.QualificationCode)
                : null,
            command.PermitType == PermitType.Radiography
                ? new RadiographyDetailsDto(command.SourceType, command.ExclusionRadiusMeters, command.OffShiftWindow, command.RadiationOfficerUserId, null)
                : null,
            command.InitialCertificates ?? []);

        return await permitWriteService.CreateAsync(request, cancellationToken);
    }
}
