using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using WorkPermit.Infrastructure.Options;

namespace WorkPermit.Infrastructure.HealthChecks;

internal sealed class SmtpHealthCheck(IOptions<EmailOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        try
        {
            using var client = new SmtpClient();
            var secureSocket = settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
            await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort, secureSocket, cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);
            return HealthCheckResult.Healthy($"SMTP reachable at {settings.SmtpHost}:{settings.SmtpPort}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded($"SMTP unreachable at {settings.SmtpHost}:{settings.SmtpPort}: {ex.Message}");
        }
    }
}
