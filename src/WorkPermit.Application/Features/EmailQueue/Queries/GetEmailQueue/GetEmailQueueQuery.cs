using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.EmailQueue.Queries.GetEmailQueue;

public sealed record GetEmailQueueQuery(
    EmailOutboxStatus? Status,
    string? Search,
    int Page = 1,
    int PageSize = 20) : IQuery<Result<PagedResult<EmailQueueItemDto>>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.EmailQueueRead;
}

public sealed class GetEmailQueueQueryValidator : AbstractValidator<GetEmailQueueQuery>
{
    public GetEmailQueueQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
    }
}

internal sealed class GetEmailQueueQueryHandler(IEmailQueueReadService readService)
    : IQueryHandler<GetEmailQueueQuery, Result<PagedResult<EmailQueueItemDto>>>
{
    public async Task<Result<PagedResult<EmailQueueItemDto>>> HandleAsync(
        GetEmailQueueQuery query,
        CancellationToken cancellationToken)
    {
        var result = await readService.GetPagedAsync(
            query.Status,
            query.Search,
            query.Page,
            query.PageSize,
            cancellationToken);

        return Result.Success(result);
    }
}
