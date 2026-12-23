using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Features.Auth.Commands.UpdateProfile;

public sealed record UpdateProfileCommand(
    string FirstName,
    string LastName,
    string? PhoneNumber) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => string.Empty;
}

public sealed class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PhoneNumber).MaximumLength(32);
    }
}

internal sealed class UpdateProfileCommandHandler(
    IAuthenticationService authenticationService,
    ICurrentUserService currentUserService)
    : ICommandHandler<UpdateProfileCommand, Result>
{
    public Task<Result> HandleAsync(UpdateProfileCommand command, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is not { } userId)
        {
            return Task.FromResult(Result.Failure(Error.Unauthorized()));
        }

        return authenticationService.UpdateProfileAsync(
            userId,
            command.FirstName,
            command.LastName,
            command.PhoneNumber,
            cancellationToken);
    }
}
