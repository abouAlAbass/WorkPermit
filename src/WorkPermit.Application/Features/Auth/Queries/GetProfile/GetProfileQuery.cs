using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;

namespace WorkPermit.Application.Features.Auth.Queries.GetProfile;

public sealed record GetProfileQuery : IQuery<Result<UserProfileDto>>, IAuthorizedRequest
{
    public string RequiredPermission => string.Empty;
}

internal sealed class GetProfileQueryHandler(
    IAuthenticationService authenticationService,
    ICurrentUserService currentUserService)
    : IQueryHandler<GetProfileQuery, Result<UserProfileDto>>
{
    public Task<Result<UserProfileDto>> HandleAsync(GetProfileQuery query, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is not { } userId)
        {
            return Task.FromResult(Result.Failure<UserProfileDto>(Error.Unauthorized()));
        }

        return authenticationService.GetProfileAsync(userId, cancellationToken);
    }
}
