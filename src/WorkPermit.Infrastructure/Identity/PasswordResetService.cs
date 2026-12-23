using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Infrastructure.Options;

namespace WorkPermit.Infrastructure.Identity;

internal sealed class PasswordResetService(
    UserManager<ApplicationUser> userManager,
    IOptions<EmailOptions> emailOptions,
    IDateTimeProvider dateTimeProvider) : IPasswordResetService
{
    public async Task<Result<PasswordResetTokenDto?>> CreateResetTokenAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null || !user.IsActive)
        {
            return Result.Success<PasswordResetTokenDto?>(null);
        }

        if (user.AuthenticationSource == AuthenticationSource.ActiveDirectory)
        {
            return Result.Failure<PasswordResetTokenDto?>(
                Error.Conflict("Auth.AdResetUnsupported", "Local password reset is disabled for Active Directory accounts."));
        }

        var rawToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
        var resetUrl = BuildResetUrl(user.Email!, encodedToken);

        return Result.Success<PasswordResetTokenDto?>(new PasswordResetTokenDto(
            user.Id,
            user.Email!,
            user.DisplayName,
            encodedToken,
            resetUrl));
    }

    public async Task<Result<PasswordResetCompletedDto>> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null || !user.IsActive)
        {
            return Result.Failure<PasswordResetCompletedDto>(
                Error.Validation("Token", "InvalidToken", "Invalid or expired password reset link."));
        }

        if (user.AuthenticationSource == AuthenticationSource.ActiveDirectory)
        {
            return Result.Failure<PasswordResetCompletedDto>(
                Error.Conflict("Auth.AdResetUnsupported", "Local password reset is disabled for Active Directory accounts."));
        }

        string decodedToken;
        try
        {
            decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
        }
        catch (FormatException)
        {
            return Result.Failure<PasswordResetCompletedDto>(
                Error.Validation("Token", "InvalidToken", "Invalid or expired password reset link."));
        }

        var resetResult = await userManager.ResetPasswordAsync(user, decodedToken, newPassword);
        if (!resetResult.Succeeded)
        {
            var errors = resetResult.Errors
                .Select(e => new ValidationError("NewPassword", e.Code, e.Description))
                .ToArray();
            return Result.Failure<PasswordResetCompletedDto>(Error.Validation(errors));
        }

        user.MustChangePassword = false;
        user.UpdatedAtUtc = dateTimeProvider.UtcNow;
        await userManager.UpdateAsync(user);

        return Result.Success(new PasswordResetCompletedDto(user.Id, user.Email!, user.DisplayName));
    }

    public string BuildResetUrl(string email, string token)
    {
        var baseUrl = emailOptions.Value.PublicBaseUrl.TrimEnd('/');
        return $"{baseUrl}/Auth/ResetPassword?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }
}
