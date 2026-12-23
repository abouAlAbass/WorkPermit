using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Infrastructure.Options;
using WorkPermit.Infrastructure.Persistence;

namespace WorkPermit.Infrastructure.Email;

internal sealed class EmailOutboxProcessor(
    IServiceScopeFactory scopeFactory,
    IOptions<EmailOptions> options,
    IDateTimeProvider dateTimeProvider,
    ILogger<EmailOutboxProcessor> logger) : BackgroundService
{
    private readonly string _workerId = $"{Environment.MachineName}:{Guid.CreateVersion7():N}";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.EnableBackgroundProcessor)
        {
            return;
        }

        var pollDelay = TimeSpan.FromSeconds(options.Value.PollIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                if (logger.IsEnabled(LogLevel.Error))
                {
                    logger.LogError(ex, "Email outbox processor encountered an unexpected error.");
                }
            }

            try
            {
                await Task.Delay(pollDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var queueLock = scope.ServiceProvider.GetRequiredService<IEmailQueueLock>();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var settings = options.Value;
        var ids = await queueLock.AcquirePendingBatchAsync(
            _workerId,
            settings.BatchSize,
            TimeSpan.FromSeconds(settings.LockTimeoutSeconds),
            dateTimeProvider.UtcNow,
            cancellationToken);

        if (ids.Count == 0)
        {
            return 0;
        }

        var messages = await dbContext.EmailOutboxMessages
            .Where(m => ids.Contains(m.Id))
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                await sender.SendAsync(
                    message.RecipientEmail,
                    message.RecipientName,
                    message.Subject,
                    message.HtmlBody,
                    message.TextBody,
                    cancellationToken);

                message.MarkSent(dateTimeProvider.UtcNow);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.MarkAttemptFailed(ex.Message, dateTimeProvider.UtcNow);
                if (logger.IsEnabled(LogLevel.Warning))
                {
                    logger.LogWarning(
                        ex,
                        "Failed to send outbox email {EmailId} (attempt {Attempt}/{MaxAttempts}).",
                        message.Id,
                        message.AttemptCount,
                        message.MaxAttempts);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return messages.Count;
    }
}
