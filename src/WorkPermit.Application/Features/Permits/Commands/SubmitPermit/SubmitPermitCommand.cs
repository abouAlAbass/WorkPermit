using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Permits.Commands.SubmitPermit;

public sealed record SubmitPermitCommand(
    Guid PermitId,
    Guid ConcurrencyStamp,
    string? Comment = null)
    : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.PermitsSubmit;
}

public sealed class SubmitPermitCommandValidator : AbstractValidator<SubmitPermitCommand>
{
    public SubmitPermitCommandValidator()
    {
        RuleFor(x => x.PermitId).NotEmpty();
        RuleFor(x => x.ConcurrencyStamp).NotEmpty();
        RuleFor(x => x.Comment).MaximumLength(1000);
    }
}

internal sealed class SubmitPermitCommandHandler(
    IPermitReadService permitReadService,
    IPermitWriteService permitWriteService,
    ICurrentUserService currentUserService)
    : ICommandHandler<SubmitPermitCommand, Result>
{
    public async Task<Result> HandleAsync(SubmitPermitCommand command, CancellationToken cancellationToken)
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

        var submissionErrors = PermitSubmissionRules.ValidateForSubmission(permit);
        if (submissionErrors.Count > 0)
        {
            return Result.Failure(Error.Validation(
                submissionErrors,
                "Permit cannot be submitted because required safety fields are incomplete or out of bounds."));
        }

        return await permitWriteService.SubmitAsync(
            command.PermitId,
            command.ConcurrencyStamp,
            currentUserService.UserId.Value,
            currentUserService.UserName,
            command.Comment,
            cancellationToken);
    }
}
