using System.DirectoryServices.Protocols;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using WorkPermit.Infrastructure.Options;

namespace WorkPermit.Infrastructure.HealthChecks;

internal sealed class ActiveDirectoryHealthCheck(IOptions<ActiveDirectoryOptions> options) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host))
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("ActiveDirectory:Host is not configured."));
        }

        try
        {
            var identifier = new LdapDirectoryIdentifier(settings.Host, settings.Port, fullyQualifiedDnsHostName: true, connectionless: false);
            using var connection = new LdapConnection(identifier)
            {
                AuthType = AuthType.Anonymous,
                Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds)
            };
            connection.SessionOptions.ProtocolVersion = 3;
            connection.SessionOptions.SecureSocketLayer = settings.UseSsl;
            connection.Bind();

            return Task.FromResult(HealthCheckResult.Healthy($"LDAPS reachable at {settings.Host}:{settings.Port}"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Degraded($"LDAPS check warning for {settings.Host}:{settings.Port}: {ex.Message}"));
        }
    }
}
