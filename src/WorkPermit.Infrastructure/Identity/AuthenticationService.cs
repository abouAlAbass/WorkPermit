using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Infrastructure.Options;
using WorkPermit.Infrastructure.Persistence;

namespace WorkPermit.Infrastructure.Identity;

internal sealed class AuthenticationService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext dbContext,
    IActiveDirectoryAuthenticator activeDirectoryAuthenticator,
    IDateTimeProvider dateTimeProvider,
    IOptions<AuthenticationOptions> authOptions) : IAuthenticationService
{
    private static readonly Error NeutralInvalidCredentialsError =
        Error.Unauthorized("Auth.InvalidCredentials", "Invalid credentials.");

    public async Task<Result<LoginOutcomeDto>> PasswordSignInAsync(
        string emailOrUserName,
        string password,
        bool rememberMe,
        CancellationToken cancellationToken)
    {
        var normalized = emailOrUserName.Trim();
        var mode = authOptions.Value.Mode;

        if (mode is AuthenticationMode.ActiveDirectory or AuthenticationMode.Hybrid)
        {
            var adUser = await activeDirectoryAuthenticator.AuthenticateAsync(normalized, password, cancellationToken);
            if (adUser is not null)
            {
                return await SignInActiveDirectoryUserAsync(adUser, rememberMe, cancellationToken);
            }

            if (mode == AuthenticationMode.ActiveDirectory)
            {
                return Result.Failure<LoginOutcomeDto>(NeutralInvalidCredentialsError);
            }
        }

        var user = await userManager.FindByEmailAsync(normalized)
            ?? await userManager.FindByNameAsync(normalized);

        if (user is null || !user.IsActive || user.AuthenticationSource == AuthenticationSource.ActiveDirectory)
        {
            return Result.Failure<LoginOutcomeDto>(NeutralInvalidCredentialsError);
        }

        var signInResult = await signInManager.PasswordSignInAsync(
            user,
            password,
            isPersistent: rememberMe,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            return Result.Failure<LoginOutcomeDto>(
                Error.Forbidden("Auth.LockedOut", "Account is temporarily locked due to repeated failed attempts."));
        }

        if (!signInResult.Succeeded)
        {
            return Result.Failure<LoginOutcomeDto>(NeutralInvalidCredentialsError);
        }

        user.LastLoginAtUtc = dateTimeProvider.UtcNow;
        await userManager.UpdateAsync(user);

        return Result.Success(new LoginOutcomeDto(
            user.Id,
            user.Email ?? user.UserName ?? string.Empty,
            user.DisplayName,
            user.MustChangePassword,
            user.PreferredTheme));
    }

    public Task SignOutAsync(CancellationToken cancellationToken)
    {
        return signInManager.SignOutAsync();
    }

    public async Task<Result> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));
        }

        if (user.AuthenticationSource == AuthenticationSource.ActiveDirectory)
        {
            return Result.Failure(Error.Conflict("Auth.AdPasswordChangeUnsupported", "Password changes for Active Directory accounts must be performed in Active Directory."));
        }

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .Select(e => new ValidationError("CurrentPassword", e.Code, e.Description))
                .ToArray();
            return Result.Failure(Error.Validation(errors));
        }

        user.MustChangePassword = false;
        user.UpdatedAtUtc = dateTimeProvider.UtcNow;
        await userManager.UpdateAsync(user);
        await signInManager.RefreshSignInAsync(user);

        return Result.Success();
    }

    public async Task<Result<UserProfileDto>> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Id,
                Email = u.Email ?? string.Empty,
                u.FirstName,
                u.LastName,
                u.DisplayName,
                u.PhoneNumber,
                u.DepartmentId,
                u.AuthenticationSource,
                u.PreferredTheme
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return Result.Failure<UserProfileDto>(Error.NotFound("User.NotFound", "User not found."));
        }

        string? departmentName = null;
        if (user.DepartmentId.HasValue)
        {
            departmentName = await dbContext.Departments
                .AsNoTracking()
                .Where(d => d.Id == user.DepartmentId.Value)
                .Select(d => d.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var roles = await dbContext.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Join(dbContext.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (_, r) => r.Name ?? string.Empty)
            .OrderBy(name => name)
            .ToArrayAsync(cancellationToken);

        return Result.Success(new UserProfileDto(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.DisplayName,
            user.PhoneNumber,
            departmentName,
            user.AuthenticationSource,
            user.PreferredTheme,
            roles));
    }

    public async Task<Result> UpdateProfileAsync(
        Guid userId,
        string firstName,
        string lastName,
        string? phoneNumber,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));
        }

        user.FirstName = firstName.Trim();
        user.LastName = lastName.Trim();
        user.DisplayName = $"{user.FirstName} {user.LastName}".Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        user.UpdatedAtUtc = dateTimeProvider.UtcNow;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            return Result.Failure(Error.Failure("User.UpdateFailed", "Failed to update user profile."));
        }

        await signInManager.RefreshSignInAsync(user);
        return Result.Success();
    }

    public async Task<Result> UpdatePreferredThemeAsync(
        Guid userId,
        ThemeMode theme,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Result.Failure(Error.NotFound("User.NotFound", "User not found."));
        }

        user.PreferredTheme = theme;
        user.UpdatedAtUtc = dateTimeProvider.UtcNow;
        await userManager.UpdateAsync(user);
        await signInManager.RefreshSignInAsync(user);
        return Result.Success();
    }

    private async Task<Result<LoginOutcomeDto>> SignInActiveDirectoryUserAsync(
        ActiveDirectoryUserDto adUser,
        bool rememberMe,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.ExternalSubjectId == adUser.ExternalSubjectId, cancellationToken)
            ?? await userManager.FindByEmailAsync(adUser.Email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = adUser.Email,
                Email = adUser.Email,
                EmailConfirmed = true,
                FirstName = adUser.FirstName,
                LastName = adUser.LastName,
                DisplayName = adUser.DisplayName,
                IsActive = true,
                AuthenticationSource = AuthenticationSource.ActiveDirectory,
                ExternalSubjectId = adUser.ExternalSubjectId,
                MustChangePassword = false,
                CreatedAtUtc = dateTimeProvider.UtcNow
            };

            var createResult = await userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                return Result.Failure<LoginOutcomeDto>(NeutralInvalidCredentialsError);
            }
        }
        else
        {
            if (!user.IsActive)
            {
                return Result.Failure<LoginOutcomeDto>(NeutralInvalidCredentialsError);
            }

            user.FirstName = adUser.FirstName;
            user.LastName = adUser.LastName;
            user.DisplayName = adUser.DisplayName;
            user.ExternalSubjectId = adUser.ExternalSubjectId;
            user.AuthenticationSource = AuthenticationSource.ActiveDirectory;
            user.UpdatedAtUtc = dateTimeProvider.UtcNow;
            await userManager.UpdateAsync(user);
        }

        await SyncRolesAsync(user, adUser.MappedRoles);

        user.LastLoginAtUtc = dateTimeProvider.UtcNow;
        await userManager.UpdateAsync(user);

        await signInManager.SignInAsync(user, isPersistent: rememberMe);

        return Result.Success(new LoginOutcomeDto(
            user.Id,
            user.Email ?? user.UserName ?? string.Empty,
            user.DisplayName,
            MustChangePassword: false,
            user.PreferredTheme));
    }

    private async Task SyncRolesAsync(ApplicationUser user, IReadOnlyList<string> desiredRoles)
    {
        var existingRoles = await userManager.GetRolesAsync(user);
        var toAdd = desiredRoles.Except(existingRoles, StringComparer.OrdinalIgnoreCase).ToArray();
        var toRemove = existingRoles.Except(desiredRoles, StringComparer.OrdinalIgnoreCase).ToArray();

        if (toRemove.Length > 0)
        {
            await userManager.RemoveFromRolesAsync(user, toRemove);
        }

        if (toAdd.Length > 0)
        {
            var validRoles = await dbContext.Roles
                .AsNoTracking()
                .Where(r => r.Name != null && toAdd.Contains(r.Name))
                .Select(r => r.Name!)
                .ToArrayAsync();

            if (validRoles.Length > 0)
            {
                await userManager.AddToRolesAsync(user, validRoles);
            }
        }
    }
}
