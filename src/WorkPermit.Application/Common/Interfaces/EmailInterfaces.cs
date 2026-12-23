using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Application.Common.Interfaces;

public interface IEmailRenderer
{
    Result<RenderedEmailDto> Render(
        string subjectTemplate,
        string htmlBodyTemplate,
        string textBodyTemplate,
        IReadOnlyCollection<string> allowedVariables,
        IReadOnlyDictionary<string, string> variables);
}

public sealed record RenderedEmailDto(string Subject, string HtmlBody, string TextBody);

public interface IEmailSender
{
    Task SendAsync(
        string recipientEmail,
        string? recipientName,
        string subject,
        string htmlBody,
        string textBody,
        CancellationToken cancellationToken);
}

public interface IEmailOutboxService
{
    Task<Result<Guid>> EnqueueFromTemplateAsync(
        string templateCode,
        string language,
        string recipientEmail,
        string? recipientName,
        IReadOnlyDictionary<string, string> variables,
        CancellationToken cancellationToken);

    Task<Guid> EnqueueFailedAsync(
        string templateCode,
        string recipientEmail,
        string? recipientName,
        string subject,
        string htmlBody,
        string textBody,
        bool containsSensitiveContent,
        string error,
        CancellationToken cancellationToken);
}

public interface IEmailQueueLock
{
    Task<IReadOnlyList<Guid>> AcquirePendingBatchAsync(
        string workerId,
        int batchSize,
        TimeSpan lockDuration,
        DateTime utcNow,
        CancellationToken cancellationToken);
}

public interface IEmailTemplateReadService
{
    Task<IReadOnlyList<EmailTemplateListItemDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<EmailTemplateDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}

public interface IEmailTemplateWriteService
{
    Task<Result<Guid>> SaveAsync(
        Guid? id,
        string code,
        string language,
        string name,
        string subjectTemplate,
        string htmlBodyTemplate,
        string textBodyTemplate,
        string allowedVariablesJson,
        bool containsSensitiveContent,
        CancellationToken cancellationToken);
}

public sealed record EmailTemplateListItemDto(
    Guid Id,
    string Code,
    string Language,
    string Name,
    bool ContainsSensitiveContent,
    bool IsSystem,
    DateTime? UpdatedAtUtc);

public sealed record EmailTemplateDetailDto(
    Guid Id,
    string Code,
    string Language,
    string Name,
    string SubjectTemplate,
    string HtmlBodyTemplate,
    string TextBodyTemplate,
    string AllowedVariablesJson,
    bool ContainsSensitiveContent,
    bool IsSystem);

public interface IEmailQueueReadService
{
    Task<PagedResult<EmailQueueItemDto>> GetPagedAsync(
        EmailOutboxStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}

public interface IEmailQueueWriteService
{
    Task<Result> RetryAsync(Guid id, CancellationToken cancellationToken);

    Task<Result> CancelAsync(Guid id, CancellationToken cancellationToken);
}

public sealed record EmailQueueItemDto(
    Guid Id,
    string TemplateCode,
    string RecipientEmail,
    string Subject,
    EmailOutboxStatus Status,
    int AttemptCount,
    int MaxAttempts,
    DateTime NextAttemptAtUtc,
    DateTime? SentAtUtc,
    DateTime CreatedAtUtc,
    string? LastError,
    string CorrelationId,
    bool ContainsSensitiveContent);

public interface IPasswordResetService
{
    Task<Result<PasswordResetTokenDto?>> CreateResetTokenAsync(string email, CancellationToken cancellationToken);

    Task<Result<PasswordResetCompletedDto>> ResetPasswordAsync(
        string email,
        string token,
        string newPassword,
        CancellationToken cancellationToken);

    string BuildResetUrl(string email, string token);
}

public sealed record PasswordResetTokenDto(
    Guid UserId,
    string Email,
    string DisplayName,
    string Token,
    string ResetUrl);

public sealed record PasswordResetCompletedDto(
    Guid UserId,
    string Email,
    string DisplayName);
