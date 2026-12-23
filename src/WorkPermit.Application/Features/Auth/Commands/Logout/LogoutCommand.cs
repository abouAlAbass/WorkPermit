using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Features.Auth.Commands.Logout;

public sealed record LogoutCommand : ICommand<Result>, INonTransactionalCommand;

public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>;

internal sealed class LogoutCommandHandler(IAuthenticationService authenticationService)
    : ICommandHandler<LogoutCommand, Result>
{
    public async Task<Result> HandleAsync(LogoutCommand command, CancellationToken cancellationToken)
    {
        await authenticationService.SignOutAsync(cancellationToken);
        return Result.Success();
    }
}
