using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Common.Cqrs;

internal sealed class Dispatcher(IServiceProvider serviceProvider) : IDispatcher
{
    private static readonly ConcurrentDictionary<Type, object> CommandWrappers = new();
    private static readonly ConcurrentDictionary<Type, object> QueryWrappers = new();

    public Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default)
        where TResult : IResult
    {
        ArgumentNullException.ThrowIfNull(command);

        var wrapper = (CommandHandlerWrapper<TResult>)CommandWrappers.GetOrAdd(
            command.GetType(),
            static commandType => CreateWrapper(typeof(CommandHandlerWrapperImpl<,>), commandType, typeof(TResult)));

        return wrapper.HandleAsync(command, serviceProvider, cancellationToken);
    }

    public Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
        where TResult : IResult
    {
        ArgumentNullException.ThrowIfNull(query);

        var wrapper = (QueryHandlerWrapper<TResult>)QueryWrappers.GetOrAdd(
            query.GetType(),
            static queryType => CreateWrapper(typeof(QueryHandlerWrapperImpl<,>), queryType, typeof(TResult)));

        return wrapper.HandleAsync(query, serviceProvider, cancellationToken);
    }

    private static object CreateWrapper(Type openWrapperType, Type requestType, Type resultType)
    {
        try
        {
            var closedType = openWrapperType.MakeGenericType(requestType, resultType);
            return Activator.CreateInstance(closedType)
                ?? throw new InvalidOperationException($"Unable to instantiate handler wrapper for '{requestType.Name}'.");
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    private abstract class CommandHandlerWrapper<TResult>
        where TResult : IResult
    {
        public abstract Task<TResult> HandleAsync(
            object command,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken);
    }

    private sealed class CommandHandlerWrapperImpl<TCommand, TResult> : CommandHandlerWrapper<TResult>
        where TCommand : ICommand<TResult>
        where TResult : IResult
    {
        public override Task<TResult> HandleAsync(
            object command,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken)
        {
            var typedCommand = (TCommand)command;
            var handler = serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>();
            var behaviors = serviceProvider.GetServices<IPipelineBehavior<TCommand, TResult>>().ToArray();

            RequestHandlerDelegate<TResult> pipeline = ct => handler.HandleAsync(typedCommand, ct);

            for (var i = behaviors.Length - 1; i >= 0; i--)
            {
                var behavior = behaviors[i];
                var next = pipeline;
                pipeline = ct => behavior.HandleAsync(typedCommand, next, ct);
            }

            return pipeline(cancellationToken);
        }
    }

    private abstract class QueryHandlerWrapper<TResult>
        where TResult : IResult
    {
        public abstract Task<TResult> HandleAsync(
            object query,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken);
    }

    private sealed class QueryHandlerWrapperImpl<TQuery, TResult> : QueryHandlerWrapper<TResult>
        where TQuery : IQuery<TResult>
        where TResult : IResult
    {
        public override Task<TResult> HandleAsync(
            object query,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken)
        {
            var typedQuery = (TQuery)query;
            var handler = serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResult>>();
            var behaviors = serviceProvider.GetServices<IPipelineBehavior<TQuery, TResult>>().ToArray();

            RequestHandlerDelegate<TResult> pipeline = ct => handler.HandleAsync(typedQuery, ct);

            for (var i = behaviors.Length - 1; i >= 0; i--)
            {
                var behavior = behaviors[i];
                var next = pipeline;
                pipeline = ct => behavior.HandleAsync(typedQuery, next, ct);
            }

            return pipeline(cancellationToken);
        }
    }
}
