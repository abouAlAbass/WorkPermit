using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Permits;

internal static class DepartmentScopeGuard
{
    public static Result<Guid?> ResolveReadDepartment(
        ICurrentUserService currentUser,
        Guid? requestedDepartmentId)
    {
        if (currentUser.HasPermission(Permissions.PermitsReadAllDepartments))
        {
            return Result.Success(requestedDepartmentId);
        }

        if (!currentUser.DepartmentId.HasValue)
        {
            return Result.Failure<Guid?>(Error.Forbidden(
                "Permits.DepartmentRequired",
                "User account must be assigned to a department to access work permits."));
        }

        if (requestedDepartmentId.HasValue && requestedDepartmentId.Value != currentUser.DepartmentId.Value)
        {
            return Result.Failure<Guid?>(Error.Forbidden(
                "Permits.CrossDepartmentAccessDenied",
                "Access to permits belonging to another department is forbidden."));
        }

        return Result.Success<Guid?>(currentUser.DepartmentId.Value);
    }

    public static Result<Guid> ResolveWriteDepartment(
        ICurrentUserService currentUser,
        Guid? requestedDepartmentId)
    {
        if (currentUser.HasPermission(Permissions.PermitsReadAllDepartments))
        {
            var effective = requestedDepartmentId ?? currentUser.DepartmentId;
            if (!effective.HasValue || effective.Value == Guid.Empty)
            {
                return Result.Failure<Guid>(Error.Validation(
                    "DepartmentId",
                    "Permits.DepartmentRequired",
                    "A target department must be specified."));
            }

            return Result.Success(effective.Value);
        }

        if (!currentUser.DepartmentId.HasValue)
        {
            return Result.Failure<Guid>(Error.Forbidden(
                "Permits.DepartmentRequired",
                "User account must be assigned to a department to create or modify work permits."));
        }

        if (requestedDepartmentId.HasValue &&
            requestedDepartmentId.Value != Guid.Empty &&
            requestedDepartmentId.Value != currentUser.DepartmentId.Value)
        {
            return Result.Failure<Guid>(Error.Forbidden(
                "Permits.CrossDepartmentAccessDenied",
                "Cannot create or modify permits in another department."));
        }

        return Result.Success(currentUser.DepartmentId.Value);
    }

    public static Result EnsureCanAccessDepartment(ICurrentUserService currentUser, Guid targetDepartmentId)
    {
        if (currentUser.HasPermission(Permissions.PermitsReadAllDepartments))
        {
            return Result.Success();
        }

        if (!currentUser.DepartmentId.HasValue)
        {
            return Result.Failure(Error.Forbidden(
                "Permits.DepartmentRequired",
                "User account must be assigned to a department."));
        }

        if (currentUser.DepartmentId.Value != targetDepartmentId)
        {
            return Result.Failure(Error.Forbidden(
                "Permits.CrossDepartmentAccessDenied",
                "Access to permits belonging to another department is forbidden."));
        }

        return Result.Success();
    }
}

internal static class PermitSubmissionRules
{
    public static IReadOnlyList<ValidationError> ValidateForSubmission(PermitDetailsDto permit)
    {
        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(permit.Title))
        {
            errors.Add(new ValidationError("Title", "Permit.TitleRequired", "Permit title is required."));
        }

        if (string.IsNullOrWhiteSpace(permit.WorkDescription))
        {
            errors.Add(new ValidationError("WorkDescription", "Permit.WorkDescriptionRequired", "Work description is required before submission."));
        }

        if (string.IsNullOrWhiteSpace(permit.Location))
        {
            errors.Add(new ValidationError("Location", "Permit.LocationRequired", "Work location is required before submission."));
        }

        if (permit.PlannedEndUtc <= permit.PlannedStartUtc)
        {
            errors.Add(new ValidationError("PlannedEndUtc", "Permit.InvalidDateRange", "Planned end date must be strictly after planned start date."));
        }

