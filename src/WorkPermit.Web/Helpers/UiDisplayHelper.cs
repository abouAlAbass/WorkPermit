using Microsoft.Extensions.Localization;
using WorkPermit.Domain.Enums;
using WorkPermit.Web.Resources;

namespace WorkPermit.Web.Helpers;

public static class UiDisplayHelper
{
    public static string PermitStatusLabel(IStringLocalizer<SharedResources> localizer, PermitStatus status) => status switch
    {
        PermitStatus.Draft => localizer["Ptw_StatusLabel_Draft"].Value,
        PermitStatus.Submitted => localizer["Ptw_StatusLabel_Submitted"].Value,
        PermitStatus.Approved => localizer["Ptw_StatusLabel_Approved"].Value,
        PermitStatus.Rejected => localizer["Ptw_StatusLabel_Rejected"].Value,
        PermitStatus.Active => localizer["Ptw_StatusLabel_Active"].Value,
        PermitStatus.Closed => localizer["Ptw_StatusLabel_Closed"].Value,
        PermitStatus.Cancelled => localizer["Ptw_StatusLabel_Cancelled"].Value,
        _ => status.ToString()
    };

    public static string PermitStatusBadgeClass(PermitStatus status) => status switch
    {
        PermitStatus.Draft => "text-bg-secondary",
        PermitStatus.Submitted => "text-bg-warning",
        PermitStatus.Approved => "text-bg-success",
        PermitStatus.Rejected => "text-bg-danger",
        PermitStatus.Active => "text-bg-primary",
        PermitStatus.Closed => "text-bg-dark",
        PermitStatus.Cancelled => "text-bg-secondary",
        _ => "text-bg-secondary"
    };

    public static string PermitTypeLabel(IStringLocalizer<SharedResources> localizer, PermitType type) => type switch
    {
        PermitType.HotWork => localizer["Ptw_Type_HotWork"].Value,
        PermitType.ColdWork => localizer["Ptw_Type_ColdWork"].Value,
        PermitType.ConfinedSpace => localizer["Ptw_Type_ConfinedSpace"].Value,
        PermitType.Excavation => localizer["Ptw_Type_Excavation"].Value,
        PermitType.ElectricalLoto => localizer["Ptw_Type_ElectricalLoto"].Value,
        PermitType.Radiography => localizer["Ptw_Type_Radiography"].Value,
        _ => type.ToString()
    };

    public static string PermitTypeIcon(PermitType type) => type switch
    {
        PermitType.HotWork => "bi-fire",
        PermitType.ColdWork => "bi-wrench-adjustable",
        PermitType.ConfinedSpace => "bi-box-arrow-in-down",
        PermitType.Excavation => "bi-cone-striped",
        PermitType.ElectricalLoto => "bi-lightning-charge-fill",
        PermitType.Radiography => "bi-radioactive",
        _ => "bi-file-earmark-text"
    };

    public static string PermitTypeBadgeClass(PermitType type) => type switch
    {
        PermitType.HotWork => "text-bg-danger",
        PermitType.ColdWork => "text-bg-info",
        PermitType.ConfinedSpace => "text-bg-warning",
        PermitType.Excavation => "text-bg-secondary",
        PermitType.ElectricalLoto => "text-bg-primary",
        PermitType.Radiography => "text-bg-dark",
        _ => "text-bg-secondary"
    };

    public static string AtexZoneLabel(IStringLocalizer<SharedResources> localizer, AtexZone zone) => zone switch
    {
        AtexZone.None => localizer["Ptw_Atex_None"].Value,
        AtexZone.Zone0 => "Zone 0",
        AtexZone.Zone1 => "Zone 1",
        AtexZone.Zone2 => "Zone 2",
        AtexZone.Zone20 => "Zone 20",
        AtexZone.Zone21 => "Zone 21",
        AtexZone.Zone22 => "Zone 22",
        _ => zone.ToString()
    };

    public static string CertificateTypeLabel(IStringLocalizer<SharedResources> localizer, PermitCertificateType type) => type switch
    {
        PermitCertificateType.LotoIsolation => localizer["Ptw_Cert_LotoIsolation"].Value,
        PermitCertificateType.GasTest => localizer["Ptw_Cert_GasTest"].Value,
        PermitCertificateType.LiftingPlan => localizer["Ptw_Cert_LiftingPlan"].Value,
        PermitCertificateType.WorkingAtHeights => localizer["Ptw_Cert_WorkingAtHeights"].Value,
        PermitCertificateType.LineBreaking => localizer["Ptw_Cert_LineBreaking"].Value,
        PermitCertificateType.VehicleEntry => localizer["Ptw_Cert_VehicleEntry"].Value,
        _ => type.ToString()
    };

