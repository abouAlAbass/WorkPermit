using System.Net.Sockets;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.EmailTemplates.Commands.SendTestEmail;
using WorkPermit.Domain.Common;
using Xunit;

namespace WorkPermit.Application.Tests;

public sealed class SendTestEmailCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_WhenSmtpFails_SavesEmailToQueueAndReturnsFailure()
    {
        var templateId = Guid.CreateVersion7();
        var template = new EmailTemplateDetailDto(
            templateId,
            "permit-approved",
            "en",
            "Permit Approved",
            "Approved {{PermitNumber}}",
            "<p>Permit {{PermitNumber}}</p>",
            "Permit {{PermitNumber}}",
            "[\"PermitNumber\"]",
            ContainsSensitiveContent: false,
            IsSystem: true);

        var outbox = new RecordingOutboxService();
        var uow = new RecordingUnitOfWork();
        var handler = new SendTestEmailCommandHandler(
            new StubTemplateReadService(template),
            new StubEmailRenderer(),
            new FailingEmailSender(new SocketException(111)),
            outbox,
            uow,
            NullLogger<SendTestEmailCommandHandler>.Instance);

        var result = await handler.HandleAsync(
            new SendTestEmailCommand(templateId, "ops@example.com"),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(ErrorCode.Failure);
        result.Error.ErrorKey.ShouldBe("EmailTemplate.TestSendFailedQueued");
        outbox.QueuedItems.Count.ShouldBe(1);
        outbox.QueuedItems[0].TemplateCode.ShouldBe("permit-approved");
        outbox.QueuedItems[0].RecipientEmail.ShouldBe("ops@example.com");
        outbox.QueuedItems[0].Subject.ShouldBe("[TEST] Approved [PermitNumber]");
        outbox.QueuedItems[0].Error.ShouldNotBeNullOrWhiteSpace();
        uow.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task HandleAsync_WhenSmtpSucceeds_ReturnsSuccessWithoutQueueing()
    {
        var templateId = Guid.CreateVersion7();
        var template = new EmailTemplateDetailDto(
            templateId,
            "permit-approved",
            "en",
            "Permit Approved",
            "Approved",
            "<p>Approved</p>",
            "Approved",
            "[]",
            ContainsSensitiveContent: false,
            IsSystem: true);

        var outbox = new RecordingOutboxService();
        var uow = new RecordingUnitOfWork();
        var handler = new SendTestEmailCommandHandler(
            new StubTemplateReadService(template),
            new StubEmailRenderer(),
            new SucceedingEmailSender(),
            outbox,
            uow,
            NullLogger<SendTestEmailCommandHandler>.Instance);

        var result = await handler.HandleAsync(
            new SendTestEmailCommand(templateId, "ops@example.com"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        outbox.QueuedItems.ShouldBeEmpty();
        uow.SaveCount.ShouldBe(0);
    }

    private sealed class StubTemplateReadService(EmailTemplateDetailDto? template) : IEmailTemplateReadService
    {
        public Task<IReadOnlyList<EmailTemplateListItemDto>> GetAllAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<EmailTemplateListItemDto>>([]);

        public Task<EmailTemplateDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
            => Task.FromResult(template is not null && template.Id == id ? template : null);
    }

    private sealed class StubEmailRenderer : IEmailRenderer
    {
        public Result<RenderedEmailDto> Render(
            string subjectTemplate,
            string htmlBodyTemplate,
            string textBodyTemplate,
            IReadOnlyCollection<string> allowedVariables,
            IReadOnlyDictionary<string, string> variables)
        {
            var subject = subjectTemplate;
            var html = htmlBodyTemplate;
            var text = textBodyTemplate;
            foreach (var (key, value) in variables)
            {
                subject = subject.Replace($"{{{{{key}}}}}", value, StringComparison.Ordinal);
                html = html.Replace($"{{{{{key}}}}}", value, StringComparison.Ordinal);
                text = text.Replace($"{{{{{key}}}}}", value, StringComparison.Ordinal);
            }

            return Result.Success(new RenderedEmailDto(subject, html, text));
        }
    }

    private sealed class FailingEmailSender(Exception exception) : IEmailSender
    {
        public Task SendAsync(
            string recipientEmail,
            string? recipientName,
            string subject,
            string htmlBody,
            string textBody,
            CancellationToken cancellationToken)
            => Task.FromException(exception);
    }

    private sealed class SucceedingEmailSender : IEmailSender
    {
        public Task SendAsync(
            string recipientEmail,
            string? recipientName,
            string subject,
            string htmlBody,
            string textBody,
            CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed record QueuedEmailRecord(
        string TemplateCode,
        string RecipientEmail,
        string Subject,
        string Error);

    private sealed class RecordingOutboxService : IEmailOutboxService
    {
        public List<QueuedEmailRecord> QueuedItems { get; } = [];

        public Task<Result<Guid>> EnqueueFromTemplateAsync(
            string templateCode,
            string language,
            string recipientEmail,
            string? recipientName,
            IReadOnlyDictionary<string, string> variables,
            CancellationToken cancellationToken)
            => Task.FromResult(Result.Success(Guid.CreateVersion7()));

        public Task<Guid> EnqueueFailedAsync(
            string templateCode,
            string recipientEmail,
            string? recipientName,
            string subject,
            string htmlBody,
            string textBody,
            bool containsSensitiveContent,
            string error,
            CancellationToken cancellationToken)
        {
            QueuedItems.Add(new QueuedEmailRecord(templateCode, recipientEmail, subject, error));
            return Task.FromResult(Guid.CreateVersion7());
        }
    }

    private sealed class RecordingUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }

        public Task<TResult> ExecuteAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            CancellationToken cancellationToken)
            => operation(cancellationToken);

        public Task<ITransactionScope> BeginTransactionAsync(CancellationToken cancellationToken)
            => Task.FromResult<ITransactionScope>(new NoOpScope());

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveCount++;
            return Task.FromResult(1);
        }

        private sealed class NoOpScope : ITransactionScope
        {
            public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public Task RollbackAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
