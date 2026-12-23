using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Domain.Entities;

public sealed class PermitCertificate : AuditableEntity
{
    private PermitCertificate()
    {
    }

    public Guid PermitId { get; private set; }

    public PermitCertificateType CertificateType { get; private set; }

    public string CertificateNumber { get; private set; } = string.Empty;

    public DateTime IssuedAtUtc { get; private set; }

    public DateTime? ExpiresAtUtc { get; private set; }

    public Guid? IssuerUserId { get; private set; }

    public bool IsVerified { get; private set; }

    public string? Notes { get; private set; }

    public static PermitCertificate Create(
        Guid permitId,
        PermitCertificateType certificateType,
        string certificateNumber,
        DateTime issuedAtUtc,
        DateTime? expiresAtUtc,
        Guid? issuerUserId,
        string? notes,
        bool isVerified = false)
    {
        return new PermitCertificate
        {
            Id = Guid.CreateVersion7(),
            PermitId = permitId,
            CertificateType = certificateType,
            CertificateNumber = certificateNumber.Trim(),
            IssuedAtUtc = issuedAtUtc,
            ExpiresAtUtc = expiresAtUtc,
            IssuerUserId = issuerUserId,
            IsVerified = isVerified,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        };
    }

    public void MarkVerified()
    {
        IsVerified = true;
    }
}