    public static string AuditActionLabel(IStringLocalizer<SharedResources> localizer, PermitAuditAction action) => action switch
    {
        PermitAuditAction.Created => localizer["Ptw_AuditAction_Created"].Value,
        PermitAuditAction.Updated => localizer["Ptw_AuditAction_Updated"].Value,
        PermitAuditAction.Submitted => localizer["Ptw_AuditAction_Submitted"].Value,
        PermitAuditAction.Approved => localizer["Ptw_AuditAction_Approved"].Value,
        PermitAuditAction.Rejected => localizer["Ptw_AuditAction_Rejected"].Value,
        PermitAuditAction.Activated => localizer["Ptw_AuditAction_Activated"].Value,
        PermitAuditAction.Closed => localizer["Ptw_AuditAction_Closed"].Value,
        PermitAuditAction.Cancelled => localizer["Ptw_AuditAction_Cancelled"].Value,
        PermitAuditAction.CertificateAdded => localizer["Ptw_AuditAction_CertificateAdded"].Value,
        PermitAuditAction.CertificateVerified => localizer["Ptw_AuditAction_CertificateVerified"].Value,
        PermitAuditAction.CertificateRemoved => localizer["Ptw_AuditAction_CertificateRemoved"].Value,
        _ => action.ToString()
    };

    public static string EmailStatusLabel(IStringLocalizer<SharedResources> localizer, EmailOutboxStatus status) => status switch
    {
        EmailOutboxStatus.Pending => localizer["EmailStatus_Pending"].Value,
        EmailOutboxStatus.Processing => localizer["EmailStatus_Processing"].Value,
        EmailOutboxStatus.Sent => localizer["EmailStatus_Sent"].Value,
        EmailOutboxStatus.Failed => localizer["EmailStatus_Failed"].Value,
        EmailOutboxStatus.Cancelled => localizer["EmailStatus_Cancelled"].Value,
        _ => status.ToString()
    };

    public static string EmailStatusBadgeClass(EmailOutboxStatus status) => status switch
    {
        EmailOutboxStatus.Pending => "text-bg-warning",
        EmailOutboxStatus.Processing => "text-bg-info",
        EmailOutboxStatus.Sent => "text-bg-success",
        EmailOutboxStatus.Failed => "text-bg-danger",
        EmailOutboxStatus.Cancelled => "text-bg-secondary",
        _ => "text-bg-secondary"
    };

    public static string NotificationCategoryLabel(IStringLocalizer<SharedResources> localizer, NotificationCategory category) => category switch
    {
        NotificationCategory.Info => localizer["NotifCat_Info"].Value,
        NotificationCategory.Success => localizer["NotifCat_Success"].Value,
        NotificationCategory.Warning => localizer["NotifCat_Warning"].Value,
        NotificationCategory.Error => localizer["NotifCat_Error"].Value,
        _ => category.ToString()
    };

    public static string NotificationCategoryBadgeClass(NotificationCategory category) => category switch
    {
        NotificationCategory.Info => "text-bg-info",
        NotificationCategory.Success => "text-bg-success",
        NotificationCategory.Warning => "text-bg-warning",
        NotificationCategory.Error => "text-bg-danger",
        _ => "text-bg-secondary"
    };

    public static string BrandColorLabel(IStringLocalizer<SharedResources> localizer, string key) => key.ToLowerInvariant() switch
    {
        "indigo" => localizer["BrandColor_Indigo"].Value,
        "blue" => localizer["BrandColor_Blue"].Value,
        "teal" => localizer["BrandColor_Teal"].Value,
        "emerald" => localizer["BrandColor_Emerald"].Value,
        "amber" => localizer["BrandColor_Amber"].Value,
        "crimson" => localizer["BrandColor_Crimson"].Value,
        "purple" => localizer["BrandColor_Purple"].Value,
        "slate" => localizer["BrandColor_Slate"].Value,
        _ => key
    };
}
