using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.Notifications.Queries.GetNotifications;

public sealed record GetMyNotificationsQuery(int Page = 1, int PageSize = 20)
    : IQuery<Result<NotificationFeedDto>>, IAuthorizedRequest
{
    public string RequiredPermission => string.Empty;
}

public sealed class GetMyNotificationsQueryValidator : AbstractValidator<GetMyNotificationsQuery>
{
    public GetMyNotificationsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

internal sealed class GetMyNotificationsQueryHandler(
    INotificationReadService readService,
    ICurrentUserService currentUserService)
    : IQueryHandler<GetMyNotificationsQuery, Result<NotificationFeedDto>>
{
    public async Task<Result<NotificationFeedDto>> HandleAsync(
        GetMyNotificationsQuery query,
        CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is not { } userId)
        {
            return Result.Failure<NotificationFeedDto>(Error.Unauthorized());
        }

        var feed = await readService.GetForUserAsync(userId, query.Page, query.PageSize, cancellationToken);
        return Result.Success(feed);
    }
}

public sealed record MarkNotificationReadCommand(Guid NotificationId) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => string.Empty;
}

public sealed class MarkNotificationReadCommandValidator : AbstractValidator<MarkNotificationReadCommand>
{
    public MarkNotificationReadCommandValidator() => RuleFor(x => x.NotificationId).NotEmpty();
}

internal sealed class MarkNotificationReadCommandHandler(
    INotificationWriteService writeService,
    ICurrentUserService currentUserService)
    : ICommandHandler<MarkNotificationReadCommand, Result>
{
    public Task<Result> HandleAsync(MarkNotificationReadCommand command, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is not { } userId)
        {
            return Task.FromResult(Result.Failure(Error.Unauthorized()));
        }

        return writeService.MarkAsReadAsync(command.NotificationId, userId, cancellationToken);
    }
}

public sealed record MarkAllNotificationsReadCommand : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => string.Empty;
}

public sealed class MarkAllNotificationsReadCommandValidator : AbstractValidator<MarkAllNotificationsReadCommand>;

internal sealed class MarkAllNotificationsReadCommandHandler(
    INotificationWriteService writeService,
    ICurrentUserService currentUserService)
    : ICommandHandler<MarkAllNotificationsReadCommand, Result>
{
    public Task<Result> HandleAsync(MarkAllNotificationsReadCommand command, CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is not { } userId)
        {
            return Task.FromResult(Result.Failure(Error.Unauthorized()));
        }

        return writeService.MarkAllAsReadAsync(userId, cancellationToken);
    }
}

public sealed record SendNotificationCommand(
    NotificationTargetKind TargetKind,
    string TargetValue,
    string Title,
    string Message,
    NotificationCategory Category,
    string? LinkUrl) : ICommand<Result<int>>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.NotificationsSend;
}

public sealed class SendNotificationCommandValidator : AbstractValidator<SendNotificationCommand>
{
    public SendNotificationCommandValidator()
    {
        RuleFor(x => x.TargetKind).IsInEnum();
        RuleFor(x => x.TargetValue).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Message).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.LinkUrl).MaximumLength(500);
    }
}

internal sealed class SendNotificationCommandHandler(
    INotificationWriteService writeService,
    INotificationPublisher publisher,
    ICurrentUserService currentUserService)
    : ICommandHandler<SendNotificationCommand, Result<int>>
{
    public async Task<Result<int>> HandleAsync(SendNotificationCommand command, CancellationToken cancellationToken)
    {
        var createResult = await writeService.CreateForTargetAsync(
            command.TargetKind,
            command.TargetValue,
            command.Title,
            command.Message,
            command.Category,
            command.LinkUrl,
            currentUserService.UserId,
            cancellationToken);

        if (createResult.IsFailure)
        {
            return Result.Failure<int>(createResult.Error);
        }

        if (createResult.Value.Count > 0)
        {
            await publisher.PublishAsync(createResult.Value, cancellationToken);
        }

        return Result.Success(createResult.Value.Count);
    }
}
