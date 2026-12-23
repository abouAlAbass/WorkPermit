using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Common.Behaviors;

internal sealed class AuthorizationBehavior<TRequest, TResponse>(ICurrentUserService currentUserService)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IResult
{
    public Task<TResponse> HandleAsync(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is IAuthorizedRequest authorizedRequest)
        {
            if (!currentUserService.IsAuthenticated)
            {
                return Task.FromResult(ResultFactory.CreateFailure<TResponse>(Error.Unauthorized()));
            }

            if (!string.IsNullOrWhiteSpace(authorizedRequest.RequiredPermission) &&
                !currentUserService.HasPermission(authorizedRequest.RequiredPermission))
            {
                return Task.FromResult(ResultFactory.CreateFailure<TResponse>(
                    Error.Forbidden("Auth.MissingPermission", $"Missing required permission '{authorizedRequest.RequiredPermission}'.")));
            }
        }

        return next(cancellationToken);
    }
}
