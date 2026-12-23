using WorkPermit.Domain.Common;

namespace WorkPermit.Domain.Entities;

public sealed class Department : SoftDeletableEntity
{
    private Department()
    {
    }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public Guid? ParentDepartmentId { get; private set; }

    public Department? ParentDepartment { get; private set; }

    public Guid? ManagerUserId { get; private set; }

    public static Department Create(
        string code,
        string name,
        string? description,
        Guid? parentDepartmentId,
        Guid? managerUserId)
    {
        return new Department
        {
            Id = Guid.CreateVersion7(),
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            ParentDepartmentId = parentDepartmentId,
            ManagerUserId = managerUserId
        };
    }

    public void Update(
        string code,
        string name,
        string? description,
        Guid? parentDepartmentId,
        Guid? managerUserId)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        ParentDepartmentId = parentDepartmentId;
        ManagerUserId = managerUserId;
    }
}
