using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Auth.Commands.ResetPassword;

public sealed record ResetPasswordCommand(
    string Email,
    [property: Sensitive] string Token,
    [property: Sensitive] string NewPassword,
    [property: Sensitive] string ConfirmPassword) : ICommand<Result>;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Token).NotEmpty().MaximumLength(1024);
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(12).MaximumLength(256);
        RuleFor(x => x.ConfirmPassword).Equal(x => x.NewPassword).WithErrorCode("PasswordMismatch");
    }
}

internal sealed class ResetPasswordCommandHandler(
    IPasswordResetService passwordResetService,
    IEmailOutboxService emailOutboxService,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<ResetPasswordCommand, Result>
{
    public async Task<Result> HandleAsync(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        var resetResult = await passwordResetService.ResetPasswordAsync(
            command.Email,
            command.Token,
            command.NewPassword,
            cancellationToken);

        if (resetResult.IsFailure)
        {
            return Result.Failure(resetResult.Error);
        }

        var info = resetResult.Value;
        var variables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["app_name"] = "WorkPermit",
            ["display_name"] = info.DisplayName,
            ["changed_at"] = dateTimeProvider.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'", System.Globalization.CultureInfo.InvariantCulture)
        };

        await emailOutboxService.EnqueueFromTemplateAsync(
            "password-changed",
            "fr",
            info.Email,
            info.DisplayName,
            variables,
            cancellationToken);

        return Result.Success();
    }
}
