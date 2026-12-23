using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Permits.Queries.GetPermits;

public sealed record GetPermitsQuery(
    Guid? DepartmentId = null,
    PermitType? PermitType = null,
    PermitStatus? Status = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20)
    : IQuery<Result<PagedResult<PermitListItemDto>>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.PermitsRead;
}

public sealed class GetPermitsQueryValidator : AbstractValidator<GetPermitsQuery>
{
    public GetPermitsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(150);
    }
}

internal sealed class GetPermitsQueryHandler(
    IPermitReadService permitReadService,
    ICurrentUserService currentUserService)
    : IQueryHandler<GetPermitsQuery, Result<PagedResult<PermitListItemDto>>>
{
    public async Task<Result<PagedResult<PermitListItemDto>>> HandleAsync(
        GetPermitsQuery query,
        CancellationToken cancellationToken)
    {
        var departmentResult = DepartmentScopeGuard.ResolveReadDepartment(currentUserService, query.DepartmentId);
        if (departmentResult.IsFailure)
        {
            return Result.Failure<PagedResult<PermitListItemDto>>(departmentResult.Error);
        }

        var result = await permitReadService.GetPagedAsync(
            departmentResult.Value,
            requestorId: null,
            query.PermitType,
            query.Status,
            query.Search,
            query.Page,
            query.PageSize,
            cancellationToken);

        return Result.Success(result);
    }
}
