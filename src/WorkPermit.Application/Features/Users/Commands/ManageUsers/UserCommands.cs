using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Users.Commands.ManageUsers;

public sealed record CreateUserCommand(
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    Guid? DepartmentId,
    IReadOnlyList<string> Roles) : ICommand<Result<Guid>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.UsersCreate;
}

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PhoneNumber).MaximumLength(32);
        RuleFor(x => x.Roles).NotNull();
    }
}

internal sealed class CreateUserCommandHandler(
    IUserWriteService userWriteService,
    IEmailOutboxService emailOutboxService)
    : ICommandHandler<CreateUserCommand, Result<Guid>>
{
    public async Task<Result<Guid>> HandleAsync(CreateUserCommand command, CancellationToken cancellationToken)
    {
        var createResult = await userWriteService.CreateAsync(
            command.Email,
            command.FirstName,
            command.LastName,
            command.PhoneNumber,
            command.DepartmentId,
            command.Roles,
            cancellationToken);

        if (createResult.IsFailure)
        {
            return Result.Failure<Guid>(createResult.Error);
        }

        var invitation = createResult.Value;
        var variables = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["app_name"] = "WorkPermit",
            ["display_name"] = invitation.DisplayName,
            ["action_url"] = invitation.InvitationUrl,
            ["expiry_minutes"] = "1440"
        };

        var emailResult = await emailOutboxService.EnqueueFromTemplateAsync(
            "user-invitation",
            "fr",
            invitation.Email,
            invitation.DisplayName,
            variables,
            cancellationToken);

        return emailResult.IsFailure
            ? Result.Failure<Guid>(emailResult.Error)
            : Result.Success(invitation.UserId);
    }
}

public sealed record UpdateUserCommand(
    Guid Id,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    Guid? DepartmentId,
    IReadOnlyList<string> Roles) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.UsersUpdate;
}

public sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PhoneNumber).MaximumLength(32);
        RuleFor(x => x.Roles).NotNull();
    }
}

internal sealed class UpdateUserCommandHandler(IUserWriteService userWriteService)
    : ICommandHandler<UpdateUserCommand, Result>
{
    public Task<Result> HandleAsync(UpdateUserCommand command, CancellationToken cancellationToken)
    {
        return userWriteService.UpdateAsync(
            command.Id,
            command.FirstName,
            command.LastName,
            command.PhoneNumber,
            command.DepartmentId,
            command.Roles,
            cancellationToken);
    }
}

public sealed record SetUserActiveStatusCommand(Guid Id, bool IsActive) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.UsersUpdate;
}

public sealed class SetUserActiveStatusCommandValidator : AbstractValidator<SetUserActiveStatusCommand>
{
    public SetUserActiveStatusCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class SetUserActiveStatusCommandHandler(IUserWriteService userWriteService)
    : ICommandHandler<SetUserActiveStatusCommand, Result>
{
    public Task<Result> HandleAsync(SetUserActiveStatusCommand command, CancellationToken cancellationToken)
        => userWriteService.SetActiveStatusAsync(command.Id, command.IsActive, cancellationToken);
}

public sealed record UnlockUserCommand(Guid Id) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.UsersUpdate;
}

public sealed class UnlockUserCommandValidator : AbstractValidator<UnlockUserCommand>
{
    public UnlockUserCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class UnlockUserCommandHandler(IUserWriteService userWriteService)
    : ICommandHandler<UnlockUserCommand, Result>
{
    public Task<Result> HandleAsync(UnlockUserCommand command, CancellationToken cancellationToken)
        => userWriteService.UnlockAsync(command.Id, cancellationToken);
}
