using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Application.Common.Interfaces;

public interface IUserReadService
{
    Task<PagedResult<UserListItemDto>> GetPagedAsync(
        string? search,
        bool? isActive,
        Guid? departmentId,
        string? roleName,
        string? sortBy,
        SortDirection sortDirection,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<UserDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}

public interface IUserWriteService
{
    Task<Result<CreatedUserInvitationDto>> CreateAsync(
        string email,
        string firstName,
        string lastName,
        string? phoneNumber,
        Guid? departmentId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        Guid id,
        string firstName,
        string lastName,
        string? phoneNumber,
        Guid? departmentId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken);

    Task<Result> SetActiveStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken);

    Task<Result> UnlockAsync(Guid id, CancellationToken cancellationToken);
}

public sealed record UserListItemDto(
    Guid Id,
    string Email,
    string DisplayName,
    string? DepartmentName,
    AuthenticationSource AuthenticationSource,
    bool IsActive,
    bool IsLockedOut,
    IReadOnlyList<string> Roles,
    DateTime CreatedAtUtc);

public sealed record UserDetailDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    Guid? DepartmentId,
    AuthenticationSource AuthenticationSource,
    bool IsActive,
    bool IsLockedOut,
    IReadOnlyList<string> Roles);

public sealed record CreatedUserInvitationDto(
    Guid UserId,
    string Email,
    string DisplayName,
    string InvitationUrl);

public interface IDepartmentReadService
{
    Task<IReadOnlyList<DepartmentListItemDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<DepartmentDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}

public interface IDepartmentWriteService
{
    Task<Result<Guid>> CreateAsync(
        string code,
        string name,
        string? description,
        Guid? parentDepartmentId,
        Guid? managerUserId,
        CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        Guid id,
        string code,
        string name,
        string? description,
        Guid? parentDepartmentId,
        Guid? managerUserId,
        CancellationToken cancellationToken);

    Task<Result> SoftDeleteAsync(Guid id, Guid? deletedByUserId, CancellationToken cancellationToken);
}

public sealed record DepartmentListItemDto(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentDepartmentId,
    string? ParentDepartmentName,
    Guid? ManagerUserId,
    string? ManagerDisplayName,
    int MemberCount);

public sealed record DepartmentMemberDto(
    Guid UserId,
    string DisplayName,
    string Email,
    bool IsActive);

public sealed record DepartmentDetailDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    Guid? ParentDepartmentId,
    Guid? ManagerUserId,
    IReadOnlyList<DepartmentMemberDto> Members);

public interface IRoleReadService
{
    Task<IReadOnlyList<RoleListItemDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<RoleDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}

public interface IRoleWriteService
{
    Task<Result<Guid>> CreateAsync(
        string name,
        string? description,
        IReadOnlyCollection<string> permissions,
        CancellationToken cancellationToken);

    Task<Result> UpdateAsync(
        Guid id,
        string name,
        string? description,
        IReadOnlyCollection<string> permissions,
        CancellationToken cancellationToken);

    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken);
}

public sealed record RoleListItemDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsSystemRole,
    int PermissionCount,
    int UserCount);

public sealed record RoleDetailDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsSystemRole,
    IReadOnlyList<string> Permissions);
