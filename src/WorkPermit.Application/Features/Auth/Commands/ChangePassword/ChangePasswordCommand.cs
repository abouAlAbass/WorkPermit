using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Auth.Commands.ChangePassword;

public sealed record ChangePasswordCommand(
    [property: Sensitive] string CurrentPassword,
    [property: Sensitive] string NewPassword,
    [property: Sensitive] string ConfirmPassword) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => string.Empty;
}

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .MaximumLength(256);

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(12)
            .MaximumLength(256)
            .NotEqual(x => x.CurrentPassword)
            .WithErrorCode("PasswordUnchanged");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword)
            .WithErrorCode("PasswordMismatch");
    }
}

internal sealed class ChangePasswordCommandHandler(
    IAuthenticationService authenticationService,
    ICurrentUserService currentUserService)
    : ICommandHandler<ChangePasswordCommand, Result>
{
    public Task<Result> HandleAsync(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is not { } userId)
        {
            return Task.FromResult(Result.Failure(Error.Unauthorized()));
        }

        return authenticationService.ChangePasswordAsync(
            userId,
            command.CurrentPassword,
            command.NewPassword,
            cancellationToken);
    }
}
