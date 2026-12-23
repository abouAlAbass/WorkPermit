using System.Text.Json;
using FluentValidation;
using Microsoft.Extensions.Logging;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Security;

namespace WorkPermit.Application.Features.EmailTemplates.Commands.SendTestEmail;

public sealed record SendTestEmailCommand(
    Guid TemplateId,
    string RecipientEmail) : ICommand<Result>, INonTransactionalCommand, IAuthorizedRequest
{
    public string RequiredPermission => Permissions.EmailTemplatesManage;
}

public sealed class SendTestEmailCommandValidator : AbstractValidator<SendTestEmailCommand>
{
    public SendTestEmailCommandValidator()
    {
        RuleFor(x => x.TemplateId).NotEmpty();
        RuleFor(x => x.RecipientEmail).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

internal sealed class SendTestEmailCommandHandler(
    IEmailTemplateReadService templateReadService,
    IEmailRenderer emailRenderer,
    IEmailSender emailSender,
    IEmailOutboxService emailOutboxService,
    IUnitOfWork unitOfWork,
    ILogger<SendTestEmailCommandHandler> logger)
    : ICommandHandler<SendTestEmailCommand, Result>
{
    public async Task<Result> HandleAsync(SendTestEmailCommand command, CancellationToken cancellationToken)
    {
        var template = await templateReadService.GetByIdAsync(command.TemplateId, cancellationToken);
        if (template is null)
        {
            return Result.Failure(Error.NotFound("EmailTemplate.NotFound", "Email template not found."));
        }

        var allowed = JsonSerializer.Deserialize<string[]>(template.AllowedVariablesJson) ?? [];
        var sampleVariables = allowed.ToDictionary(v => v, v => $"[{v}]", StringComparer.Ordinal);

        var rendered = emailRenderer.Render(
            template.SubjectTemplate,
            template.HtmlBodyTemplate,
            template.TextBodyTemplate,
            allowed,
            sampleVariables);

        if (rendered.IsFailure)
        {
            return Result.Failure(rendered.Error);
        }

        var testSubject = $"[TEST] {rendered.Value.Subject}";

        try
        {
            await emailSender.SendAsync(
                command.RecipientEmail,
                null,
                testSubject,
                rendered.Value.HtmlBody,
                rendered.Value.TextBody,
                cancellationToken);

            return Result.Success();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var queuedId = await emailOutboxService.EnqueueFailedAsync(
                template.Code,
                command.RecipientEmail,
                null,
                testSubject,
                rendered.Value.HtmlBody,
                rendered.Value.TextBody,
                template.ContainsSensitiveContent,
                ex.Message,
                cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(
                    ex,
                    "Test email delivery failed for template {TemplateId}; saved to email queue as {EmailId}.",
                    template.Id,
                    queuedId);
            }

            return Result.Failure(Error.Failure(
                "EmailTemplate.TestSendFailedQueued",
                "Test email delivery failed. The email has been saved to the email queue for retry."));
        }
    }
}
