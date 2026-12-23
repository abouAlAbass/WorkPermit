namespace WorkPermit.Domain.Security;

public static class RoleNames
{
    public const string Administrator = "Administrator";
    public const string Requestor = "Requestor";
    public const string Issuer = "Issuer";
    public const string AreaAuthority = "AreaAuthority";
    public const string HseReviewer = "HseReviewer";
    public const string StandardUser = "User";
}

public static class Permissions
{
    public const string DashboardRead = "Dashboard.Read";
    public const string DashboardAdmin = "Dashboard.Admin";
    public const string DashboardRequestor = "Dashboard.Requestor";

    public const string PermitsRead = "Permits.Read";
    public const string PermitsReadAllDepartments = "Permits.ReadAllDepartments";
    public const string PermitsCreate = "Permits.Create";
    public const string PermitsUpdate = "Permits.Update";
    public const string PermitsSubmit = "Permits.Submit";
    public const string PermitsApprove = "Permits.Approve";
    public const string PermitsClose = "Permits.Close";
    public const string PermitsManageCertificates = "Permits.ManageCertificates";

    public const string UsersRead = "Users.Read";
    public const string UsersCreate = "Users.Create";
    public const string UsersUpdate = "Users.Update";
    public const string UsersDelete = "Users.Delete";
    public const string UsersManageRoles = "Users.ManageRoles";

    public const string DepartmentsRead = "Departments.Read";
    public const string DepartmentsManage = "Departments.Manage";

    public const string RolesRead = "Roles.Read";
    public const string RolesManage = "Roles.Manage";

    public const string EmailTemplatesRead = "EmailTemplates.Read";
    public const string EmailTemplatesManage = "EmailTemplates.Manage";

    public const string EmailQueueRead = "EmailQueue.Read";
    public const string EmailQueueManage = "EmailQueue.Manage";

    public const string NotificationsSend = "Notifications.Send";

    public const string LogsRead = "Logs.Read";
    public const string AuditLogsRead = "AuditLogs.Read";

    public const string SettingsManage = "Settings.Manage";

    public static readonly IReadOnlyList<PermissionDefinition> All =
    [
        new(DashboardRead, "Dashboard", "View dashboard"),
        new(DashboardAdmin, "Dashboard", "View administrator dashboard and validation queue"),
        new(DashboardRequestor, "Dashboard", "View requestor dashboard"),
        new(PermitsRead, "Permits", "View permits within assigned department"),
        new(PermitsReadAllDepartments, "Permits", "View permits across all departments"),
        new(PermitsCreate, "Permits", "Create draft work permits"),
        new(PermitsUpdate, "Permits", "Edit draft or rejected work permits"),
        new(PermitsSubmit, "Permits", "Submit work permits for approval"),
        new(PermitsApprove, "Permits", "Approve or reject submitted work permits"),
        new(PermitsClose, "Permits", "Close or cancel work permits"),
        new(PermitsManageCertificates, "Permits", "Attach and verify permit certificates"),
        new(UsersRead, "Users", "View users"),
        new(UsersCreate, "Users", "Create and invite users"),
        new(UsersUpdate, "Users", "Edit, activate, deactivate, and unlock users"),
        new(UsersDelete, "Users", "Delete users"),
        new(UsersManageRoles, "Users", "Assign roles to users"),
        new(DepartmentsRead, "Departments", "View departments"),
        new(DepartmentsManage, "Departments", "Create, edit, and delete departments"),
        new(RolesRead, "Roles", "View roles and permissions"),
        new(RolesManage, "Roles", "Create, edit, and delete roles"),
        new(EmailTemplatesRead, "Emails", "View email templates"),
        new(EmailTemplatesManage, "Emails", "Create, edit, and test email templates"),
        new(EmailQueueRead, "Emails", "View email queue"),
        new(EmailQueueManage, "Emails", "Retry and cancel queued emails"),
        new(NotificationsSend, "Notifications", "Send notifications to users, roles, or departments"),
        new(LogsRead, "Administration", "View JSON application logs"),
        new(AuditLogsRead, "Administration", "View audit trail"),
        new(SettingsManage, "Administration", "Manage organization settings and branding")
    ];
}

public sealed record PermissionDefinition(string Code, string Group, string Description);
