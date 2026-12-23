namespace WorkPermit.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }

    string? UserName { get; }

    bool IsAuthenticated { get; }

    bool HasPermission(string permission);

    IReadOnlyCollection<string> Permissions { get; }
}

public interface ICorrelationContext
{
    string CorrelationId { get; }
}

public interface IUnitOfWork
{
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
