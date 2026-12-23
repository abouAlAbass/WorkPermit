using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Dashboard.Queries.GetDashboardSummary;

public sealed record GetDashboardSummaryQuery : IQuery<Result<DashboardSummaryDto>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.DashboardRead;
}

internal sealed class GetDashboardSummaryQueryHandler(
    IDashboardReadService dashboardReadService,
    ILogReader logReader)
    : IQueryHandler<GetDashboardSummaryQuery, Result<DashboardSummaryDto>>
{
    public async Task<Result<DashboardSummaryDto>> HandleAsync(
        GetDashboardSummaryQuery query,
        CancellationToken cancellationToken)
    {
        var metrics = await dashboardReadService.GetMetricsAsync(cancellationToken);
        var recentErrors = await logReader.QueryAsync(
            fromUtc: null,
            toUtc: null,
            level: "Error",
            userId: null,
            requestName: null,
            correlationId: null,
            page: 1,
            pageSize: 10,
            cancellationToken: cancellationToken);

        return Result.Success(new DashboardSummaryDto(
            metrics.ActiveUsersCount,
            metrics.DepartmentsCount,
            metrics.FailedEmailsCount,
            metrics.PendingEmailsCount,
            recentErrors.Items));
    }
}
