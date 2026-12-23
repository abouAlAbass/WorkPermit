namespace WorkPermit.Domain.Enums;

public enum PermitType
{
    HotWork = 1,
    ColdWork = 2,
    ConfinedSpace = 3,
    Excavation = 4,
    ElectricalLoto = 5,
    Radiography = 6
}

public enum PermitStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Active = 4,
    Closed = 5,
    Cancelled = 6
}

public enum AtexZone
{
    None = 0,
    Zone0 = 1,
    Zone1 = 2,
    Zone2 = 3,
    Zone20 = 4,
    Zone21 = 5,
    Zone22 = 6
}

public enum PermitCertificateType
{
    LotoIsolation = 1,
    GasTest = 2,
    LiftingPlan = 3,
    WorkingAtHeights = 4,
    LineBreaking = 5,
    VehicleEntry = 6
}

public enum PermitAuditAction
{
    Created = 0,
    Updated = 1,
    Submitted = 2,
    Approved = 3,
    Rejected = 4,
    Activated = 5,
    Closed = 6,
    Cancelled = 7,
    CertificateAdded = 8,
    CertificateVerified = 9,
    CertificateRemoved = 10
}
