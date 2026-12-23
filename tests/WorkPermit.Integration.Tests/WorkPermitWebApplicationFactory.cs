using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Infrastructure.Persistence;
using WorkPermit.Infrastructure.Persistence.Seeding;
using Xunit;

namespace WorkPermit.Integration.Tests;

public sealed class WorkPermitWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SeedAdminEmail = "admin@workpermit.test";
    public const string SeedAdminPassword = "Admin_Initial_Password_2026!";

    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("WorkPermit_Test_2026!")
        .Build();

    public ConcurrentBag<SentEmailRecord> SentEmails { get; } = [];

    public bool FailNextEmailSend { get; set; }

    public async Task InitializeAsync()
    {
        await _sqlContainer.StartAsync();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.MigrateAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlContainer.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _sqlContainer.GetConnectionString(),
                ["Database:SeedOnStartup"] = "false",
                ["Authentication:Mode"] = "Local",
                ["Authentication:SeedAdmin:Enabled"] = "true",
                ["Authentication:SeedAdmin:Email"] = SeedAdminEmail,
                ["Authentication:SeedAdmin:Password"] = SeedAdminPassword,
                ["Email:EnableBackgroundProcessor"] = "false",
                ["Email:PublicBaseUrl"] = "https://localhost"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(new RecordingEmailSender(this));
        });
    }

    private sealed class RecordingEmailSender(WorkPermitWebApplicationFactory factory) : IEmailSender
    {
        public Task SendAsync(
            string recipientEmail,
            string? recipientName,
            string subject,
            string htmlBody,
            string textBody,
            CancellationToken cancellationToken)
        {
            if (factory.FailNextEmailSend)
            {
                factory.FailNextEmailSend = false;
                throw new InvalidOperationException("Simulated SMTP outage");
            }

            factory.SentEmails.Add(new SentEmailRecord(recipientEmail, subject, htmlBody, textBody));
            return Task.CompletedTask;
        }
    }

    public sealed record SentEmailRecord(string RecipientEmail, string Subject, string HtmlBody, string TextBody);
}