        switch (permit.PermitType)
        {
            case PermitType.HotWork:
                ValidateHotWork(permit.HotWork, errors);
                break;
            case PermitType.ColdWork:
                ValidateColdWork(permit.ColdWork, errors);
                break;
            case PermitType.ConfinedSpace:
                ValidateConfinedSpace(permit.ConfinedSpace, errors);
                break;
            case PermitType.Excavation:
                ValidateExcavation(permit.Excavation, errors);
                break;
            case PermitType.ElectricalLoto:
                ValidateElectricalLoto(permit.ElectricalLoto, errors);
                break;
            case PermitType.Radiography:
                ValidateRadiography(permit.Radiography, errors);
                break;
        }

        return errors;
    }

    private static void ValidateHotWork(HotWorkDetailsDto? hw, List<ValidationError> errors)
    {
        if (hw is null)
        {
            errors.Add(new ValidationError("HotWork", "Permit.HotWorkRequired", "Hot work details are required."));
            return;
        }

        if (string.IsNullOrWhiteSpace(hw.IgnitionSource))
        {
            errors.Add(new ValidationError("IgnitionSource", "Permit.HotWork.IgnitionSourceRequired", "Ignition source is required for Hot Work submission."));
        }

        if (!hw.LelReadingPct.HasValue || hw.LelReadingPct.Value < 0m || hw.LelReadingPct.Value > 10m)
        {
            errors.Add(new ValidationError("LelReadingPct", "Permit.HotWork.InvalidLel", "LEL reading must be between 0% and 10% for Hot Work submission."));
        }

        if (!hw.PerimeterRadiusMeters.HasValue || hw.PerimeterRadiusMeters.Value <= 0m)
        {
            errors.Add(new ValidationError("PerimeterRadiusMeters", "Permit.HotWork.InvalidPerimeter", "Safety perimeter radius must be greater than 0 meters."));
        }

        if (!hw.FireWatchUserId.HasValue || hw.FireWatchUserId.Value == Guid.Empty)
        {
            errors.Add(new ValidationError("FireWatchUserId", "Permit.HotWork.FireWatchRequired", "A fire watch user must be assigned for Hot Work submission."));
        }
    }

    private static void ValidateColdWork(ColdWorkDetailsDto? cw, List<ValidationError> errors)
    {
        if (cw is null)
        {
            errors.Add(new ValidationError("ColdWork", "Permit.ColdWorkRequired", "Cold work details are required."));
            return;
        }

        if (string.IsNullOrWhiteSpace(cw.WorkCategory))
        {
            errors.Add(new ValidationError("WorkCategory", "Permit.ColdWork.CategoryRequired", "Work category is required for Cold Work submission."));
        }

        if (string.IsNullOrWhiteSpace(cw.ToolingSummary))
        {
            errors.Add(new ValidationError("ToolingSummary", "Permit.ColdWork.ToolingRequired", "Tooling summary is required for Cold Work submission."));
        }
    }

    private static void ValidateConfinedSpace(ConfinedSpaceDetailsDto? cs, List<ValidationError> errors)
    {
        if (cs is null)
        {
            errors.Add(new ValidationError("ConfinedSpace", "Permit.ConfinedSpaceRequired", "Confined space details are required."));
            return;
        }

        if (string.IsNullOrWhiteSpace(cs.EquipmentTag))
        {
            errors.Add(new ValidationError("EquipmentTag", "Permit.ConfinedSpace.EquipmentTagRequired", "Equipment tag is required for Confined Space submission."));
        }

        if (!cs.OxygenPct.HasValue || cs.OxygenPct.Value < 19.5m || cs.OxygenPct.Value > 23.5m)
        {
            errors.Add(new ValidationError("OxygenPct", "Permit.ConfinedSpace.InvalidOxygen", "Oxygen reading must be between 19.5% and 23.5%."));
        }

        if (!cs.H2sPpm.HasValue || cs.H2sPpm.Value < 0m || cs.H2sPpm.Value > 10m)
        {
            errors.Add(new ValidationError("H2sPpm", "Permit.ConfinedSpace.InvalidH2s", "H2S reading must be between 0 and 10 ppm."));
        }

        if (!cs.StandbyAttendantUserId.HasValue || cs.StandbyAttendantUserId.Value == Guid.Empty)
        {
            errors.Add(new ValidationError("StandbyAttendantUserId", "Permit.ConfinedSpace.StandbyRequired", "A standby attendant must be assigned."));
        }

        if (string.IsNullOrWhiteSpace(cs.RescuePlanRef))
        {
            errors.Add(new ValidationError("RescuePlanRef", "Permit.ConfinedSpace.RescuePlanRequired", "A rescue plan reference is required."));
        }
    }

    private static void ValidateExcavation(ExcavationDetailsDto? ex, List<ValidationError> errors)
    {
        if (ex is null)
        {
            errors.Add(new ValidationError("Excavation", "Permit.ExcavationRequired", "Excavation details are required."));
            return;
        }

        if (!ex.MaxDepthMeters.HasValue || ex.MaxDepthMeters.Value <= 0m)
        {
            errors.Add(new ValidationError("MaxDepthMeters", "Permit.Excavation.InvalidDepth", "Maximum excavation depth must be strictly positive."));
        }

        if (!ex.UtilityPlansVerified)
        {
            errors.Add(new ValidationError("UtilityPlansVerified", "Permit.Excavation.UtilityPlansRequired", "Underground utility plans must be verified before submission."));
        }

        if (ex.MaxDepthMeters.HasValue && ex.MaxDepthMeters.Value >= 1.2m && string.IsNullOrWhiteSpace(ex.ShoringMethod))
        {
            errors.Add(new ValidationError("ShoringMethod", "Permit.Excavation.ShoringRequired", "Shoring method is required for excavations of 1.2 meters or deeper."));
        }
    }

    private static void ValidateElectricalLoto(ElectricalLotoDetailsDto? el, List<ValidationError> errors)
    {
        if (el is null)
        {
            errors.Add(new ValidationError("ElectricalLoto", "Permit.ElectricalLotoRequired", "Electrical LOTO details are required."));
            return;
        }

        if (string.IsNullOrWhiteSpace(el.VoltageLevel))
        {
            errors.Add(new ValidationError("VoltageLevel", "Permit.ElectricalLoto.VoltageLevelRequired", "Voltage level is required."));
        }

        if (string.IsNullOrWhiteSpace(el.LotoTagCode))
        {
            errors.Add(new ValidationError("LotoTagCode", "Permit.ElectricalLoto.LotoTagRequired", "LOTO tag code is required."));
        }

        if (!el.VoltageAbsenceVerified)
        {
            errors.Add(new ValidationError("VoltageAbsenceVerified", "Permit.ElectricalLoto.VoltageAbsenceRequired", "Absence of voltage must be verified before submission."));
        }

        if (string.IsNullOrWhiteSpace(el.QualificationCode))
        {
            errors.Add(new ValidationError("QualificationCode", "Permit.ElectricalLoto.QualificationRequired", "Electrical qualification code is required."));
        }
    }

    private static void ValidateRadiography(RadiographyDetailsDto? rad, List<ValidationError> errors)
    {
        if (rad is null)
        {
            errors.Add(new ValidationError("Radiography", "Permit.RadiographyRequired", "Radiography details are required."));
            return;
        }

        if (string.IsNullOrWhiteSpace(rad.SourceType))
        {
            errors.Add(new ValidationError("SourceType", "Permit.Radiography.SourceTypeRequired", "Radiation source type is required."));
        }

        if (!rad.ExclusionRadiusMeters.HasValue || rad.ExclusionRadiusMeters.Value <= 0m)
        {
            errors.Add(new ValidationError("ExclusionRadiusMeters", "Permit.Radiography.InvalidExclusionRadius", "Exclusion radius must be strictly positive."));
        }

        if (string.IsNullOrWhiteSpace(rad.OffShiftWindow))
        {
            errors.Add(new ValidationError("OffShiftWindow", "Permit.Radiography.OffShiftWindowRequired", "Off-shift execution window is required."));
        }

        if (!rad.RadiationOfficerUserId.HasValue || rad.RadiationOfficerUserId.Value == Guid.Empty)
        {
            errors.Add(new ValidationError("RadiationOfficerUserId", "Permit.Radiography.OfficerRequired", "A radiation protection officer must be assigned."));
        }
    }
}
