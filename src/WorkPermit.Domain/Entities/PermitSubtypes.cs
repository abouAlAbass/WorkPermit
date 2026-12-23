using WorkPermit.Domain.Enums;

namespace WorkPermit.Domain.Entities;

public sealed class HotWorkPermit : PermitRequest
{
    private HotWorkPermit()
    {
    }

    public string? IgnitionSource { get; private set; }

    public decimal? LelReadingPct { get; private set; }

    public Guid? FireWatchUserId { get; private set; }

    public decimal? PerimeterRadiusMeters { get; private set; }

    public static HotWorkPermit Create(
        string permitNumber,
        string title,
        string? workDescription,
        string? location,
        Guid departmentId,
        Guid requestorId,
        AtexZone atexZone,
        DateTime plannedStartUtc,
        DateTime plannedEndUtc,
        string? ignitionSource,
        decimal? lelReadingPct,
        Guid? fireWatchUserId,
        decimal? perimeterRadiusMeters,
        string? actorUserName,
        DateTime occurredAtUtc)
    {
        var permit = new HotWorkPermit
        {
            IgnitionSource = string.IsNullOrWhiteSpace(ignitionSource) ? null : ignitionSource.Trim(),
            LelReadingPct = lelReadingPct,
            FireWatchUserId = fireWatchUserId,
            PerimeterRadiusMeters = perimeterRadiusMeters
        };

        permit.InitializeBase(
            permitNumber,
            PermitType.HotWork,
            title,
            workDescription,
            location,
            departmentId,
            requestorId,
            atexZone,
            plannedStartUtc,
            plannedEndUtc,
            actorUserName,
            occurredAtUtc);

        return permit;
    }

    public void UpdateHotWorkDetails(
        string? ignitionSource,
        decimal? lelReadingPct,
        Guid? fireWatchUserId,
        decimal? perimeterRadiusMeters)
    {
        IgnitionSource = string.IsNullOrWhiteSpace(ignitionSource) ? null : ignitionSource.Trim();
        LelReadingPct = lelReadingPct;
        FireWatchUserId = fireWatchUserId;
        PerimeterRadiusMeters = perimeterRadiusMeters;
        TouchConcurrencyStamp();
    }
}

public sealed class ColdWorkPermit : PermitRequest
{
    private ColdWorkPermit()
    {
    }

    public string? WorkCategory { get; private set; }

    public bool HasResidualHydrocarbons { get; private set; }

    public string? ToolingSummary { get; private set; }

    public static ColdWorkPermit Create(
        string permitNumber,
        string title,
        string? workDescription,
        string? location,
        Guid departmentId,
        Guid requestorId,
        AtexZone atexZone,
        DateTime plannedStartUtc,
        DateTime plannedEndUtc,
        string? workCategory,
        bool hasResidualHydrocarbons,
        string? toolingSummary,
        string? actorUserName,
        DateTime occurredAtUtc)
    {
        var permit = new ColdWorkPermit
        {
            WorkCategory = string.IsNullOrWhiteSpace(workCategory) ? null : workCategory.Trim(),
            HasResidualHydrocarbons = hasResidualHydrocarbons,
            ToolingSummary = string.IsNullOrWhiteSpace(toolingSummary) ? null : toolingSummary.Trim()
        };

        permit.InitializeBase(
            permitNumber,
            PermitType.ColdWork,
            title,
            workDescription,
            location,
            departmentId,
            requestorId,
            atexZone,
            plannedStartUtc,
            plannedEndUtc,
            actorUserName,
            occurredAtUtc);

        return permit;
    }

    public void UpdateColdWorkDetails(
        string? workCategory,
        bool hasResidualHydrocarbons,
        string? toolingSummary)
    {
        WorkCategory = string.IsNullOrWhiteSpace(workCategory) ? null : workCategory.Trim();
        HasResidualHydrocarbons = hasResidualHydrocarbons;
        ToolingSummary = string.IsNullOrWhiteSpace(toolingSummary) ? null : toolingSummary.Trim();
        TouchConcurrencyStamp();
    }
}

public sealed class ConfinedSpacePermit : PermitRequest
{
    private ConfinedSpacePermit()
    {
    }

    public string? EquipmentTag { get; private set; }

