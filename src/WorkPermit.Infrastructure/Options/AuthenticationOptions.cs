using System.ComponentModel.DataAnnotations;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Infrastructure.Options;

public sealed class AuthenticationOptions
{
    public const string SectionName = "Authentication";

    public AuthenticationMode Mode { get; set; } = AuthenticationMode.Local;

    [Range(3, 20)]
    public int LockoutMaxFailedAccessAttempts { get; set; } = 5;

    [Range(1, 1440)]
    public int LockoutMinutes { get; set; } = 15;

    [Range(8, 128)]
    public int PasswordRequiredLength { get; set; } = 12;

    public bool PasswordRequireDigit { get; set; } = true;

    public bool PasswordRequireLowercase { get; set; } = true;

    public bool PasswordRequireUppercase { get; set; } = true;

    public bool PasswordRequireNonAlphanumeric { get; set; } = true;

    public SeedAdminOptions SeedAdmin { get; set; } = new();

    public SeedUserOptions SeedRequestor { get; set; } = new();
}

public sealed class SeedAdminOptions
{
    public bool Enabled { get; set; } = true;

    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FirstName { get; set; } = "System";

    public string LastName { get; set; } = "Administrator";

    public bool MustChangePassword { get; set; } = true;
}

public sealed class SeedUserOptions
{
    public bool Enabled { get; set; } = true;

    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FirstName { get; set; } = "Standard";

    public string LastName { get; set; } = "Requestor";

    public string RoleName { get; set; } = RoleNames.Requestor;

    public string DepartmentCode { get; set; } = "OPS";

    public bool MustChangePassword { get; set; } = true;
}
