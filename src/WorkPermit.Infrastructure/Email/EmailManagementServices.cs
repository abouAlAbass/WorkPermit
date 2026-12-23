using Microsoft.EntityFrameworkCore;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;
using WorkPermit.Infrastructure.Persistence;

namespace WorkPermit.Infrastructure.Email;

internal sealed class EmailTemplateService(ApplicationDbContext dbContext)
    : IEmailTemplateReadService, IEmailTemplateWriteService
{
    public async Task<IReadOnlyList<EmailTemplateListItemDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await dbContext.EmailTemplates
            .AsNoTracking()
            .OrderBy(t => t.Code)
            .ThenBy(t => t.Language)
            .Select(t => new EmailTemplateListItemDto(
                t.Id,
                t.Code,
                t.Language,
                t.Name,
                t.ContainsSensitiveContent,
                t.IsSystem,
                t.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public Task<EmailTemplateDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return dbContext.EmailTemplates
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new EmailTemplateDetailDto(
                t.Id,
                t.Code,
                t.Language,
                t.Name,
                t.SubjectTemplate,
                t.HtmlBodyTemplate,
                t.TextBodyTemplate,
                t.AllowedVariablesJson,
                t.ContainsSensitiveContent,
                t.IsSystem))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<Guid>> SaveAsync(
        Guid? id,
        string code,
        string language,
        string name,
        string subjectTemplate,
        string htmlBodyTemplate,
        string textBodyTemplate,
        string allowedVariablesJson,
        bool containsSensitiveContent,
        CancellationToken cancellationToken)
    {
        var normalizedCode = code.Trim();
        var normalizedLang = language.Trim().ToLowerInvariant();

        if (id.HasValue)
        {
            var existing = await dbContext.EmailTemplates
                .FirstOrDefaultAsync(t => t.Id == id.Value, cancellationToken);

            if (existing is null)
            {
                return Result.Failure<Guid>(Error.NotFound("EmailTemplate.NotFound", "Email template not found."));
            }

            existing.Update(
                name,
                subjectTemplate,
                htmlBodyTemplate,
                textBodyTemplate,
                allowedVariablesJson,
                containsSensitiveContent);

            return Result.Success(existing.Id);
        }

        var duplicate = await dbContext.EmailTemplates
            .AnyAsync(t => t.Code == normalizedCode && t.Language == normalizedLang, cancellationToken);

        if (duplicate)
        {
            return Result.Failure<Guid>(Error.Conflict("EmailTemplate.Duplicate", "An email template with this code and language already exists."));
        }

        var created = EmailTemplate.Create(
            normalizedCode,
            normalizedLang,
            name,
            subjectTemplate,
            htmlBodyTemplate,
            textBodyTemplate,
            allowedVariablesJson,
            containsSensitiveContent);

        dbContext.EmailTemplates.Add(created);
        return Result.Success(created.Id);
    }
}

internal sealed class EmailQueueService(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider)
    : IEmailQueueReadService, IEmailQueueWriteService
{
    public async Task<PagedResult<EmailQueueItemDto>> GetPagedAsync(
        EmailOutboxStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.EmailOutboxMessages.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(m =>
                m.RecipientEmail.Contains(term) ||
                m.Subject.Contains(term) ||
                m.TemplateCode.Contains(term) ||
                m.CorrelationId.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new EmailQueueItemDto(
                m.Id,
                m.TemplateCode,
                m.RecipientEmail,
                m.Subject,
                m.Status,
                m.AttemptCount,
                m.MaxAttempts,
                m.NextAttemptAtUtc,
                m.SentAtUtc,
                m.CreatedAtUtc,
                m.LastError,
                m.CorrelationId,
                m.ContainsSensitiveContent))
            .ToListAsync(cancellationToken);

        return new PagedResult<EmailQueueItemDto>(items, total, page, pageSize);
    }

    public async Task<Result> RetryAsync(Guid id, CancellationToken cancellationToken)
    {
        var message = await dbContext.EmailOutboxMessages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (message is null)
        {
            return Result.Failure(Error.NotFound("EmailQueue.NotFound", "Queued email not found."));
        }

        return message.RequeueForRetry(dateTimeProvider.UtcNow);
    }

    public async Task<Result> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var message = await dbContext.EmailOutboxMessages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (message is null)
        {
            return Result.Failure(Error.NotFound("EmailQueue.NotFound", "Queued email not found."));
        }

        message.Cancel();
        return Result.Success();
    }
}
