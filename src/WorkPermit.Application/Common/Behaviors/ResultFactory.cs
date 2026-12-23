using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Common.Behaviors;

internal static class ResultFactory
{
    private static readonly ConcurrentDictionary<Type, Func<Error, object>> FailureFactories = new();

    public static TResponse CreateFailure<TResponse>(Error error)
        where TResponse : IResult
    {
        if (typeof(TResponse) == typeof(Result))
        {
            return (TResponse)(object)Result.Failure(error);
        }

        var factory = FailureFactories.GetOrAdd(typeof(TResponse), static responseType =>
        {
            if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
            {
                var valueType = responseType.GetGenericArguments()[0];
                var method = typeof(Result)
                    .GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Single(m => m.Name == nameof(Result.Failure) && m.IsGenericMethodDefinition)
                    .MakeGenericMethod(valueType);

                var errorParam = Expression.Parameter(typeof(Error), "error");
                var call = Expression.Call(method, errorParam);
                var cast = Expression.Convert(call, typeof(object));
                return Expression.Lambda<Func<Error, object>>(cast, errorParam).Compile();
            }

            throw new InvalidOperationException($"Unsupported result type '{responseType.FullName}'.");
        });

        return (TResponse)factory(error);
    }
}
