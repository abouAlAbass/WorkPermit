using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkPermit.Infrastructure.Persistence;

namespace WorkPermit.Infrastructure.Identity;

public static class WorkPermitClaims
{
    public const string Permission = "workpermit.permission";
    public const string DepartmentId = "workpermit.department_id";
    public const string MustChangePassword = "workpermit.must_change_password";
    public const string PreferredTheme = "workpermit.preferred_theme";
    public const string DisplayName = "workpermit.display_name";
    public const string AuthSource = "workpermit.auth_source";
}

internal sealed class WorkPermitClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    IOptions<IdentityOptions> optionsAccessor,
    ApplicationDbContext dbContext)
    : UserClaimsPrincipalFactory<ApplicationUser, ApplicationRole>(userManager, roleManager, optionsAccessor)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);

        identity.AddClaim(new Claim(WorkPermitClaims.DisplayName, user.DisplayName));
        identity.AddClaim(new Claim(WorkPermitClaims.MustChangePassword, user.MustChangePassword ? "true" : "false"));
        identity.AddClaim(new Claim(WorkPermitClaims.AuthSource, user.AuthenticationSource.ToString()));

        if (user.PreferredTheme.HasValue)
        {
            identity.AddClaim(new Claim(WorkPermitClaims.PreferredTheme, user.PreferredTheme.Value.ToString()));
        }

        if (user.DepartmentId.HasValue)
        {
            identity.AddClaim(new Claim(WorkPermitClaims.DepartmentId, user.DepartmentId.Value.ToString()));
        }

        var roleNames = await UserManager.GetRolesAsync(user);
        if (roleNames.Count > 0)
        {
            var normalizedRoles = roleNames
                .Select(r => UserManager.NormalizeName(r))
                .Where(r => r is not null)
                .ToArray();

            var permissions = await dbContext.Roles
                .AsNoTracking()
                .Where(r => normalizedRoles.Contains(r.NormalizedName))
                .SelectMany(r => r.RolePermissions)
                .Select(rp => rp.PermissionCode)
                .Distinct()
                .ToArrayAsync();

            foreach (var permission in permissions)
            {
                identity.AddClaim(new Claim(WorkPermitClaims.Permission, permission));
            }
        }

        return identity;
    }
}
