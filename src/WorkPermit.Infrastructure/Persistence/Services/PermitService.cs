using Microsoft.EntityFrameworkCore;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Infrastructure.Persistence.Services;

internal sealed class PermitService(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider)
    : IPermitReadService, IPermitWriteService
{
    public async Task<PagedResult<PermitListItemDto>> GetPagedAsync(
        Guid? departmentId,
        Guid? requestorId,
        PermitType? permitType,
        PermitStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Permits.AsNoTracking();

        if (departmentId.HasValue)
        {
            query = query.Where(p => p.DepartmentId == departmentId.Value);
        }

        if (requestorId.HasValue)
        {
            query = query.Where(p => p.RequestorId == requestorId.Value);
        }

        if (permitType.HasValue)
        {
            query = query.Where(p => p.PermitType == permitType.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(p => p.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p =>
                p.PermitNumber.Contains(term) ||
                p.Title.Contains(term) ||
                (p.Location != null && p.Location.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await (
            from p in query
            join d in dbContext.Departments.AsNoTracking() on p.DepartmentId equals d.Id
            join u in dbContext.Users.AsNoTracking() on p.RequestorId equals u.Id
            orderby p.PlannedStartUtc descending, p.CreatedAtUtc descending
            select new PermitListItemDto(
                p.Id,
                p.PermitNumber,
                p.PermitType,
                p.Status,
                p.Title,
                p.Location,
                p.DepartmentId,
                d.Code,
                d.Name,
                p.RequestorId,
                u.DisplayName,
                p.AtexZone,
                p.PlannedStartUtc,
                p.PlannedEndUtc,
                p.CreatedAtUtc,
                p.ConcurrencyStamp))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PermitListItemDto>(items, total, page, pageSize);
    }

    public async Task<PermitDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var permit = await dbContext.Permits
            .AsNoTracking()
            .Include(p => p.Certificates)
            .Include(p => p.AuditLogs)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (permit is null)
        {
            return null;
        }

        var department = await dbContext.Departments
            .AsNoTracking()
            .Where(d => d.Id == permit.DepartmentId)
            .Select(d => new { d.Code, d.Name })
            .FirstOrDefaultAsync(cancellationToken);

        var userIds = new HashSet<Guid> { permit.RequestorId };
        if (permit.ApprovedByUserId.HasValue) userIds.Add(permit.ApprovedByUserId.Value);
        if (permit.RejectedByUserId.HasValue) userIds.Add(permit.RejectedByUserId.Value);
        if (permit is HotWorkPermit { FireWatchUserId: { } fw }) userIds.Add(fw);
        if (permit is ConfinedSpacePermit { StandbyAttendantUserId: { } sa }) userIds.Add(sa);
        if (permit is RadiographyPermit { RadiationOfficerUserId: { } ro }) userIds.Add(ro);
        foreach (var cert in permit.Certificates)
        {
            if (cert.IssuerUserId.HasValue) userIds.Add(cert.IssuerUserId.Value);
        }

        var userNames = await dbContext.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName })
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName, cancellationToken);

        string? ResolveUser(Guid? userId)
            => userId.HasValue && userNames.TryGetValue(userId.Value, out var name) ? name : null;

        HotWorkDetailsDto? hotWork = permit is HotWorkPermit hw
            ? new HotWorkDetailsDto(
                hw.IgnitionSource,
                hw.LelReadingPct,
                hw.FireWatchUserId,
                ResolveUser(hw.FireWatchUserId),
                hw.PerimeterRadiusMeters)
            : null;

        ColdWorkDetailsDto? coldWork = permit is ColdWorkPermit cw
            ? new ColdWorkDetailsDto(
                cw.WorkCategory,
                cw.HasResidualHydrocarbons,
                cw.ToolingSummary)
            : null;

        ConfinedSpaceDetailsDto? confinedSpace = permit is ConfinedSpacePermit cs
            ? new ConfinedSpaceDetailsDto(
                cs.EquipmentTag,
                cs.OxygenPct,
                cs.H2sPpm,
                cs.StandbyAttendantUserId,
                ResolveUser(cs.StandbyAttendantUserId),
                cs.RescuePlanRef)
            : null;

        ExcavationDetailsDto? excavation = permit is ExcavationPermit ex
            ? new ExcavationDetailsDto(
                ex.MaxDepthMeters,
                ex.UtilityPlansVerified,
                ex.ShoringMethod,
                ex.GasTestRequired)
            : null;

        ElectricalLotoDetailsDto? electricalLoto = permit is ElectricalLotoPermit el
            ? new ElectricalLotoDetailsDto(
                el.VoltageLevel,
                el.LotoTagCode,
                el.VoltageAbsenceVerified,
                el.QualificationCode)
            : null;

        RadiographyDetailsDto? radiography = permit is RadiographyPermit rad
            ? new RadiographyDetailsDto(
                rad.SourceType,
                rad.ExclusionRadiusMeters,
                rad.OffShiftWindow,
                rad.RadiationOfficerUserId,
                ResolveUser(rad.RadiationOfficerUserId))
            : null;

        var certificates = permit.Certificates
            .OrderByDescending(c => c.IssuedAtUtc)
            .Select(c => new PermitCertificateDto(
                c.Id,
                c.CertificateType,
                c.CertificateNumber,
                c.IssuedAtUtc,
                c.ExpiresAtUtc,
                c.IssuerUserId,
                ResolveUser(c.IssuerUserId),
                c.IsVerified,
                c.Notes))
            .ToList();

        var auditLogs = permit.AuditLogs
            .OrderByDescending(a => a.OccurredAtUtc)
            .Select(a => new PermitAuditLogDto(
                a.Id,
                a.ActorUserId,
                a.ActorUserName,
                a.Action,
                a.FromStatus,
                a.ToStatus,
                a.Comment,
                a.OccurredAtUtc))
            .ToList();

        return new PermitDetailsDto(
            permit.Id,
            permit.PermitNumber,
            permit.PermitType,
            permit.Status,
            permit.Title,
            permit.WorkDescription,
            permit.Location,
            permit.DepartmentId,
            department?.Code ?? string.Empty,
            department?.Name ?? string.Empty,
            permit.RequestorId,
            ResolveUser(permit.RequestorId) ?? string.Empty,
            permit.AtexZone,
            permit.PlannedStartUtc,
            permit.PlannedEndUtc,
            permit.ConcurrencyStamp,
            permit.CreatedAtUtc,
            permit.SubmittedAtUtc,
            permit.ApprovedAtUtc,
            ResolveUser(permit.ApprovedByUserId),
            permit.RejectedAtUtc,
            ResolveUser(permit.RejectedByUserId),
            permit.RejectionReason,
            permit.ClosedAtUtc,
            hotWork,
            coldWork,
            confinedSpace,
            excavation,
            electricalLoto,
            radiography,
            certificates,
            auditLogs);
    }

    public async Task<PermitDashboardCountsDto> GetCountsAsync(
        Guid? departmentId,
        Guid? requestorId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Permits.AsNoTracking();

        if (departmentId.HasValue)
        {
            query = query.Where(p => p.DepartmentId == departmentId.Value);
        }

        if (requestorId.HasValue)
        {
            query = query.Where(p => p.RequestorId == requestorId.Value);
        }

        var grouped = await query
            .GroupBy(p => p.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int CountFor(PermitStatus s) => grouped.FirstOrDefault(x => x.Status == s)?.Count ?? 0;

        var total = grouped.Sum(x => x.Count);
        return new PermitDashboardCountsDto(
            total,
            CountFor(PermitStatus.Draft),
            CountFor(PermitStatus.Submitted),
            CountFor(PermitStatus.Approved) + CountFor(PermitStatus.Active),
            CountFor(PermitStatus.Rejected),
            CountFor(PermitStatus.Closed));
    }

    public async Task<Result<Guid>> CreateAsync(CreatePermitRequest request, CancellationToken cancellationToken)
    {
        var departmentExists = await dbContext.Departments
            .AsNoTracking()
            .AnyAsync(d => d.Id == request.DepartmentId, cancellationToken);

        if (!departmentExists)
        {
            return Result.Failure<Guid>(Error.NotFound("Department.NotFound", "Target department not found."));
        }

        var now = dateTimeProvider.UtcNow;
        var permitNumber = await GeneratePermitNumberAsync(request.PermitType, now, cancellationToken);

        PermitRequest permit = request.PermitType switch
        {
            PermitType.HotWork => HotWorkPermit.Create(
                permitNumber,
                request.Title,
                request.WorkDescription,
                request.Location,
                request.DepartmentId,
                request.RequestorId,
                request.AtexZone,
                request.PlannedStartUtc,
                request.PlannedEndUtc,
                request.HotWork?.IgnitionSource,
                request.HotWork?.LelReadingPct,
                request.HotWork?.FireWatchUserId,
                request.HotWork?.PerimeterRadiusMeters,
                request.ActorUserName,
                now),

            PermitType.ColdWork => ColdWorkPermit.Create(
                permitNumber,
                request.Title,
                request.WorkDescription,
                request.Location,
                request.DepartmentId,
                request.RequestorId,
                request.AtexZone,
                request.PlannedStartUtc,
                request.PlannedEndUtc,
                request.ColdWork?.WorkCategory,
                request.ColdWork?.HasResidualHydrocarbons ?? false,
                request.ColdWork?.ToolingSummary,
                request.ActorUserName,
                now),

            PermitType.ConfinedSpace => ConfinedSpacePermit.Create(
                permitNumber,
                request.Title,
                request.WorkDescription,
                request.Location,
                request.DepartmentId,
                request.RequestorId,
                request.AtexZone,
                request.PlannedStartUtc,
                request.PlannedEndUtc,
                request.ConfinedSpace?.EquipmentTag,
                request.ConfinedSpace?.OxygenPct,
                request.ConfinedSpace?.H2sPpm,
                request.ConfinedSpace?.StandbyAttendantUserId,
                request.ConfinedSpace?.RescuePlanRef,
                request.ActorUserName,
                now),

            PermitType.Excavation => ExcavationPermit.Create(
                permitNumber,
                request.Title,
                request.WorkDescription,
                request.Location,
                request.DepartmentId,
                request.RequestorId,
                request.AtexZone,
                request.PlannedStartUtc,
                request.PlannedEndUtc,
                request.Excavation?.MaxDepthMeters,
                request.Excavation?.UtilityPlansVerified ?? false,
                request.Excavation?.ShoringMethod,
                request.Excavation?.GasTestRequired ?? false,
                request.ActorUserName,
                now),

            PermitType.ElectricalLoto => ElectricalLotoPermit.Create(
                permitNumber,
                request.Title,
                request.WorkDescription,
                request.Location,
                request.DepartmentId,
                request.RequestorId,
                request.AtexZone,
                request.PlannedStartUtc,
                request.PlannedEndUtc,
                request.ElectricalLoto?.VoltageLevel,
                request.ElectricalLoto?.LotoTagCode,
                request.ElectricalLoto?.VoltageAbsenceVerified ?? false,
                request.ElectricalLoto?.QualificationCode,
                request.ActorUserName,
                now),

            PermitType.Radiography => RadiographyPermit.Create(
                permitNumber,
                request.Title,
                request.WorkDescription,
                request.Location,
                request.DepartmentId,
                request.RequestorId,
                request.AtexZone,
                request.PlannedStartUtc,
                request.PlannedEndUtc,
                request.Radiography?.SourceType,
                request.Radiography?.ExclusionRadiusMeters,
                request.Radiography?.OffShiftWindow,
                request.Radiography?.RadiationOfficerUserId,
                request.ActorUserName,
                now),

            _ => throw new InvalidOperationException($"Unsupported permit type '{request.PermitType}'.")
        };

        foreach (var certType in request.InitialCertificates.Distinct())
        {
            permit.AddCertificate(
                certType,
                $"CERT-{certType.ToString().ToUpperInvariant()[..Math.Min(4, certType.ToString().Length)]}-{now:yyyyMMddHHmmss}",
                now,
                request.PlannedEndUtc,
                request.RequestorId,
                notes: null,
                request.RequestorId,
                request.ActorUserName,
                now);
        }

        if (request.SubmitImmediately)
        {
            var submitResult = permit.Submit(request.RequestorId, request.ActorUserName, now);
            if (submitResult.IsFailure)
            {
                return Result.Failure<Guid>(submitResult.Error);
            }
        }

        dbContext.Permits.Add(permit);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(permit.Id);
    }

    public async Task<Result> SubmitAsync(
        Guid permitId,
        Guid expectedConcurrencyStamp,
        Guid actorUserId,
        string? actorUserName,
        string? comment,
        CancellationToken cancellationToken)
    {
        var permit = await dbContext.Permits
            .Include(p => p.AuditLogs)
            .FirstOrDefaultAsync(p => p.Id == permitId, cancellationToken);

        if (permit is null)
        {
            return Result.Failure(Error.NotFound("Permit.NotFound", "Work permit not found."));
        }

        if (permit.ConcurrencyStamp != expectedConcurrencyStamp)
        {
            return Result.Failure(Error.Conflict(
                "Permit.ConcurrencyConflict",
                "This permit was modified by another user. Please refresh and try again."));
        }

        dbContext.Entry(permit).Property(p => p.ConcurrencyStamp).OriginalValue = expectedConcurrencyStamp;

        var result = permit.Submit(actorUserId, actorUserName, dateTimeProvider.UtcNow, comment);
        if (result.IsFailure)
        {
            return result;
        }

        return await SaveWithConcurrencyHandlingAsync(cancellationToken);
    }

    public async Task<Result> ApproveAsync(
        Guid permitId,
        Guid expectedConcurrencyStamp,
        Guid actorUserId,
        string? actorUserName,
        string? comment,
        CancellationToken cancellationToken)
    {
        var permit = await dbContext.Permits
            .Include(p => p.AuditLogs)
            .FirstOrDefaultAsync(p => p.Id == permitId, cancellationToken);

        if (permit is null)
        {
            return Result.Failure(Error.NotFound("Permit.NotFound", "Work permit not found."));
        }

        if (permit.ConcurrencyStamp != expectedConcurrencyStamp)
        {
            return Result.Failure(Error.Conflict(
                "Permit.ConcurrencyConflict",
                "This permit was modified by another user. Please refresh and try again."));
        }

        dbContext.Entry(permit).Property(p => p.ConcurrencyStamp).OriginalValue = expectedConcurrencyStamp;

        var result = permit.Approve(actorUserId, actorUserName, dateTimeProvider.UtcNow, comment);
        if (result.IsFailure)
        {
            return result;
        }

        return await SaveWithConcurrencyHandlingAsync(cancellationToken);
    }

    public async Task<Result> RejectAsync(
        Guid permitId,
        Guid expectedConcurrencyStamp,
        Guid actorUserId,
        string? actorUserName,
        string reason,
        CancellationToken cancellationToken)
    {
        var permit = await dbContext.Permits
            .Include(p => p.AuditLogs)
            .FirstOrDefaultAsync(p => p.Id == permitId, cancellationToken);

        if (permit is null)
        {
            return Result.Failure(Error.NotFound("Permit.NotFound", "Work permit not found."));
        }

        if (permit.ConcurrencyStamp != expectedConcurrencyStamp)
        {
            return Result.Failure(Error.Conflict(
                "Permit.ConcurrencyConflict",
                "This permit was modified by another user. Please refresh and try again."));
        }

        dbContext.Entry(permit).Property(p => p.ConcurrencyStamp).OriginalValue = expectedConcurrencyStamp;

        var result = permit.Reject(actorUserId, actorUserName, dateTimeProvider.UtcNow, reason);
        if (result.IsFailure)
        {
            return result;
        }

        return await SaveWithConcurrencyHandlingAsync(cancellationToken);
    }

    public async Task<Result<Guid>> AddCertificateAsync(
        Guid permitId,
        Guid expectedConcurrencyStamp,
        PermitCertificateType certificateType,
        string certificateNumber,
        DateTime issuedAtUtc,
        DateTime? expiresAtUtc,
        string? notes,
        Guid actorUserId,
        string? actorUserName,
        CancellationToken cancellationToken)
    {
        var permit = await dbContext.Permits
            .Include(p => p.Certificates)
            .Include(p => p.AuditLogs)
            .FirstOrDefaultAsync(p => p.Id == permitId, cancellationToken);

        if (permit is null)
        {
            return Result.Failure<Guid>(Error.NotFound("Permit.NotFound", "Work permit not found."));
        }

        if (permit.ConcurrencyStamp != expectedConcurrencyStamp)
        {
            return Result.Failure<Guid>(Error.Conflict(
                "Permit.ConcurrencyConflict",
                "This permit was modified by another user. Please refresh and try again."));
        }

        dbContext.Entry(permit).Property(p => p.ConcurrencyStamp).OriginalValue = expectedConcurrencyStamp;

        var certificate = permit.AddCertificate(
            certificateType,
            certificateNumber,
            issuedAtUtc,
            expiresAtUtc,
            actorUserId,
            notes,
            actorUserId,
            actorUserName,
            dateTimeProvider.UtcNow);

        var saveResult = await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return saveResult.IsSuccess
            ? Result.Success(certificate.Id)
            : Result.Failure<Guid>(saveResult.Error);
    }

    private async Task<Result> SaveWithConcurrencyHandlingAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(Error.Conflict(
                "Permit.ConcurrencyConflict",
                "This permit was modified concurrently by another user. Please refresh and retry."));
        }
    }

    private async Task<string> GeneratePermitNumberAsync(
        PermitType permitType,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var typeCode = permitType switch
        {
            PermitType.HotWork => "HW",
            PermitType.ColdWork => "CW",
            PermitType.ConfinedSpace => "CS",
            PermitType.Excavation => "EX",
            PermitType.ElectricalLoto => "EL",
            PermitType.Radiography => "RD",
            _ => "GN"
        };

        var prefix = $"PTW-{typeCode}-{nowUtc:yyyyMMdd}-";
        var existingCount = await dbContext.Permits
            .IgnoreQueryFilters()
            .AsNoTracking()
            .CountAsync(p => p.PermitNumber.StartsWith(prefix), cancellationToken);

        var suffix = Guid.CreateVersion7().ToString("N")[..4].ToUpperInvariant();
        return $"{prefix}{(existingCount + 1):D4}-{suffix}";
    }
}
