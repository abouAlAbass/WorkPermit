using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Permits;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Dashboard.Queries.GetRequestorDashboard;

public sealed record GetRequestorDashboardQuery(
    PermitType? PermitType = null,
    PermitStatus? Status = null,
    string? Search = null,
    bool OnlyMine = false,
    int Page = 1,
    int PageSize = 15)
    : IQuery<Result<RequestorDashboardDto>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.DashboardRequestor;
}

public sealed class GetRequestorDashboardQueryValidator : AbstractValidator<GetRequestorDashboardQuery>
{
    public GetRequestorDashboardQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(150);
    }
}

internal sealed class GetRequestorDashboardQueryHandler(
    IPermitReadService permitReadService,
    IDepartmentReadService departmentReadService,
    ICurrentUserService currentUserService)
    : IQueryHandler<GetRequestorDashboardQuery, Result<RequestorDashboardDto>>
{
    public async Task<Result<RequestorDashboardDto>> HandleAsync(
        GetRequestorDashboardQuery query,
        CancellationToken cancellationToken)
    {
        var departmentResult = DepartmentScopeGuard.ResolveReadDepartment(currentUserService, requestedDepartmentId: null);
        if (departmentResult.IsFailure)
        {
            return Result.Failure<RequestorDashboardDto>(departmentResult.Error);
        }

        var effectiveDepartmentId = departmentResult.Value;
        var requestorFilter = query.OnlyMine ? currentUserService.UserId : null;

        string? departmentName = null;
        if (effectiveDepartmentId.HasValue)
        {
            var dept = await departmentReadService.GetByIdAsync(effectiveDepartmentId.Value, cancellationToken);
            departmentName = dept?.Name;
        }

        var counts = await permitReadService.GetCountsAsync(effectiveDepartmentId, requestorFilter, cancellationToken);
        var permits = await permitReadService.GetPagedAsync(
            effectiveDepartmentId,
            requestorFilter,
            query.PermitType,
            query.Status,
            query.Search,
            query.Page,
            query.PageSize,
            cancellationToken);

        return Result.Success(new RequestorDashboardDto(
            effectiveDepartmentId,
            departmentName,
            counts,
            permits));
    }
}
