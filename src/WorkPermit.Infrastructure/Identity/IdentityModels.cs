using Microsoft.AspNetCore.Identity;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser()
    {
        Id = Guid.CreateVersion7();
    }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public AuthenticationSource AuthenticationSource { get; set; } = AuthenticationSource.Local;

    public string? ExternalSubjectId { get; set; }

    public bool MustChangePassword { get; set; }

    public ThemeMode? PreferredTheme { get; set; }

    public Guid? DepartmentId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public DateTime? LastLoginAtUtc { get; set; }
}

public sealed class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole()
    {
        Id = Guid.CreateVersion7();
    }

    public ApplicationRole(string roleName)
        : base(roleName)
    {
        Id = Guid.CreateVersion7();
    }

    public string? Description { get; set; }

    public bool IsSystemRole { get; set; }

    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}

public sealed class RolePermission
{
    public Guid RoleId { get; set; }

    public string PermissionCode { get; set; } = string.Empty;

    public ApplicationRole Role { get; set; } = null!;
}
