using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Permits;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Dashboard.Queries.GetAdminDashboard;

public sealed record GetAdminDashboardQuery(
    Guid? DepartmentId = null,
    PermitType? PermitType = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 15)
    : IQuery<Result<AdminDashboardDto>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.DashboardAdmin;
}

public sealed class GetAdminDashboardQueryValidator : AbstractValidator<GetAdminDashboardQuery>
{
    public GetAdminDashboardQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(150);
    }
}

internal sealed class GetAdminDashboardQueryHandler(
    IPermitReadService permitReadService,
    IDashboardReadService dashboardReadService,
    IRoleReadService roleReadService,
    ICurrentUserService currentUserService)
    : IQueryHandler<GetAdminDashboardQuery, Result<AdminDashboardDto>>
{
    public async Task<Result<AdminDashboardDto>> HandleAsync(
        GetAdminDashboardQuery query,
        CancellationToken cancellationToken)
    {
        var departmentResult = DepartmentScopeGuard.ResolveReadDepartment(currentUserService, query.DepartmentId);
        if (departmentResult.IsFailure)
        {
            return Result.Failure<AdminDashboardDto>(departmentResult.Error);
        }

        var effectiveDepartmentId = departmentResult.Value;

        var permitCounts = await permitReadService.GetCountsAsync(effectiveDepartmentId, requestorId: null, cancellationToken);
        var validationQueue = await permitReadService.GetPagedAsync(
            effectiveDepartmentId,
            requestorId: null,
            query.PermitType,
            PermitStatus.Submitted,
            query.Search,
            query.Page,
            query.PageSize,
            cancellationToken);

        var recentPermits = await permitReadService.GetPagedAsync(
            effectiveDepartmentId,
            requestorId: null,
            query.PermitType,
            status: null,
            query.Search,
            page: 1,
            pageSize: 10,
            cancellationToken);

        var metrics = await dashboardReadService.GetMetricsAsync(cancellationToken);
        var roles = await roleReadService.GetAllAsync(cancellationToken);

        return Result.Success(new AdminDashboardDto(
            permitCounts,
            metrics.ActiveUsersCount,
            metrics.DepartmentsCount,
            roles.Count,
            metrics.FailedEmailsCount,
            metrics.PendingEmailsCount,
            validationQueue,
            recentPermits.Items));
    }
}
