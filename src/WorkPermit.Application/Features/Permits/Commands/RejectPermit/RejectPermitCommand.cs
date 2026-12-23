using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Permits.Commands.RejectPermit;

public sealed record RejectPermitCommand(
    Guid PermitId,
    Guid ConcurrencyStamp,
    string Reason)
    : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.PermitsApprove;
}

public sealed class RejectPermitCommandValidator : AbstractValidator<RejectPermitCommand>
{
    public RejectPermitCommandValidator()
    {
        RuleFor(x => x.PermitId).NotEmpty();
        RuleFor(x => x.ConcurrencyStamp).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

internal sealed class RejectPermitCommandHandler(
    IPermitReadService permitReadService,
    IPermitWriteService permitWriteService,
    ICurrentUserService currentUserService)
    : ICommandHandler<RejectPermitCommand, Result>
{
    public async Task<Result> HandleAsync(RejectPermitCommand command, CancellationToken cancellationToken)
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

        return await permitWriteService.RejectAsync(
            command.PermitId,
            command.ConcurrencyStamp,
            currentUserService.UserId.Value,
            currentUserService.UserName,
            command.Reason,
            cancellationToken);
    }
}
