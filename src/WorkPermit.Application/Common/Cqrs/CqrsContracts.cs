using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Common.Cqrs;

public interface IRequest<out TResult>;

public interface ICommand<out TResult> : IRequest<TResult>
    where TResult : IResult;

public interface IQuery<out TResult> : IRequest<TResult>
    where TResult : IResult;

public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
    where TResult : IResult
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
    where TResult : IResult
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken);
}

public delegate Task<TResponse> RequestHandlerDelegate<TResponse>(CancellationToken cancellationToken);

public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IResult
{
    Task<TResponse> HandleAsync(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken);
}

public interface IDispatcher
{
    Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default)
        where TResult : IResult;

    Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
        where TResult : IResult;
}

public interface IAuthorizedRequest
{
    string RequiredPermission { get; }
}

/// <summary>
/// Opt-out marker for commands that perform external network calls (e.g. LDAPS, SMTP)
/// and must not execute inside an open SQL transaction.
/// </summary>
public interface INonTransactionalCommand;
