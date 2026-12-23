using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Application.Common.Interfaces;

public sealed record PermitListItemDto(
    Guid Id,
    string PermitNumber,
    PermitType PermitType,
    PermitStatus Status,
    string Title,
    string? Location,
    Guid DepartmentId,
    string DepartmentCode,
    string DepartmentName,
    Guid RequestorId,
    string RequestorName,
    AtexZone AtexZone,
    DateTime PlannedStartUtc,
    DateTime PlannedEndUtc,
    DateTime CreatedAtUtc,
    Guid ConcurrencyStamp);

public sealed record PermitCertificateDto(
    Guid Id,
    PermitCertificateType CertificateType,
    string CertificateNumber,
    DateTime IssuedAtUtc,
    DateTime? ExpiresAtUtc,
    Guid? IssuerUserId,
    string? IssuerUserName,
    bool IsVerified,
    string? Notes);

public sealed record PermitAuditLogDto(
    Guid Id,
    Guid? ActorUserId,
    string? ActorUserName,
    PermitAuditAction Action,
    PermitStatus? FromStatus,
    PermitStatus? ToStatus,
    string? Comment,
    DateTime OccurredAtUtc);

public sealed record HotWorkDetailsDto(
    string? IgnitionSource,
    decimal? LelReadingPct,
    Guid? FireWatchUserId,
    string? FireWatchUserName,
    decimal? PerimeterRadiusMeters);

public sealed record ColdWorkDetailsDto(
    string? WorkCategory,
    bool HasResidualHydrocarbons,
    string? ToolingSummary);

public sealed record ConfinedSpaceDetailsDto(
    string? EquipmentTag,
    decimal? OxygenPct,
    decimal? H2sPpm,
    Guid? StandbyAttendantUserId,
    string? StandbyAttendantUserName,
    string? RescuePlanRef);

public sealed record ExcavationDetailsDto(
    decimal? MaxDepthMeters,
    bool UtilityPlansVerified,
    string? ShoringMethod,
    bool GasTestRequired);

public sealed record ElectricalLotoDetailsDto(
    string? VoltageLevel,
    string? LotoTagCode,
    bool VoltageAbsenceVerified,
    string? QualificationCode);

public sealed record RadiographyDetailsDto(
    string? SourceType,
    decimal? ExclusionRadiusMeters,
    string? OffShiftWindow,
    Guid? RadiationOfficerUserId,
    string? RadiationOfficerUserName);

public sealed record PermitDetailsDto(
    Guid Id,
    string PermitNumber,
    PermitType PermitType,
    PermitStatus Status,
    string Title,
    string? WorkDescription,
    string? Location,
    Guid DepartmentId,
    string DepartmentCode,
    string DepartmentName,
    Guid RequestorId,
    string RequestorName,
    AtexZone AtexZone,
    DateTime PlannedStartUtc,
    DateTime PlannedEndUtc,
    Guid ConcurrencyStamp,
    DateTime CreatedAtUtc,
    DateTime? SubmittedAtUtc,
    DateTime? ApprovedAtUtc,
    string? ApprovedByUserName,
    DateTime? RejectedAtUtc,
    string? RejectedByUserName,
    string? RejectionReason,
    DateTime? ClosedAtUtc,
    HotWorkDetailsDto? HotWork,
    ColdWorkDetailsDto? ColdWork,
    ConfinedSpaceDetailsDto? ConfinedSpace,
    ExcavationDetailsDto? Excavation,
    ElectricalLotoDetailsDto? ElectricalLoto,
    RadiographyDetailsDto? Radiography,
    IReadOnlyList<PermitCertificateDto> Certificates,
    IReadOnlyList<PermitAuditLogDto> AuditLogs);

public sealed record PermitDashboardCountsDto(
    int TotalPermits,
    int DraftCount,
    int SubmittedCount,
    int ApprovedCount,
    int RejectedCount,
    int ClosedCount);

public sealed record RequestorDashboardDto(
    Guid? DepartmentId,
    string? DepartmentName,
    PermitDashboardCountsDto Counts,
    PagedResult<PermitListItemDto> Permits);

public sealed record AdminDashboardDto(
    PermitDashboardCountsDto PermitCounts,
    int ActiveUsersCount,
    int DepartmentsCount,
    int RolesCount,
    int FailedEmailsCount,
    int PendingEmailsCount,
    PagedResult<PermitListItemDto> ValidationQueue,
    IReadOnlyList<PermitListItemDto> RecentPermits);

public sealed record CreatePermitRequest(
    PermitType PermitType,
    string Title,
    string? WorkDescription,
    string? Location,
    Guid DepartmentId,
    Guid RequestorId,
    string? ActorUserName,
    AtexZone AtexZone,
    DateTime PlannedStartUtc,
    DateTime PlannedEndUtc,
    bool SubmitImmediately,
    HotWorkDetailsDto? HotWork,
    ColdWorkDetailsDto? ColdWork,
    ConfinedSpaceDetailsDto? ConfinedSpace,
    ExcavationDetailsDto? Excavation,
    ElectricalLotoDetailsDto? ElectricalLoto,
    RadiographyDetailsDto? Radiography,
    IReadOnlyList<PermitCertificateType> InitialCertificates);

public interface IPermitReadService
{
    Task<PagedResult<PermitListItemDto>> GetPagedAsync(
        Guid? departmentId,
        Guid? requestorId,
        PermitType? permitType,
        PermitStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<PermitDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<PermitDashboardCountsDto> GetCountsAsync(
        Guid? departmentId,
        Guid? requestorId,
        CancellationToken cancellationToken);
}

public interface IPermitWriteService
{
    Task<Result<Guid>> CreateAsync(CreatePermitRequest request, CancellationToken cancellationToken);

    Task<Result> SubmitAsync(
        Guid permitId,
        Guid expectedConcurrencyStamp,
        Guid actorUserId,
        string? actorUserName,
        string? comment,
        CancellationToken cancellationToken);

    Task<Result> ApproveAsync(
        Guid permitId,
        Guid expectedConcurrencyStamp,
        Guid actorUserId,
        string? actorUserName,
        string? comment,
        CancellationToken cancellationToken);

    Task<Result> RejectAsync(
        Guid permitId,
        Guid expectedConcurrencyStamp,
        Guid actorUserId,
        string? actorUserName,
        string reason,
        CancellationToken cancellationToken);

    Task<Result<Guid>> AddCertificateAsync(
        Guid permitId,
        Guid expectedConcurrencyStamp,
        PermitCertificateType certificateType,
        string certificateNumber,
        DateTime issuedAtUtc,
        DateTime? expiresAtUtc,
        string? notes,
        Guid actorUserId,
        string? actorUserName,
        CancellationToken cancellationToken);
}
