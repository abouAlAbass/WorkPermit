using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Domain.Entities;

public class PermitRequest : SoftDeletableEntity
{
    private readonly List<PermitCertificate> _certificates = [];
    private readonly List<PermitAuditLog> _auditLogs = [];

    protected PermitRequest()
    {
    }

    public string PermitNumber { get; protected set; } = string.Empty;

    public PermitType PermitType { get; protected set; }

    public PermitStatus Status { get; protected set; } = PermitStatus.Draft;

    public string Title { get; protected set; } = string.Empty;

    public string? WorkDescription { get; protected set; }

    public string? Location { get; protected set; }

    public Guid DepartmentId { get; protected set; }

    public Guid RequestorId { get; protected set; }

    public AtexZone AtexZone { get; protected set; } = AtexZone.None;

    public DateTime PlannedStartUtc { get; protected set; }

    public DateTime PlannedEndUtc { get; protected set; }

    public Guid ConcurrencyStamp { get; protected set; } = Guid.CreateVersion7();

    public DateTime? SubmittedAtUtc { get; protected set; }

    public DateTime? ApprovedAtUtc { get; protected set; }

    public Guid? ApprovedByUserId { get; protected set; }

    public DateTime? RejectedAtUtc { get; protected set; }

    public Guid? RejectedByUserId { get; protected set; }

    public string? RejectionReason { get; protected set; }

    public DateTime? ClosedAtUtc { get; protected set; }

    public Guid? ClosedByUserId { get; protected set; }

    public IReadOnlyCollection<PermitCertificate> Certificates => _certificates.AsReadOnly();

    public IReadOnlyCollection<PermitAuditLog> AuditLogs => _auditLogs.AsReadOnly();

    protected void InitializeBase(
        string permitNumber,
        PermitType permitType,
        string title,
        string? workDescription,
        string? location,
        Guid departmentId,
        Guid requestorId,
        AtexZone atexZone,
        DateTime plannedStartUtc,
        DateTime plannedEndUtc,
        string? actorUserName,
        DateTime occurredAtUtc)
    {
        Id = Guid.CreateVersion7();
        PermitNumber = permitNumber.Trim().ToUpperInvariant();
        PermitType = permitType;
        Status = PermitStatus.Draft;
        Title = title.Trim();
        WorkDescription = string.IsNullOrWhiteSpace(workDescription) ? null : workDescription.Trim();
        Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim();
        DepartmentId = departmentId;
        RequestorId = requestorId;
        AtexZone = atexZone;
        PlannedStartUtc = plannedStartUtc;
        PlannedEndUtc = plannedEndUtc;
        ConcurrencyStamp = Guid.CreateVersion7();

        AddAuditEntry(
            requestorId,
            actorUserName,
            PermitAuditAction.Created,
            fromStatus: null,
            toStatus: PermitStatus.Draft,
            comment: "Permit created in draft status.",
            occurredAtUtc);
    }

    public Result UpdateCommonDetails(
        string title,
        string? workDescription,
        string? location,
        AtexZone atexZone,
        DateTime plannedStartUtc,
        DateTime plannedEndUtc,
        Guid actorUserId,
        string? actorUserName,
        DateTime occurredAtUtc)
    {
        if (Status is not (PermitStatus.Draft or PermitStatus.Rejected))
        {
            return Result.Failure(Error.Conflict(
                "Permit.InvalidStatusForUpdate",
                $"Cannot edit permit in status '{Status}'."));
        }

        Title = title.Trim();
        WorkDescription = string.IsNullOrWhiteSpace(workDescription) ? null : workDescription.Trim();
        Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim();
        AtexZone = atexZone;
        PlannedStartUtc = plannedStartUtc;
        PlannedEndUtc = plannedEndUtc;
        TouchConcurrencyStamp();

        AddAuditEntry(
            actorUserId,
            actorUserName,
            PermitAuditAction.Updated,
            Status,
            Status,
            comment: "Permit details updated.",
            occurredAtUtc);

        return Result.Success();
    }

    public Result Submit(Guid actorUserId, string? actorUserName, DateTime occurredAtUtc, string? comment = null)
    {
        if (Status is not (PermitStatus.Draft or PermitStatus.Rejected))
        {
            return Result.Failure(Error.Conflict(
                "Permit.InvalidStatusForSubmit",
                $"Permit in status '{Status}' cannot be submitted."));
        }

        var previous = Status;
        Status = PermitStatus.Submitted;
        SubmittedAtUtc = occurredAtUtc;
        RejectionReason = null;
        TouchConcurrencyStamp();

        AddAuditEntry(
            actorUserId,
            actorUserName,
            PermitAuditAction.Submitted,
            previous,
            Status,
            string.IsNullOrWhiteSpace(comment) ? "Permit submitted for approval." : comment,
            occurredAtUtc);

        return Result.Success();
    }

