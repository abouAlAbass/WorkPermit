using FluentValidation;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.EmailQueue.Commands.ManageEmailQueue;

public sealed record RetryEmailCommand(Guid Id) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.EmailQueueManage;
}

public sealed class RetryEmailCommandValidator : AbstractValidator<RetryEmailCommand>
{
    public RetryEmailCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class RetryEmailCommandHandler(IEmailQueueWriteService writeService)
    : ICommandHandler<RetryEmailCommand, Result>
{
    public Task<Result> HandleAsync(RetryEmailCommand command, CancellationToken cancellationToken)
        => writeService.RetryAsync(command.Id, cancellationToken);
}

public sealed record CancelEmailCommand(Guid Id) : ICommand<Result>, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.EmailQueueManage;
}

public sealed class CancelEmailCommandValidator : AbstractValidator<CancelEmailCommand>
{
    public CancelEmailCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class CancelEmailCommandHandler(IEmailQueueWriteService writeService)
    : ICommandHandler<CancelEmailCommand, Result>
{
    public Task<Result> HandleAsync(CancelEmailCommand command, CancellationToken cancellationToken)
        => writeService.CancelAsync(command.Id, cancellationToken);
}
