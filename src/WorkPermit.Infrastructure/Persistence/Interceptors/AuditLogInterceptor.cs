using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Security;

namespace WorkPermit.Infrastructure.Persistence.Interceptors;

internal sealed class AuditLogInterceptor(
    IDateTimeProvider dateTimeProvider,
    ICurrentUserService currentUserService,
    ICorrelationContext correlationContext,
    IHttpContextAccessor httpContextAccessor) : SaveChangesInterceptor
{
    private static readonly HashSet<string> SensitivePropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "PasswordHash",
        "SecurityStamp",
        "ConcurrencyStamp",
        "Token",
        "Value",
        "HtmlBody",
        "TextBody"
    };

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            CreateAuditEntries(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void CreateAuditEntries(DbContext context)
    {
        var now = dateTimeProvider.UtcNow;
        var userId = currentUserService.UserId;
        var userName = currentUserService.UserName;
        var correlationId = correlationContext.CorrelationId;
        var ipAddress = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

        var pendingAudits = new List<AuditLog>();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog or PermitAuditLog ||
                entry.State is EntityState.Detached or EntityState.Unchanged)
            {
                continue;
            }

            var entityName = entry.Metadata.ClrType.Name;
            var entityId = ExtractPrimaryKey(entry);
            var action = entry.State switch
            {
                EntityState.Added => "Create",
                EntityState.Modified => "Update",
                EntityState.Deleted => "Delete",
                _ => entry.State.ToString()
            };

            var oldValues = new Dictionary<string, object?>();
            var newValues = new Dictionary<string, object?>();

            var isSensitiveOutbox = entry.Entity is EmailOutboxMessage { ContainsSensitiveContent: true };

            foreach (var property in entry.Properties)
            {
                var propName = property.Metadata.Name;
                if (IsSensitiveProperty(entry.Metadata.ClrType, propName, isSensitiveOutbox))
                {
                    if (entry.State == EntityState.Modified && property.IsModified)
                    {
                        oldValues[propName] = "[REDACTED]";
                        newValues[propName] = "[REDACTED]";
                    }

                    continue;
                }

                switch (entry.State)
                {
                    case EntityState.Added:
                        newValues[propName] = property.CurrentValue;
                        break;
                    case EntityState.Deleted:
                        oldValues[propName] = property.OriginalValue;
                        break;
                    case EntityState.Modified when property.IsModified:
                        oldValues[propName] = property.OriginalValue;
                        newValues[propName] = property.CurrentValue;
                        break;
                }
            }

            pendingAudits.Add(AuditLog.Create(
                now,
                userId,
                userName,
                action,
                entityName,
                entityId,
                oldValues.Count > 0 ? JsonSerializer.Serialize(oldValues) : null,
                newValues.Count > 0 ? JsonSerializer.Serialize(newValues) : null,
                correlationId,
                ipAddress));
        }

        if (pendingAudits.Count > 0)
        {
            context.Set<AuditLog>().AddRange(pendingAudits);
        }
    }

    private static string ExtractPrimaryKey(EntityEntry entry)
    {
        var keyParts = entry.Properties
            .Where(p => p.Metadata.IsPrimaryKey())
            .Select(p => p.CurrentValue?.ToString() ?? string.Empty);

        return string.Join("|", keyParts);
    }

    private static bool IsSensitiveProperty(Type entityType, string propertyName, bool isSensitiveOutbox)
    {
        if (SensitivePropertyNames.Contains(propertyName))
        {
            return true;
        }

        if (isSensitiveOutbox && propertyName is "HtmlBody" or "TextBody" or "Subject")
        {
            return true;
        }

        var propInfo = entityType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        return propInfo?.GetCustomAttribute<SensitiveAttribute>() is not null;
    }
}
