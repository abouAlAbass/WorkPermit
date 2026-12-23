using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Application.Common.Interfaces;

public interface IAuthenticationService
{
    Task<Result<LoginOutcomeDto>> PasswordSignInAsync(
        string emailOrUserName,
        string password,
        bool rememberMe,
        CancellationToken cancellationToken);

    Task SignOutAsync(CancellationToken cancellationToken);

    Task<Result> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken);

    Task<Result<UserProfileDto>> GetProfileAsync(Guid userId, CancellationToken cancellationToken);

    Task<Result> UpdateProfileAsync(
        Guid userId,
        string firstName,
        string lastName,
        string? phoneNumber,
        CancellationToken cancellationToken);

    Task<Result> UpdatePreferredThemeAsync(
        Guid userId,
        ThemeMode theme,
        CancellationToken cancellationToken);
}

public sealed record LoginOutcomeDto(
    Guid UserId,
    string Email,
    string DisplayName,
    bool MustChangePassword,
    ThemeMode? PreferredTheme);

public sealed record UserProfileDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string DisplayName,
    string? PhoneNumber,
    string? DepartmentName,
    AuthenticationSource AuthenticationSource,
    ThemeMode? PreferredTheme,
    IReadOnlyList<string> Roles);

public interface IOrganizationSettingsReadService
{
    Task<OrganizationSettingsDto> GetAsync(CancellationToken cancellationToken);
}

public interface IOrganizationSettingsWriteService
{
    Task<OrganizationSettingsDto> UpdateAsync(
        ThemeMode defaultTheme,
        string brandColorKey,
        Guid? updatedByUserId,
        CancellationToken cancellationToken);
}

public sealed record OrganizationSettingsDto(
    ThemeMode DefaultTheme,
    string BrandColorKey,
    DateTime UpdatedAtUtc);
