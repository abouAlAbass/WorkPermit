using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Users.Queries.GetUsers;

public sealed record GetUsersQuery(
    string? Search,
    bool? IsActive,
    Guid? DepartmentId,
    string? RoleName,
    string? SortBy = "DisplayName",
    SortDirection SortDirection = SortDirection.Ascending,
    int Page = 1,
    int PageSize = 20) : IQuery<Result<PagedResult<UserListItemDto>>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.UsersRead;
}

public sealed class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    private static readonly HashSet<string> AllowedSorts = new(StringComparer.OrdinalIgnoreCase)
    {
        "DisplayName", "Email", "CreatedAtUtc"
    };

    public GetUsersQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.SortDirection).IsInEnum();
        RuleFor(x => x.SortBy)
            .Must(s => string.IsNullOrWhiteSpace(s) || AllowedSorts.Contains(s))
            .WithErrorCode("InvalidSortField");
    }
}

internal sealed class GetUsersQueryHandler(IUserReadService readService)
    : IQueryHandler<GetUsersQuery, Result<PagedResult<UserListItemDto>>>
{
    public async Task<Result<PagedResult<UserListItemDto>>> HandleAsync(
        GetUsersQuery query,
        CancellationToken cancellationToken)
    {
        var result = await readService.GetPagedAsync(
            query.Search,
            query.IsActive,
            query.DepartmentId,
            query.RoleName,
            query.SortBy,
            query.SortDirection,
            query.Page,
            query.PageSize,
            cancellationToken);

        return Result.Success(result);
    }
}

public sealed record GetUserByIdQuery(Guid Id) : IQuery<Result<UserDetailDto>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.UsersRead;
}

public sealed class GetUserByIdQueryValidator : AbstractValidator<GetUserByIdQuery>
{
    public GetUserByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class GetUserByIdQueryHandler(IUserReadService readService)
    : IQueryHandler<GetUserByIdQuery, Result<UserDetailDto>>
{
    public async Task<Result<UserDetailDto>> HandleAsync(GetUserByIdQuery query, CancellationToken cancellationToken)
    {
        var user = await readService.GetByIdAsync(query.Id, cancellationToken);
        return user is null
            ? Result.Failure<UserDetailDto>(Error.NotFound("User.NotFound", "User not found."))
            : Result.Success(user);
    }
}
