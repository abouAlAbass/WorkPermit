using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Application.Features.Auth.Commands.UpdateUserTheme;

public sealed record UpdateUserThemeCommand(ThemeMode Theme) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => string.Empty;
}

public sealed class UpdateUserThemeCommandValidator : AbstractValidator<UpdateUserThemeCommand>
{
    public UpdateUserThemeCommandValidator()
    {
        RuleFor(x => x.Theme).IsInEnum();
    }
}

internal sealed class UpdateUserThemeCommandHandler(
    IAuthenticationService authenticationService,
    ICurrentUserService currentUserService)
    : ICommandHandler<UpdateUserThemeCommand, Result>
{
    public Task<Result> HandleAsync(UpdateUserThemeCommand command, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is not { } userId)
        {
            return Task.FromResult(Result.Failure(Error.Unauthorized()));
        }

        return authenticationService.UpdatePreferredThemeAsync(userId, command.Theme, cancellationToken);
    }
}
