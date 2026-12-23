using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Auth.Commands.Login;

public sealed record LoginCommand(
    string EmailOrUserName,
    [property: Sensitive] string Password,
    bool RememberMe) : ICommand<Result<LoginOutcomeDto>>, INonTransactionalCommand;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.EmailOrUserName)
            .NotEmpty()
            .MaximumLength(256);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MaximumLength(256);
    }
}

internal sealed class LoginCommandHandler(IAuthenticationService authenticationService)
    : ICommandHandler<LoginCommand, Result<LoginOutcomeDto>>
{
    public Task<Result<LoginOutcomeDto>> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        return authenticationService.PasswordSignInAsync(
            command.EmailOrUserName,
            command.Password,
            command.RememberMe,
            cancellationToken);
    }
}
