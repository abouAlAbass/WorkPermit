using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Infrastructure.Identity;

namespace WorkPermit.Infrastructure.Persistence.Services;

internal sealed class RoleManagementService(
    ApplicationDbContext dbContext,
    RoleManager<ApplicationRole> roleManager)
    : IRoleReadService, IRoleWriteService
{
    public async Task<IReadOnlyList<RoleListItemDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var roles = await dbContext.Roles
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new
            {
                r.Id,
                Name = r.Name ?? string.Empty,
                r.Description,
                r.IsSystemRole,
                PermissionCount = r.RolePermissions.Count
            })
            .ToListAsync(cancellationToken);

        var userCounts = await dbContext.UserRoles
            .AsNoTracking()
            .GroupBy(ur => ur.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count, cancellationToken);

        return roles
            .Select(r => new RoleListItemDto(
                r.Id,
                r.Name,
                r.Description,
                r.IsSystemRole,
                r.PermissionCount,
                userCounts.GetValueOrDefault(r.Id, 0)))
            .ToArray();
    }

    public async Task<RoleDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var role = await dbContext.Roles
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new
            {
                r.Id,
                Name = r.Name ?? string.Empty,
                r.Description,
                r.IsSystemRole,
                Permissions = r.RolePermissions.Select(rp => rp.PermissionCode).OrderBy(p => p).ToArray()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return role is null
            ? null
            : new RoleDetailDto(role.Id, role.Name, role.Description, role.IsSystemRole, role.Permissions);
    }

    public async Task<Result<Guid>> CreateAsync(
        string name,
        string? description,
        IReadOnlyCollection<string> permissions,
        CancellationToken cancellationToken)
    {
        var trimmed = name.Trim();
        if (await roleManager.RoleExistsAsync(trimmed))
        {
            return Result.Failure<Guid>(Error.Conflict("Role.DuplicateName", "A role with this name already exists."));
        }

        var role = new ApplicationRole(trimmed)
        {
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            IsSystemRole = false
        };

        var createResult = await roleManager.CreateAsync(role);
        if (!createResult.Succeeded)
        {
            return Result.Failure<Guid>(Error.Failure("Role.CreateFailed", "Failed to create role."));
        }

        foreach (var permission in permissions.Distinct(StringComparer.Ordinal))
        {
            dbContext.RolePermissions.Add(new RolePermission
            {
                RoleId = role.Id,
                PermissionCode = permission
            });
        }

        return Result.Success(role.Id);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        string name,
        string? description,
        IReadOnlyCollection<string> permissions,
        CancellationToken cancellationToken)
    {
        var role = await dbContext.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (role is null)
        {
            return Result.Failure(Error.NotFound("Role.NotFound", "Role not found."));
        }

        var trimmed = name.Trim();
        if (!role.IsSystemRole && !string.Equals(role.Name, trimmed, StringComparison.OrdinalIgnoreCase))
        {
            if (await roleManager.RoleExistsAsync(trimmed))
            {
                return Result.Failure(Error.Conflict("Role.DuplicateName", "A role with this name already exists."));
            }

            await roleManager.SetRoleNameAsync(role, trimmed);
        }

        role.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        await roleManager.UpdateAsync(role);

        var desiredSet = permissions.Distinct(StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);
        var toRemove = role.RolePermissions.Where(rp => !desiredSet.Contains(rp.PermissionCode)).ToArray();
        foreach (var item in toRemove)
        {
            dbContext.RolePermissions.Remove(item);
        }

        var existingCodes = role.RolePermissions.Select(rp => rp.PermissionCode).ToHashSet(StringComparer.Ordinal);
        foreach (var code in desiredSet.Where(c => !existingCodes.Contains(c)))
        {
            dbContext.RolePermissions.Add(new RolePermission
            {
                RoleId = role.Id,
                PermissionCode = code
            });
        }

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(id.ToString());
        if (role is null)
        {
            return Result.Failure(Error.NotFound("Role.NotFound", "Role not found."));
        }

        if (role.IsSystemRole)
        {
            return Result.Failure(Error.Conflict("Role.SystemProtected", "System roles cannot be deleted."));
        }

        var hasUsers = await dbContext.UserRoles.AnyAsync(ur => ur.RoleId == id, cancellationToken);
        if (hasUsers)
        {
            return Result.Failure(Error.Conflict("Role.HasUsers", "Cannot delete a role that is still assigned to users."));
        }

        await roleManager.DeleteAsync(role);
        return Result.Success();
    }
}
