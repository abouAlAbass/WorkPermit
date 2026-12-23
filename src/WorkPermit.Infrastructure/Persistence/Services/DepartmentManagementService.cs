using Microsoft.EntityFrameworkCore;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Entities;

namespace WorkPermit.Infrastructure.Persistence.Services;

internal sealed class DepartmentManagementService(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider)
    : IDepartmentReadService, IDepartmentWriteService
{
    public async Task<IReadOnlyList<DepartmentListItemDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var departments = await dbContext.Departments
            .AsNoTracking()
            .OrderBy(d => d.Code)
            .Select(d => new
            {
                d.Id,
                d.Code,
                d.Name,
                d.ParentDepartmentId,
                d.ManagerUserId
            })
            .ToListAsync(cancellationToken);

        var nameLookup = departments.ToDictionary(d => d.Id, d => d.Name);

        var managerIds = departments
            .Where(d => d.ManagerUserId.HasValue)
            .Select(d => d.ManagerUserId!.Value)
            .Distinct()
            .ToArray();

        var managers = managerIds.Length == 0
            ? new Dictionary<Guid, string>()
            : await dbContext.Users
                .AsNoTracking()
                .Where(u => managerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.DisplayName, cancellationToken);

        var memberCounts = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.DepartmentId.HasValue)
            .GroupBy(u => u.DepartmentId!.Value)
            .Select(g => new { DepartmentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.DepartmentId, x => x.Count, cancellationToken);

        return departments
            .Select(d => new DepartmentListItemDto(
                d.Id,
                d.Code,
                d.Name,
                d.ParentDepartmentId,
                d.ParentDepartmentId.HasValue && nameLookup.TryGetValue(d.ParentDepartmentId.Value, out var pName) ? pName : null,
                d.ManagerUserId,
                d.ManagerUserId.HasValue && managers.TryGetValue(d.ManagerUserId.Value, out var mName) ? mName : null,
                memberCounts.GetValueOrDefault(d.Id, 0)))
            .ToArray();
    }

    public async Task<DepartmentDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var dept = await dbContext.Departments
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new
            {
                d.Id,
                d.Code,
                d.Name,
                d.Description,
                d.ParentDepartmentId,
                d.ManagerUserId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (dept is null)
        {
            return null;
        }

        var members = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.DepartmentId == id)
            .OrderBy(u => u.DisplayName)
            .Select(u => new DepartmentMemberDto(u.Id, u.DisplayName, u.Email ?? string.Empty, u.IsActive))
            .ToListAsync(cancellationToken);

        return new DepartmentDetailDto(
            dept.Id,
            dept.Code,
            dept.Name,
            dept.Description,
            dept.ParentDepartmentId,
            dept.ManagerUserId,
            members);
    }

    public async Task<Result<Guid>> CreateAsync(
        string code,
        string name,
        string? description,
        Guid? parentDepartmentId,
        Guid? managerUserId,
        CancellationToken cancellationToken)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        var duplicate = await dbContext.Departments
            .AnyAsync(d => d.Code == normalizedCode, cancellationToken);

        if (duplicate)
        {
            return Result.Failure<Guid>(Error.Conflict("Department.DuplicateCode", "A department with this code already exists."));
        }

        var department = Department.Create(normalizedCode, name, description, parentDepartmentId, managerUserId);
        dbContext.Departments.Add(department);
        return Result.Success(department.Id);
    }

    public async Task<Result> UpdateAsync(
        Guid id,
        string code,
        string name,
        string? description,
        Guid? parentDepartmentId,
        Guid? managerUserId,
        CancellationToken cancellationToken)
    {
        var department = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null)
        {
            return Result.Failure(Error.NotFound("Department.NotFound", "Department not found."));
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        var duplicate = await dbContext.Departments
            .AnyAsync(d => d.Id != id && d.Code == normalizedCode, cancellationToken);

        if (duplicate)
        {
            return Result.Failure(Error.Conflict("Department.DuplicateCode", "A department with this code already exists."));
        }

        if (parentDepartmentId.HasValue)
        {
            if (parentDepartmentId.Value == id || await CreatesCycleAsync(id, parentDepartmentId.Value, cancellationToken))
            {
                return Result.Failure(Error.Conflict("Department.HierarchyCycle", "Selected parent department would create a cycle."));
            }
        }

        department.Update(normalizedCode, name, description, parentDepartmentId, managerUserId);
        return Result.Success();
    }

    public async Task<Result> SoftDeleteAsync(Guid id, Guid? deletedByUserId, CancellationToken cancellationToken)
    {
        var department = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null)
        {
            return Result.Failure(Error.NotFound("Department.NotFound", "Department not found."));
        }

        var hasMembers = await dbContext.Users.AnyAsync(u => u.DepartmentId == id, cancellationToken);
        if (hasMembers)
        {
            return Result.Failure(Error.Conflict("Department.HasMembers", "Cannot delete a department that still has assigned members."));
        }

        var hasChildren = await dbContext.Departments.AnyAsync(d => d.ParentDepartmentId == id, cancellationToken);
        if (hasChildren)
        {
            return Result.Failure(Error.Conflict("Department.HasChildren", "Cannot delete a department that still has sub-departments."));
        }

        department.SoftDelete(dateTimeProvider.UtcNow, deletedByUserId);
        return Result.Success();
    }

    private async Task<bool> CreatesCycleAsync(Guid departmentId, Guid proposedParentId, CancellationToken cancellationToken)
    {
        var parentMap = await dbContext.Departments
            .AsNoTracking()
            .ToDictionaryAsync(d => d.Id, d => d.ParentDepartmentId, cancellationToken);

        var current = (Guid?)proposedParentId;
        var visited = new HashSet<Guid>();

        while (current.HasValue && visited.Add(current.Value))
        {
            if (current.Value == departmentId)
            {
                return true;
            }

            current = parentMap.TryGetValue(current.Value, out var next) ? next : null;
        }

        return false;
    }
}
