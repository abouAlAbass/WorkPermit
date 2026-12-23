using System.Diagnostics;
using Microsoft.Extensions.Logging;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Common.Behaviors;

internal sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger,
    ICurrentUserService currentUserService,
    ICorrelationContext correlationContext)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IResult
{
    private static readonly string RequestType = typeof(TRequest)
        .GetInterfaces()
        .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<>))
        ? "Command"
        : "Query";

    private static readonly string RequestName = typeof(TRequest).Name;

    public async Task<TResponse> HandleAsync(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var userId = currentUserService.UserId?.ToString() ?? "anonymous";
        var correlationId = correlationContext.CorrelationId;

        try
        {
            var response = await next(cancellationToken);
            stopwatch.Stop();

            if (response.IsSuccess)
            {
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(
                        "Handled {RequestType} {RequestName} for user {UserId} with correlation {CorrelationId} in {DurationMs}ms with outcome {Outcome}",
                        RequestType,
                        RequestName,
                        userId,
                        correlationId,
                        stopwatch.ElapsedMilliseconds,
                        "Success");
                }
            }
            else if (logger.IsEnabled(LogLevel.Warning))
            {
                var outcome = response.Error.Code switch
                {
                    ErrorCode.Validation => "ValidationFailed",
                    ErrorCode.Forbidden => "Forbidden",
                    ErrorCode.Unauthorized => "Unauthorized",
                    ErrorCode.NotFound => "NotFound",
                    ErrorCode.Conflict => "Conflict",
                    _ => "Failed"
                };

                var errors = BuildErrorLogEntries(response.Error);

                logger.LogWarning(
                    "Handled {RequestType} {RequestName} for user {UserId} with correlation {CorrelationId} in {DurationMs}ms with outcome {Outcome} and errors {@Errors}",
                    RequestType,
                    RequestName,
                    userId,
                    correlationId,
                    stopwatch.ElapsedMilliseconds,
                    outcome,
                    errors);
            }

            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(
                    ex,
                    "Unhandled exception in {RequestType} {RequestName} for user {UserId} with correlation {CorrelationId} after {DurationMs}ms with outcome {Outcome}",
                    RequestType,
                    RequestName,
                    userId,
                    correlationId,
                    stopwatch.ElapsedMilliseconds,
                    "UnhandledException");
            }
            throw;
        }
    }

    private static LogErrorEntry[] BuildErrorLogEntries(Error error)
    {
        if (error.ValidationErrors is { Count: > 0 })
        {
            return error.ValidationErrors
                .Select(e => new LogErrorEntry(e.Field, e.Code))
                .ToArray();
        }

        return [new LogErrorEntry(string.Empty, error.ErrorKey)];
    }

    private sealed record LogErrorEntry(string Field, string Code);
}
