using Microsoft.EntityFrameworkCore;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Common.Models;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Infrastructure.Persistence.Services;

internal sealed class AuditLogReadService(ApplicationDbContext dbContext) : IAuditLogReadService
{
    public async Task<PagedResult<AuditLogItemDto>> GetPagedAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        string? entityName,
        string? action,
        string? userName,
        string? correlationId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = dbContext.AuditLogs.AsNoTracking();

        if (fromUtc.HasValue)
        {
            query = query.Where(a => a.TimestampUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            query = query.Where(a => a.TimestampUtc <= toUtc.Value);
        }

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            var term = entityName.Trim();
            query = query.Where(a => a.EntityName.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            var term = action.Trim();
            query = query.Where(a => a.Action == term);
        }

        if (!string.IsNullOrWhiteSpace(userName))
        {
            var term = userName.Trim();
            query = query.Where(a => a.UserName != null && a.UserName.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            var term = correlationId.Trim();
            query = query.Where(a => a.CorrelationId.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogItemDto(
                a.Id,
                a.TimestampUtc,
                a.UserName,
                a.Action,
                a.EntityName,
                a.EntityId,
                a.OldValuesJson,
                a.NewValuesJson,
                a.CorrelationId,
                a.IpAddress))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogItemDto>(items, total, page, pageSize);
    }
}

internal sealed class DashboardReadService(ApplicationDbContext dbContext) : IDashboardReadService
{
    public async Task<DashboardMetricsDto> GetMetricsAsync(CancellationToken cancellationToken)
    {
        var activeUsers = await dbContext.Users
            .AsNoTracking()
            .CountAsync(u => u.IsActive, cancellationToken);

        var departments = await dbContext.Departments
            .AsNoTracking()
            .CountAsync(cancellationToken);

        var failedEmails = await dbContext.EmailOutboxMessages
            .AsNoTracking()
            .CountAsync(m => m.Status == EmailOutboxStatus.Failed, cancellationToken);

        var pendingEmails = await dbContext.EmailOutboxMessages
            .AsNoTracking()
            .CountAsync(m => m.Status == EmailOutboxStatus.Pending, cancellationToken);

        return new DashboardMetricsDto(activeUsers, departments, failedEmails, pendingEmails);
    }
}
