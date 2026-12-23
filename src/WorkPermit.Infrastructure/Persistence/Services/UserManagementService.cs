using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Infrastructure.Identity;
using WorkPermit.Infrastructure.Persistence;
using WorkPermit.Infrastructure.Persistence.Seeding;

namespace WorkPermit.Infrastructure.Persistence.Services;

internal sealed class UserManagementService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IPasswordResetService passwordResetService,
    ISessionRevocationService sessionRevocationService,
    IDateTimeProvider dateTimeProvider)
    : IUserReadService, IUserWriteService
{
    public async Task<PagedResult<UserListItemDto>> GetPagedAsync(
        string? search,
        bool? isActive,
        Guid? departmentId,
        string? roleName,
        string? sortBy,
        SortDirection sortDirection,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.DisplayName.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)) ||
                (u.UserName != null && u.UserName.Contains(term)));
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        if (departmentId.HasValue)
        {
            query = query.Where(u => u.DepartmentId == departmentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(roleName))
        {
            var normalizedRole = userManager.NormalizeName(roleName.Trim());
            var roleId = await dbContext.Roles
                .AsNoTracking()
                .Where(r => r.NormalizedName == normalizedRole)
                .Select(r => (Guid?)r.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (roleId.HasValue)
            {
                var userIdsInRole = dbContext.UserRoles
                    .AsNoTracking()
                    .Where(ur => ur.RoleId == roleId.Value)
                    .Select(ur => ur.UserId);
                query = query.Where(u => userIdsInRole.Contains(u.Id));
            }
            else
            {
                return new PagedResult<UserListItemDto>([], 0, page, pageSize);
            }
        }

        var total = await query.CountAsync(cancellationToken);

        query = (sortBy?.ToLowerInvariant(), sortDirection) switch
        {
            ("email", SortDirection.Descending) => query.OrderByDescending(u => u.Email),
            ("email", _) => query.OrderBy(u => u.Email),
            ("createdatutc", SortDirection.Descending) => query.OrderByDescending(u => u.CreatedAtUtc),
            ("createdatutc", _) => query.OrderBy(u => u.CreatedAtUtc),
            (_, SortDirection.Descending) => query.OrderByDescending(u => u.DisplayName),
            _ => query.OrderBy(u => u.DisplayName)
        };

        var now = dateTimeProvider.UtcNow;
        var pageUsers = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.Id,
                Email = u.Email ?? string.Empty,
                u.DisplayName,
                u.DepartmentId,
                u.AuthenticationSource,
                u.IsActive,
                IsLockedOut = u.LockoutEnd.HasValue && u.LockoutEnd.Value > now,
                u.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        var userIds = pageUsers.Select(u => u.Id).ToArray();
        var deptIds = pageUsers.Where(u => u.DepartmentId.HasValue).Select(u => u.DepartmentId!.Value).Distinct().ToArray();

        var departments = deptIds.Length == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.Departments
                .AsNoTracking()
                .Where(d => deptIds.Contains(d.Id))
                .ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);

        var rolesByUser = await dbContext.UserRoles
            .AsNoTracking()
            .Where(ur => userIds.Contains(ur.UserId))
            .Join(dbContext.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, RoleName = r.Name ?? string.Empty })
            .ToListAsync(cancellationToken);

        var roleLookup = rolesByUser
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.RoleName).OrderBy(n => n).ToArray());

        var items = pageUsers
            .Select(u => new UserListItemDto(
                u.Id,
                u.Email,
                u.DisplayName,
                u.DepartmentId.HasValue && departments.TryGetValue(u.DepartmentId.Value, out var dName) ? dName : null,
                u.AuthenticationSource,
                u.IsActive,
                u.IsLockedOut,
                roleLookup.TryGetValue(u.Id, out var rList) ? rList : [],
                u.CreatedAtUtc))
            .ToArray();

        return new PagedResult<UserListItemDto>(items, total, page, pageSize);
    }

    public async Task<UserDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UtcNow;
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new
            {
                u.Id,
                Email = u.Email ?? string.Empty,
                u.FirstName,
                u.LastName,
                u.PhoneNumber,
                u.DepartmentId,
                u.AuthenticationSource,
                u.IsActive,
                IsLockedOut = u.LockoutEnd.HasValue && u.LockoutEnd.Value > now
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return null;
        }

        var roles = await dbContext.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == id)
            .Join(dbContext.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (_, r) => r.Name ?? string.Empty)
            .OrderBy(n => n)
            .ToArrayAsync(cancellationToken);

        return new UserDetailDto(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.DepartmentId,
            user.AuthenticationSource,
            user.IsActive,
            user.IsLockedOut,
            roles);
    }

    public async Task<Result<CreatedUserInvitationDto>> CreateAsync(
        string email,
        string firstName,
        string lastName,
        string? phoneNumber,
        Guid? departmentId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken)
    {
        var trimmedEmail = email.Trim();
        var existing = await userManager.FindByEmailAsync(trimmedEmail);
        if (existing is not null)
        {
            return Result.Failure<CreatedUserInvitationDto>(
                Error.Conflict("User.DuplicateEmail", "A user with this email already exists."));
        }

        var user = new ApplicationUser
        {
            UserName = trimmedEmail,
            Email = trimmedEmail,
            EmailConfirmed = true,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            DisplayName = $"{firstName.Trim()} {lastName.Trim()}".Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
            DepartmentId = departmentId,
            IsActive = true,
            AuthenticationSource = AuthenticationSource.Local,
            MustChangePassword = true,
            CreatedAtUtc = dateTimeProvider.UtcNow
        };

        var createResult = await userManager.CreateAsync(user);
        if (!createResult.Succeeded)
        {
            var errors = createResult.Errors
                .Select(e => new ValidationError("Email", e.Code, e.Description))
                .ToArray();
            return Result.Failure<CreatedUserInvitationDto>(Error.Validation(errors));
        }

        var distinctRoles = roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (distinctRoles.Length > 0)
        {
            await userManager.AddToRolesAsync(user, distinctRoles);
        }

        var rawToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
        var inviteUrl = passwordResetService.BuildResetUrl(user.Email, encodedToken);

        return Result.Success(new CreatedUserInvitationDto(user.Id, user.Email, user.DisplayName, inviteUrl));
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        string firstName,
        string lastName,
        string? phoneNumber,
        Guid? departmentId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));
        }

        user.FirstName = firstName.Trim();
        user.LastName = lastName.Trim();
        user.DisplayName = $"{user.FirstName} {user.LastName}".Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        user.DepartmentId = departmentId;
        user.UpdatedAtUtc = dateTimeProvider.UtcNow;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return Result.Failure(Error.Failure("User.UpdateFailed", "Failed to update user."));
        }

        var currentRoles = await userManager.GetRolesAsync(user);
        var desiredRoles = roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        var toRemove = currentRoles.Except(desiredRoles, StringComparer.OrdinalIgnoreCase).ToArray();
        var toAdd = desiredRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).ToArray();

        if (toRemove.Contains(DatabaseSeeder.AdministratorRoleName, StringComparer.OrdinalIgnoreCase) &&
            await IsLastActiveAdministratorAsync(user.Id, cancellationToken))
        {
            return Result.Failure(Error.Conflict("User.CannotRemoveLastAdmin", "Cannot remove Administrator role from the last active administrator."));
        }

        if (toRemove.Length > 0)
        {
            await userManager.RemoveFromRolesAsync(user, toRemove);
        }

        if (toAdd.Length > 0)
        {
            await userManager.AddToRolesAsync(user, toAdd);
        }

        await userManager.UpdateSecurityStampAsync(user);
        return Result.Success();
    }

    public async Task<Result> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));
        }

        if (!isActive && await IsLastActiveAdministratorAsync(user.Id, cancellationToken))
        {
            return Result.Failure(Error.Conflict("User.CannotDeactivateLastAdmin", "Cannot deactivate the last active administrator."));
        }

        user.IsActive = isActive;
        user.UpdatedAtUtc = dateTimeProvider.UtcNow;
        await userManager.UpdateAsync(user);

        if (!isActive)
        {
            await userManager.UpdateSecurityStampAsync(user);
            sessionRevocationService.RevokeUser(user.Id, dateTimeProvider.UtcNow);
        }

        return Result.Success();
    }

    public async Task<Result> UnlockAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
        return Result.Success();
    }

    private async Task<bool> IsLastActiveAdministratorAsync(Guid userId, CancellationToken cancellationToken)
    {
        var adminRoleId = await dbContext.Roles
            .AsNoTracking()
            .Where(r => r.Name == DatabaseSeeder.AdministratorRoleName)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (!adminRoleId.HasValue)
        {
            return false;
        }

        var isTargetAdmin = await dbContext.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.RoleId == adminRoleId.Value && ur.UserId == userId, cancellationToken);

        if (!isTargetAdmin)
        {
            return false;
        }

        var otherActiveAdminExists = await dbContext.UserRoles
            .AsNoTracking()
            .Where(ur => ur.RoleId == adminRoleId.Value && ur.UserId != userId)
            .Join(dbContext.Users.AsNoTracking(), ur => ur.UserId, u => u.Id, (_, u) => u)
            .AnyAsync(u => u.IsActive, cancellationToken);

        return !otherActiveAdminExists;
    }
}
