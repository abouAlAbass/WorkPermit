using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Entities;
using WorkPermit.Infrastructure.Options;
using WorkPermit.Infrastructure.Persistence;

namespace WorkPermit.Infrastructure.Email;

internal sealed class EmailOutboxService(
    ApplicationDbContext dbContext,
    IEmailRenderer emailRenderer,
    ICorrelationContext correlationContext,
    IDateTimeProvider dateTimeProvider,
    IOptions<EmailOptions> emailOptions) : IEmailOutboxService
{
    public async Task<Result<Guid>> EnqueueFromTemplateAsync(
        string templateCode,
        string language,
        string recipientEmail,
        string? recipientName,
        IReadOnlyDictionary<string, string> variables,
        CancellationToken cancellationToken)
    {
        var normalizedLang = language.Trim().ToLowerInvariant();
        var template = await dbContext.EmailTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code == templateCode && t.Language == normalizedLang, cancellationToken)
            ?? await dbContext.EmailTemplates
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Code == templateCode, cancellationToken);

        if (template is null)
        {
            return Result.Failure<Guid>(Error.NotFound("EmailTemplate.NotFound", $"Email template '{templateCode}' not found."));
        }

        var allowedVariables = JsonSerializer.Deserialize<string[]>(template.AllowedVariablesJson) ?? [];
        var rendered = emailRenderer.Render(
            template.SubjectTemplate,
            template.HtmlBodyTemplate,
            template.TextBodyTemplate,
            allowedVariables,
            variables);

        if (rendered.IsFailure)
        {
            return Result.Failure<Guid>(rendered.Error);
        }

        var message = EmailOutboxMessage.Create(
            template.Code,
            recipientEmail,
            recipientName,
            rendered.Value.Subject,
            rendered.Value.HtmlBody,
            rendered.Value.TextBody,
            template.ContainsSensitiveContent,
            emailOptions.Value.MaxAttempts,
            correlationContext.CorrelationId,
            dateTimeProvider.UtcNow);

        dbContext.EmailOutboxMessages.Add(message);
        return Result.Success(message.Id);
    }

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
        cancellationToken.ThrowIfCancellationRequested();

        var utcNow = dateTimeProvider.UtcNow;
        var message = EmailOutboxMessage.Create(
            templateCode,
            recipientEmail,
            recipientName,
            subject,
            htmlBody,
            textBody,
            containsSensitiveContent,
            emailOptions.Value.MaxAttempts,
            correlationContext.CorrelationId,
            utcNow);

        message.MarkAttemptFailed(error, utcNow);
        dbContext.EmailOutboxMessages.Add(message);
        return Task.FromResult(message.Id);
    }
}
