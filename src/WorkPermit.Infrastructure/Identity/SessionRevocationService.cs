using Microsoft.Extensions.Caching.Memory;

namespace WorkPermit.Infrastructure.Identity;

public interface ISessionRevocationService
{
    void RevokeUser(Guid userId, DateTime revokedAtUtc);

    bool IsRevoked(Guid userId, DateTime? issuedUtc);
}

internal sealed class SessionRevocationService(IMemoryCache cache) : ISessionRevocationService
{
    private static string BuildKey(Guid userId) => $"revoked-user:{userId:N}";

    public void RevokeUser(Guid userId, DateTime revokedAtUtc)
    {
        cache.Set(BuildKey(userId), revokedAtUtc, TimeSpan.FromHours(24));
    }

    public bool IsRevoked(Guid userId, DateTime? issuedUtc)
    {
        if (!cache.TryGetValue<DateTime>(BuildKey(userId), out var revokedAtUtc))
        {
            return false;
        }

        return !issuedUtc.HasValue || issuedUtc.Value <= revokedAtUtc;
    }
}