    public decimal? OxygenPct { get; private set; }

    public decimal? H2sPpm { get; private set; }

    public Guid? StandbyAttendantUserId { get; private set; }

    public string? RescuePlanRef { get; private set; }

    public static ConfinedSpacePermit Create(
        string permitNumber,
        string title,
        string? workDescription,
        string? location,
        Guid departmentId,
        Guid requestorId,
        AtexZone atexZone,
        DateTime plannedStartUtc,
        DateTime plannedEndUtc,
        string? equipmentTag,
        decimal? oxygenPct,
        decimal? h2sPpm,
        Guid? standbyAttendantUserId,
        string? rescuePlanRef,
        string? actorUserName,
        DateTime occurredAtUtc)
    {
        var permit = new ConfinedSpacePermit
        {
            EquipmentTag = string.IsNullOrWhiteSpace(equipmentTag) ? null : equipmentTag.Trim(),
            OxygenPct = oxygenPct,
            H2sPpm = h2sPpm,
            StandbyAttendantUserId = standbyAttendantUserId,
            RescuePlanRef = string.IsNullOrWhiteSpace(rescuePlanRef) ? null : rescuePlanRef.Trim()
        };

        permit.InitializeBase(
            permitNumber,
            PermitType.ConfinedSpace,
            title,
            workDescription,
            location,
            departmentId,
            requestorId,
            atexZone,
            plannedStartUtc,
            plannedEndUtc,
            actorUserName,
            occurredAtUtc);

        return permit;
    }

    public void UpdateConfinedSpaceDetails(
        string? equipmentTag,
        decimal? oxygenPct,
        decimal? h2sPpm,
        Guid? standbyAttendantUserId,
        string? rescuePlanRef)
    {
        EquipmentTag = string.IsNullOrWhiteSpace(equipmentTag) ? null : equipmentTag.Trim();
        OxygenPct = oxygenPct;
        H2sPpm = h2sPpm;
        StandbyAttendantUserId = standbyAttendantUserId;
        RescuePlanRef = string.IsNullOrWhiteSpace(rescuePlanRef) ? null : rescuePlanRef.Trim();
        TouchConcurrencyStamp();
    }
}

public sealed class ExcavationPermit : PermitRequest
{
    private ExcavationPermit()
    {
    }

    public decimal? MaxDepthMeters { get; private set; }

    public bool UtilityPlansVerified { get; private set; }

    public string? ShoringMethod { get; private set; }

    public bool GasTestRequired { get; private set; }

    public static ExcavationPermit Create(
        string permitNumber,
        string title,
        string? workDescription,
        string? location,
        Guid departmentId,
        Guid requestorId,
        AtexZone atexZone,
        DateTime plannedStartUtc,
        DateTime plannedEndUtc,
        decimal? maxDepthMeters,
        bool utilityPlansVerified,
        string? shoringMethod,
        bool gasTestRequired,
        string? actorUserName,
        DateTime occurredAtUtc)
    {
        var permit = new ExcavationPermit
        {
            MaxDepthMeters = maxDepthMeters,
            UtilityPlansVerified = utilityPlansVerified,
            ShoringMethod = string.IsNullOrWhiteSpace(shoringMethod) ? null : shoringMethod.Trim(),
            GasTestRequired = gasTestRequired
        };

        permit.InitializeBase(
            permitNumber,
            PermitType.Excavation,
            title,
            workDescription,
            location,
            departmentId,
            requestorId,
            atexZone,
            plannedStartUtc,
            plannedEndUtc,
            actorUserName,
            occurredAtUtc);

        return permit;
    }

    public void UpdateExcavationDetails(
        decimal? maxDepthMeters,
        bool utilityPlansVerified,
        string? shoringMethod,
        bool gasTestRequired)
    {
        MaxDepthMeters = maxDepthMeters;
        UtilityPlansVerified = utilityPlansVerified;
        ShoringMethod = string.IsNullOrWhiteSpace(shoringMethod) ? null : shoringMethod.Trim();
        GasTestRequired = gasTestRequired;
        TouchConcurrencyStamp();
    }
}

public sealed class ElectricalLotoPermit : PermitRequest
{
    private ElectricalLotoPermit()
    {
    }

    public string? VoltageLevel { get; private set; }

