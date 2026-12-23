using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Logs.Queries;

public sealed record GetJsonLogsQuery(
    DateTime? FromUtc,
    DateTime? ToUtc,
    string? Level,
    string? UserId,
    string? RequestName,
    string? CorrelationId,
    int Page = 1,
    int PageSize = 25) : IQuery<Result<PagedResult<JsonLogEntryDto>>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.LogsRead;
}

public sealed class GetJsonLogsQueryValidator : AbstractValidator<GetJsonLogsQuery>
{
    public GetJsonLogsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Level).MaximumLength(32);
        RuleFor(x => x.UserId).MaximumLength(100);
        RuleFor(x => x.RequestName).MaximumLength(150);
        RuleFor(x => x.CorrelationId).MaximumLength(64);
    }
}

internal sealed class GetJsonLogsQueryHandler(ILogReader logReader)
    : IQueryHandler<GetJsonLogsQuery, Result<PagedResult<JsonLogEntryDto>>>
{
    public async Task<Result<PagedResult<JsonLogEntryDto>>> HandleAsync(
        GetJsonLogsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await logReader.QueryAsync(
            query.FromUtc,
            query.ToUtc,
            query.Level,
            query.UserId,
            query.RequestName,
            query.CorrelationId,
            query.Page,
            query.PageSize,
            cancellationToken);

        return Result.Success(result);
    }
}

public sealed record GetAuditLogsQuery(
    DateTime? FromUtc,
    DateTime? ToUtc,
    string? EntityName,
    string? Action,
    string? UserName,
    string? CorrelationId,
    int Page = 1,
    int PageSize = 25) : IQuery<Result<PagedResult<AuditLogItemDto>>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.AuditLogsRead;
}

public sealed class GetAuditLogsQueryValidator : AbstractValidator<GetAuditLogsQuery>
{
    public GetAuditLogsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.EntityName).MaximumLength(128);
        RuleFor(x => x.Action).MaximumLength(64);
        RuleFor(x => x.UserName).MaximumLength(256);
        RuleFor(x => x.CorrelationId).MaximumLength(64);
    }
}

internal sealed class GetAuditLogsQueryHandler(IAuditLogReadService readService)
    : IQueryHandler<GetAuditLogsQuery, Result<PagedResult<AuditLogItemDto>>>
{
    public async Task<Result<PagedResult<AuditLogItemDto>>> HandleAsync(
        GetAuditLogsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await readService.GetPagedAsync(
            query.FromUtc,
            query.ToUtc,
            query.EntityName,
            query.Action,
            query.UserName,
            query.CorrelationId,
            query.Page,
            query.PageSize,
            cancellationToken);

        return Result.Success(result);
    }
}
