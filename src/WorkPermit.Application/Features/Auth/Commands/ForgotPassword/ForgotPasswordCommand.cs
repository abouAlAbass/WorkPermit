using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Features.Auth.Commands.ForgotPassword;

public sealed record ForgotPasswordCommand(string Email) : ICommand<Result>;

public sealed class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

internal sealed class ForgotPasswordCommandHandler(
    IPasswordResetService passwordResetService,
    IEmailOutboxService emailOutboxService)
    : ICommandHandler<ForgotPasswordCommand, Result>
{
    public async Task<Result> HandleAsync(ForgotPasswordCommand command, CancellationToken cancellationToken)
    {
        var tokenResult = await passwordResetService.CreateResetTokenAsync(command.Email, cancellationToken);
        if (tokenResult.IsFailure)
        {
            return Result.Failure(tokenResult.Error);
        }

        // Neutral response when account does not exist
        if (tokenResult.Value is null)
        {
            return Result.Success();
        }

        var data = tokenResult.Value;
        var variables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["app_name"] = "WorkPermit",
            ["display_name"] = data.DisplayName,
            ["action_url"] = data.ResetUrl,
            ["expiry_minutes"] = "60"
        };

        var enqueueResult = await emailOutboxService.EnqueueFromTemplateAsync(
            "password-reset",
            "fr",
            data.Email,
            data.DisplayName,
            variables,
            cancellationToken);

        return enqueueResult.IsFailure ? Result.Failure(enqueueResult.Error) : Result.Success();
    }
}
