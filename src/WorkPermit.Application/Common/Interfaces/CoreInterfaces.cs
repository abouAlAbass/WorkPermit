namespace WorkPermit.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }

    string? UserName { get; }

    Guid? DepartmentId { get; }

    bool IsAuthenticated { get; }

    bool HasPermission(string permission);

    bool IsInRole(string role);

    IReadOnlyCollection<string> Permissions { get; }

    IReadOnlyCollection<string> Roles { get; }
}

public interface ICorrelationContext
{
    string CorrelationId { get; }
}

public interface IUnitOfWork
{
    Task<TResult> ExecuteAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken);

    Task<ITransactionScope> BeginTransactionAsync(CancellationToken cancellationToken);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}

public interface ITransactionScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);

    Task RollbackAsync(CancellationToken cancellationToken);
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
