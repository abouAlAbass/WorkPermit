using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Features.Settings.Queries.GetOrganizationSettings;

public sealed record GetOrganizationSettingsQuery : IQuery<Result<OrganizationSettingsDto>>;

internal sealed class GetOrganizationSettingsQueryHandler(IOrganizationSettingsReadService readService)
    : IQueryHandler<GetOrganizationSettingsQuery, Result<OrganizationSettingsDto>>
{
    public async Task<Result<OrganizationSettingsDto>> HandleAsync(
        GetOrganizationSettingsQuery query,
        CancellationToken cancellationToken)
    {
        var dto = await readService.GetAsync(cancellationToken);
        return Result.Success(dto);
    }
}
