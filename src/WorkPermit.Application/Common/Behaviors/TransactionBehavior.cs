using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Common.Behaviors;

internal sealed class TransactionBehavior<TRequest, TResponse>(IUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IResult
{
    private static readonly bool IsTransactionalCommand =
        typeof(TRequest).GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<>)) &&
        !typeof(INonTransactionalCommand).IsAssignableFrom(typeof(TRequest));

    public Task<TResponse> HandleAsync(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!IsTransactionalCommand)
        {
            return next(cancellationToken);
        }

        return unitOfWork.ExecuteAsync(async ct =>
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
            try
            {
                var response = await next(ct);

                if (response.IsSuccess)
                {
                    await unitOfWork.SaveChangesAsync(ct);
                    await transaction.CommitAsync(ct);
                }
                else
                {
                    await transaction.RollbackAsync(ct);
                }

                return response;
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // Preserve the original exception so retrying execution strategies and callers see the root cause.
                }

                throw;
            }
        }, cancellationToken);
    }
}
