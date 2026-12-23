using WorkPermit.Application.Common.Interfaces;

namespace WorkPermit.Infrastructure.Services;

internal sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
