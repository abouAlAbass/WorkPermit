using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Permits.Queries.GetPermitDetails;

public sealed record GetPermitDetailsQuery(Guid PermitId)
    : IQuery<Result<PermitDetailsDto>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.PermitsRead;
}

public sealed class GetPermitDetailsQueryValidator : AbstractValidator<GetPermitDetailsQuery>
{
    public GetPermitDetailsQueryValidator()
    {
        RuleFor(x => x.PermitId).NotEmpty();
    }
}

internal sealed class GetPermitDetailsQueryHandler(
    IPermitReadService permitReadService,
    ICurrentUserService currentUserService)
    : IQueryHandler<GetPermitDetailsQuery, Result<PermitDetailsDto>>
{
    public async Task<Result<PermitDetailsDto>> HandleAsync(
        GetPermitDetailsQuery query,
        CancellationToken cancellationToken)
    {
        var permit = await permitReadService.GetByIdAsync(query.PermitId, cancellationToken);
        if (permit is null)
        {
            return Result.Failure<PermitDetailsDto>(Error.NotFound("Permit.NotFound", "Work permit not found."));
        }

        var scopeCheck = DepartmentScopeGuard.EnsureCanAccessDepartment(currentUserService, permit.DepartmentId);
        if (scopeCheck.IsFailure)
        {
            return Result.Failure<PermitDetailsDto>(scopeCheck.Error);
        }

        return Result.Success(permit);
    }
}
