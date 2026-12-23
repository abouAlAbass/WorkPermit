using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Roles.Commands.ManageRoles;

public sealed record CreateRoleCommand(
    string Name,
    string? Description,
    IReadOnlyList<string> PermissionsList) : ICommand<Result<Guid>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.RolesManage;
}

public sealed class CreateRoleCommandValidator : AbstractValidator<CreateRoleCommand>
{
    private static readonly HashSet<string> ValidPermissions =
        Permissions.All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);

    public CreateRoleCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleForEach(x => x.PermissionsList)
            .Must(p => ValidPermissions.Contains(p))
            .WithErrorCode("UnknownPermission");
    }
}

internal sealed class CreateRoleCommandHandler(IRoleWriteService writeService)
    : ICommandHandler<CreateRoleCommand, Result<Guid>>
{
    public Task<Result<Guid>> HandleAsync(CreateRoleCommand command, CancellationToken cancellationToken)
        => writeService.CreateAsync(command.Name, command.Description, command.PermissionsList, cancellationToken);
}

public sealed record UpdateRoleCommand(
    Guid Id,
    string Name,
    string? Description,
    IReadOnlyList<string> PermissionsList) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.RolesManage;
}

public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    private static readonly HashSet<string> ValidPermissions =
        Permissions.All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);

    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleForEach(x => x.PermissionsList)
            .Must(p => ValidPermissions.Contains(p))
            .WithErrorCode("UnknownPermission");
    }
}

internal sealed class UpdateRoleCommandHandler(IRoleWriteService writeService)
    : ICommandHandler<UpdateRoleCommand, Result>
{
    public Task<Result> HandleAsync(UpdateRoleCommand command, CancellationToken cancellationToken)
        => writeService.UpdateAsync(command.Id, command.Name, command.Description, command.PermissionsList, cancellationToken);
}

public sealed record DeleteRoleCommand(Guid Id) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.RolesManage;
}

public sealed class DeleteRoleCommandValidator : AbstractValidator<DeleteRoleCommand>
{
    public DeleteRoleCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class DeleteRoleCommandHandler(IRoleWriteService writeService)
    : ICommandHandler<DeleteRoleCommand, Result>
{
    public Task<Result> HandleAsync(DeleteRoleCommand command, CancellationToken cancellationToken)
        => writeService.DeleteAsync(command.Id, cancellationToken);
}
