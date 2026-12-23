using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Departments.Queries.GetDepartments;

public sealed record GetDepartmentsQuery : IQuery<Result<IReadOnlyList<DepartmentListItemDto>>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.DepartmentsRead;
}

internal sealed class GetDepartmentsQueryHandler(IDepartmentReadService readService)
    : IQueryHandler<GetDepartmentsQuery, Result<IReadOnlyList<DepartmentListItemDto>>>
{
    public async Task<Result<IReadOnlyList<DepartmentListItemDto>>> HandleAsync(
        GetDepartmentsQuery query,
        CancellationToken cancellationToken)
    {
        var items = await readService.GetAllAsync(cancellationToken);
        return Result.Success(items);
    }
}

public sealed record GetDepartmentByIdQuery(Guid Id) : IQuery<Result<DepartmentDetailDto>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.DepartmentsRead;
}

public sealed class GetDepartmentByIdQueryValidator : AbstractValidator<GetDepartmentByIdQuery>
{
    public GetDepartmentByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class GetDepartmentByIdQueryHandler(IDepartmentReadService readService)
    : IQueryHandler<GetDepartmentByIdQuery, Result<DepartmentDetailDto>>
{
    public async Task<Result<DepartmentDetailDto>> HandleAsync(
        GetDepartmentByIdQuery query,
        CancellationToken cancellationToken)
    {
        var item = await readService.GetByIdAsync(query.Id, cancellationToken);
        return item is null
            ? Result.Failure<DepartmentDetailDto>(Error.NotFound("Department.NotFound", "Department not found."))
            : Result.Success(item);
    }
}
