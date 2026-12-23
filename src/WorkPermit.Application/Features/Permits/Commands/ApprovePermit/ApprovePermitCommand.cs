using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Permits.Commands.ApprovePermit;

public sealed record ApprovePermitCommand(
    Guid PermitId,
    Guid ConcurrencyStamp,
    string? Comment = null)
    : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.PermitsApprove;
}

public sealed class ApprovePermitCommandValidator : AbstractValidator<ApprovePermitCommand>
{
    public ApprovePermitCommandValidator()
    {
        RuleFor(x => x.PermitId).NotEmpty();
        RuleFor(x => x.ConcurrencyStamp).NotEmpty();
        RuleFor(x => x.Comment).MaximumLength(1000);
    }
}

internal sealed class ApprovePermitCommandHandler(
    IPermitReadService permitReadService,
    IPermitWriteService permitWriteService,
    ICurrentUserService currentUserService)
    : ICommandHandler<ApprovePermitCommand, Result>
{
    public async Task<Result> HandleAsync(ApprovePermitCommand command, CancellationToken cancellationToken)
    {
        if (!currentUserService.UserId.HasValue)
        {
            return Result.Failure(Error.Unauthorized());
        }

        var permit = await permitReadService.GetByIdAsync(command.PermitId, cancellationToken);
        if (permit is null)
        {
            return Result.Failure(Error.NotFound("Permit.NotFound", "Work permit not found."));
        }

        var scopeCheck = DepartmentScopeGuard.EnsureCanAccessDepartment(currentUserService, permit.DepartmentId);
        if (scopeCheck.IsFailure)
        {
            return scopeCheck;
        }

        return await permitWriteService.ApproveAsync(
            command.PermitId,
            command.ConcurrencyStamp,
            currentUserService.UserId.Value,
            currentUserService.UserName,
            command.Comment,
            cancellationToken);
    }
}
