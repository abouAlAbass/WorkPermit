using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Departments.Commands.ManageDepartments;

public sealed record CreateDepartmentCommand(
    string Code,
    string Name,
    string? Description,
    Guid? ParentDepartmentId,
    Guid? ManagerUserId) : ICommand<Result<Guid>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.DepartmentsManage;
}

public sealed class CreateDepartmentCommandValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

internal sealed class CreateDepartmentCommandHandler(IDepartmentWriteService writeService)
    : ICommandHandler<CreateDepartmentCommand, Result<Guid>>
{
    public Task<Result<Guid>> HandleAsync(CreateDepartmentCommand command, CancellationToken cancellationToken)
    {
        return writeService.CreateAsync(
            command.Code,
            command.Name,
            command.Description,
            command.ParentDepartmentId,
            command.ManagerUserId,
            cancellationToken);
    }
}

public sealed record UpdateDepartmentCommand(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    Guid? ParentDepartmentId,
    Guid? ManagerUserId) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.DepartmentsManage;
}

public sealed class UpdateDepartmentCommandValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

internal sealed class UpdateDepartmentCommandHandler(IDepartmentWriteService writeService)
    : ICommandHandler<UpdateDepartmentCommand, Result>
{
    public Task<Result> HandleAsync(UpdateDepartmentCommand command, CancellationToken cancellationToken)
    {
        return writeService.UpdateAsync(
            command.Id,
            command.Code,
            command.Name,
            command.Description,
            command.ParentDepartmentId,
            command.ManagerUserId,
            cancellationToken);
    }
}

public sealed record DeleteDepartmentCommand(Guid Id) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.DepartmentsManage;
}

public sealed class DeleteDepartmentCommandValidator : AbstractValidator<DeleteDepartmentCommand>
{
    public DeleteDepartmentCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class DeleteDepartmentCommandHandler(
    IDepartmentWriteService writeService,
    ICurrentUserService currentUserService)
    : ICommandHandler<DeleteDepartmentCommand, Result>
{
    public Task<Result> HandleAsync(DeleteDepartmentCommand command, CancellationToken cancellationToken)
        => writeService.SoftDeleteAsync(command.Id, currentUserService.UserId, cancellationToken);
}
