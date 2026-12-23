using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Infrastructure.Persistence.Services;

internal sealed class OrganizationSettingsService(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    IMemoryCache cache)
    : IOrganizationSettingsReadService, IOrganizationSettingsWriteService
{
    private const string CacheKey = "org-settings";

    public async Task<OrganizationSettingsDto> GetAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue<OrganizationSettingsDto>(CacheKey, out var cached) && cached is not null)
        {
            return cached;
        }

        var dto = await dbContext.OrganizationSettings
            .AsNoTracking()
            .Where(s => s.Id == OrganizationSettings.SingletonId)
            .Select(s => new OrganizationSettingsDto(s.DefaultTheme, s.BrandColorKey, s.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken)
            ?? new OrganizationSettingsDto(ThemeMode.Light, "indigo", dateTimeProvider.UtcNow);

        cache.Set(CacheKey, dto, TimeSpan.FromMinutes(10));
        return dto;
    }

    public async Task<OrganizationSettingsDto> UpdateAsync(
        ThemeMode defaultTheme,
        string brandColorKey,
        Guid? updatedByUserId,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.OrganizationSettings
            .FirstOrDefaultAsync(s => s.Id == OrganizationSettings.SingletonId, cancellationToken);

        var now = dateTimeProvider.UtcNow;
        if (entity is null)
        {
            entity = OrganizationSettings.CreateDefault(now);
            entity.Update(defaultTheme, brandColorKey, now, updatedByUserId);
            dbContext.OrganizationSettings.Add(entity);
        }
        else
        {
            entity.Update(defaultTheme, brandColorKey, now, updatedByUserId);
        }

        var dto = new OrganizationSettingsDto(entity.DefaultTheme, entity.BrandColorKey, entity.UpdatedAtUtc);
        cache.Set(CacheKey, dto, TimeSpan.FromMinutes(10));
        return dto;
    }
}