    public Result Approve(Guid actorUserId, string? actorUserName, DateTime occurredAtUtc, string? comment = null)
    {
        if (Status != PermitStatus.Submitted)
        {
            return Result.Failure(Error.Conflict(
                "Permit.InvalidStatusForApprove",
                $"Only submitted permits can be approved (current status: '{Status}')."));
        }

        var previous = Status;
        Status = PermitStatus.Approved;
        ApprovedAtUtc = occurredAtUtc;
        ApprovedByUserId = actorUserId;
        TouchConcurrencyStamp();

        AddAuditEntry(
            actorUserId,
            actorUserName,
            PermitAuditAction.Approved,
            previous,
            Status,
            string.IsNullOrWhiteSpace(comment) ? "Permit approved." : comment,
            occurredAtUtc);

        return Result.Success();
    }

    public Result Reject(Guid actorUserId, string? actorUserName, DateTime occurredAtUtc, string reason)
    {
        if (Status != PermitStatus.Submitted)
        {
            return Result.Failure(Error.Conflict(
                "Permit.InvalidStatusForReject",
                $"Only submitted permits can be rejected (current status: '{Status}')."));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(Error.Validation(
                "Reason",
                "Permit.RejectionReasonRequired",
                "A rejection reason is required."));
        }

        var previous = Status;
        Status = PermitStatus.Rejected;
        RejectedAtUtc = occurredAtUtc;
        RejectedByUserId = actorUserId;
        RejectionReason = reason.Trim();
        TouchConcurrencyStamp();

        AddAuditEntry(
            actorUserId,
            actorUserName,
            PermitAuditAction.Rejected,
            previous,
            Status,
            RejectionReason,
            occurredAtUtc);

        return Result.Success();
    }

    public Result Close(Guid actorUserId, string? actorUserName, DateTime occurredAtUtc, string? comment = null)
    {
        if (Status is not (PermitStatus.Approved or PermitStatus.Active))
        {
            return Result.Failure(Error.Conflict(
                "Permit.InvalidStatusForClose",
                $"Only approved or active permits can be closed (current status: '{Status}')."));
        }

        var previous = Status;
        Status = PermitStatus.Closed;
        ClosedAtUtc = occurredAtUtc;
        ClosedByUserId = actorUserId;
        TouchConcurrencyStamp();

        AddAuditEntry(
            actorUserId,
            actorUserName,
            PermitAuditAction.Closed,
            previous,
            Status,
            string.IsNullOrWhiteSpace(comment) ? "Permit closed." : comment,
            occurredAtUtc);

        return Result.Success();
    }

    public PermitCertificate AddCertificate(
        PermitCertificateType certificateType,
        string certificateNumber,
        DateTime issuedAtUtc,
        DateTime? expiresAtUtc,
        Guid? issuerUserId,
        string? notes,
        Guid actorUserId,
        string? actorUserName,
        DateTime occurredAtUtc)
    {
        var certificate = PermitCertificate.Create(
            Id,
            certificateType,
            certificateNumber,
            issuedAtUtc,
            expiresAtUtc,
            issuerUserId,
            notes);

        _certificates.Add(certificate);
        TouchConcurrencyStamp();

        AddAuditEntry(
            actorUserId,
            actorUserName,
            PermitAuditAction.CertificateAdded,
            Status,
            Status,
            $"Certificate {certificateType} ({certificate.CertificateNumber}) attached.",
            occurredAtUtc);

        return certificate;
    }

    protected void TouchConcurrencyStamp()
    {
        ConcurrencyStamp = Guid.CreateVersion7();
    }

    protected void AddAuditEntry(
        Guid? actorUserId,
        string? actorUserName,
        PermitAuditAction action,
        PermitStatus? fromStatus,
        PermitStatus? toStatus,
        string? comment,
        DateTime occurredAtUtc)
    {
        _auditLogs.Add(PermitAuditLog.Create(
            Id,
            actorUserId,
            actorUserName,
            action,
            fromStatus,
            toStatus,
            comment,
            occurredAtUtc));
    }
}