    public string? LotoTagCode { get; private set; }

    public bool VoltageAbsenceVerified { get; private set; }

    public string? QualificationCode { get; private set; }

    public static ElectricalLotoPermit Create(
        string permitNumber,
        string title,
        string? workDescription,
        string? location,
        Guid departmentId,
        Guid requestorId,
        AtexZone atexZone,
        DateTime plannedStartUtc,
        DateTime plannedEndUtc,
        string? voltageLevel,
        string? lotoTagCode,
        bool voltageAbsenceVerified,
        string? qualificationCode,
        string? actorUserName,
        DateTime occurredAtUtc)
    {
        var permit = new ElectricalLotoPermit
        {
            VoltageLevel = string.IsNullOrWhiteSpace(voltageLevel) ? null : voltageLevel.Trim(),
            LotoTagCode = string.IsNullOrWhiteSpace(lotoTagCode) ? null : lotoTagCode.Trim(),
            VoltageAbsenceVerified = voltageAbsenceVerified,
            QualificationCode = string.IsNullOrWhiteSpace(qualificationCode) ? null : qualificationCode.Trim()
        };

        permit.InitializeBase(
            permitNumber,
            PermitType.ElectricalLoto,
            title,
            workDescription,
            location,
            departmentId,
            requestorId,
            atexZone,
            plannedStartUtc,
            plannedEndUtc,
            actorUserName,
            occurredAtUtc);

        return permit;
    }

    public void UpdateElectricalLotoDetails(
        string? voltageLevel,
        string? lotoTagCode,
        bool voltageAbsenceVerified,
        string? qualificationCode)
    {
        VoltageLevel = string.IsNullOrWhiteSpace(voltageLevel) ? null : voltageLevel.Trim();
        LotoTagCode = string.IsNullOrWhiteSpace(lotoTagCode) ? null : lotoTagCode.Trim();
        VoltageAbsenceVerified = voltageAbsenceVerified;
        QualificationCode = string.IsNullOrWhiteSpace(qualificationCode) ? null : qualificationCode.Trim();
        TouchConcurrencyStamp();
    }
}

public sealed class RadiographyPermit : PermitRequest
{
    private RadiographyPermit()
    {
    }

    public string? SourceType { get; private set; }

    public decimal? ExclusionRadiusMeters { get; private set; }

    public string? OffShiftWindow { get; private set; }

    public Guid? RadiationOfficerUserId { get; private set; }

    public static RadiographyPermit Create(
        string permitNumber,
        string title,
        string? workDescription,
        string? location,
        Guid departmentId,
        Guid requestorId,
        AtexZone atexZone,
        DateTime plannedStartUtc,
        DateTime plannedEndUtc,
        string? sourceType,
        decimal? exclusionRadiusMeters,
        string? offShiftWindow,
        Guid? radiationOfficerUserId,
        string? actorUserName,
        DateTime occurredAtUtc)
    {
        var permit = new RadiographyPermit
        {
            SourceType = string.IsNullOrWhiteSpace(sourceType) ? null : sourceType.Trim(),
            ExclusionRadiusMeters = exclusionRadiusMeters,
            OffShiftWindow = string.IsNullOrWhiteSpace(offShiftWindow) ? null : offShiftWindow.Trim(),
            RadiationOfficerUserId = radiationOfficerUserId
        };

        permit.InitializeBase(
            permitNumber,
            PermitType.Radiography,
            title,
            workDescription,
            location,
            departmentId,
            requestorId,
            atexZone,
            plannedStartUtc,
            plannedEndUtc,
            actorUserName,
            occurredAtUtc);

        return permit;
    }

    public void UpdateRadiographyDetails(
        string? sourceType,
        decimal? exclusionRadiusMeters,
        string? offShiftWindow,
        Guid? radiationOfficerUserId)
    {
        SourceType = string.IsNullOrWhiteSpace(sourceType) ? null : sourceType.Trim();
        ExclusionRadiusMeters = exclusionRadiusMeters;
        OffShiftWindow = string.IsNullOrWhiteSpace(offShiftWindow) ? null : offShiftWindow.Trim();
        RadiationOfficerUserId = radiationOfficerUserId;
        TouchConcurrencyStamp();
    }
}
