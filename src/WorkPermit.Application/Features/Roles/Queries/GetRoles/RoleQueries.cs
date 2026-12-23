using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Roles.Queries.GetRoles;

public sealed record GetRolesQuery : IQuery<Result<IReadOnlyList<RoleListItemDto>>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.RolesRead;
}

internal sealed class GetRolesQueryHandler(IRoleReadService readService)
    : IQueryHandler<GetRolesQuery, Result<IReadOnlyList<RoleListItemDto>>>
{
    public async Task<Result<IReadOnlyList<RoleListItemDto>>> HandleAsync(
        GetRolesQuery query,
        CancellationToken cancellationToken)
    {
        var items = await readService.GetAllAsync(cancellationToken);
        return Result.Success(items);
    }
}

public sealed record GetRoleByIdQuery(Guid Id) : IQuery<Result<RoleDetailDto>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.RolesRead;
}

public sealed class GetRoleByIdQueryValidator : AbstractValidator<GetRoleByIdQuery>
{
    public GetRoleByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class GetRoleByIdQueryHandler(IRoleReadService readService)
    : IQueryHandler<GetRoleByIdQuery, Result<RoleDetailDto>>
{
    public async Task<Result<RoleDetailDto>> HandleAsync(GetRoleByIdQuery query, CancellationToken cancellationToken)
    {
        var role = await readService.GetByIdAsync(query.Id, cancellationToken);
        return role is null
            ? Result.Failure<RoleDetailDto>(Error.NotFound("Role.NotFound", "Role not found."))
            : Result.Success(role);
    }
}
