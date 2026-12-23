using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Common.Behaviors;

internal sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IResult
{
    public async Task<TResponse> HandleAsync(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var validatorArray = validators as IValidator<TRequest>[] ?? validators.ToArray();
        if (validatorArray.Length == 0)
        {
            return await next(cancellationToken);
        }

        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(
            validatorArray.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .Select(f => new ValidationError(
                f.PropertyName,
                string.IsNullOrWhiteSpace(f.ErrorCode) ? "Invalid" : f.ErrorCode,
                f.ErrorMessage))
            .ToArray();

        if (failures.Length > 0)
        {
            return ResultFactory.CreateFailure<TResponse>(Error.Validation(failures));
        }

        return await next(cancellationToken);
    }
}
