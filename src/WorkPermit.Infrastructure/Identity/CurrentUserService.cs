using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using WorkPermit.Application.Common.Interfaces;

namespace WorkPermit.Infrastructure.Identity;

internal sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid? UserId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public string? UserName => httpContextAccessor.HttpContext?.User?.Identity?.Name;

    public Guid? DepartmentId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User?.FindFirstValue(WorkPermitClaims.DepartmentId);
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public bool IsAuthenticated => httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    public IReadOnlyCollection<string> Permissions
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;
            if (principal is null)
            {
                return [];
            }

            return principal.FindAll(WorkPermitClaims.Permission)
                .Select(c => c.Value)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }
    }

    public IReadOnlyCollection<string> Roles
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;
            if (principal is null)
            {
                return [];
            }

            return principal.FindAll(ClaimTypes.Role)
                .Select(c => c.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }

    public bool HasPermission(string permission)
    {
        if (!IsAuthenticated)
        {
            return false;
        }

        return httpContextAccessor.HttpContext?.User?.HasClaim(WorkPermitClaims.Permission, permission) == true;
    }

    public bool IsInRole(string role)
    {
        if (!IsAuthenticated)
        {
            return false;
        }

        return httpContextAccessor.HttpContext?.User?.IsInRole(role) == true;
    }
}
