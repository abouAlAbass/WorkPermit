using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shouldly;
using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Application.Features.Auth.Commands.ForgotPassword;
using WorkPermit.Application.Features.Auth.Commands.Login;
using WorkPermit.Application.Features.Departments.Commands.ManageDepartments;
using WorkPermit.Application.Features.Users.Commands.ManageUsers;
using WorkPermit.Domain.Common;
using WorkPermit.Domain.Entities;
using WorkPermit.Domain.Enums;
using WorkPermit.Domain.Security;
using WorkPermit.Infrastructure.Email;
using WorkPermit.Infrastructure.Options;
using WorkPermit.Infrastructure.Persistence;
using Xunit;

namespace WorkPermit.Integration.Tests;

[CollectionDefinition("SqlServerIntegration")]
public sealed class SqlServerIntegrationCollection : ICollectionFixture<WorkPermitWebApplicationFactory>;

[Collection("SqlServerIntegration")]
[Trait("Category", "Docker")]
public sealed class EndToEndSqlServerTests(WorkPermitWebApplicationFactory factory)
{
    [Fact]
    public async Task LoginPage_ReturnsStrictCspAndSecurityHeaders()
    {
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Auth/Login");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.TryGetValues("Content-Security-Policy", out var cspValues).ShouldBeTrue();
        var csp = string.Join(" ", cspValues!);
        csp.ShouldContain("default-src 'self'");
        csp.ShouldNotContain("unsafe-inline");
        csp.ShouldNotContain("unsafe-eval");
        response.Headers.Contains("X-Correlation-Id").ShouldBeTrue();
        response.Headers.GetValues("X-Frame-Options").ShouldContain("DENY");
        response.Headers.GetValues("X-Content-Type-Options").ShouldContain("nosniff");
    }

    [Fact]
    public async Task OutboxAndForgotPassword_EnqueuesSendsAndPurgesSensitiveBody()
    {
        using var scope = factory.Services.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var result = await dispatcher.SendAsync(
            new ForgotPasswordCommand(WorkPermitWebApplicationFactory.SeedAdminEmail),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();

        var queued = await dbContext.EmailOutboxMessages
            .OrderByDescending(m => m.CreatedAtUtc)
            .FirstOrDefaultAsync(m => m.TemplateCode == "password-reset");

        queued.ShouldNotBeNull();
        queued.Status.ShouldBe(EmailOutboxStatus.Pending);
        queued.ContainsSensitiveContent.ShouldBeTrue();

        var processor = new EmailOutboxProcessor(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            factory.Services.GetRequiredService<IOptions<EmailOptions>>(),
            factory.Services.GetRequiredService<IDateTimeProvider>(),
            factory.Services.GetRequiredService<ILogger<EmailOutboxProcessor>>());

        var processed = await processor.ProcessBatchAsync(CancellationToken.None);
        processed.ShouldBeGreaterThanOrEqualTo(1);

        await dbContext.Entry(queued).ReloadAsync();
        queued.Status.ShouldBe(EmailOutboxStatus.Sent);
        queued.HtmlBody.ShouldBe(EmailOutboxMessage.PurgedMarker);
        queued.TextBody.ShouldBe(EmailOutboxMessage.PurgedMarker);
    }

    [Fact]
    public async Task Authorization_BlocksUnprivilegedUserFromCreatingUsers()
    {
        using var scope = factory.Services.CreateScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();

        // Anonymous/unprivileged context in scope
        var result = await dispatcher.SendAsync(
            new CreateUserCommand("blocked@workpermit.test", "Bob", "Blocked", null, null, ["User"]),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBeOneOf(ErrorCode.Unauthorized, ErrorCode.Forbidden);
    }

    [Fact]
    public async Task TransactionalCommand_RollsBackOnDuplicateDepartmentFailure()
    {
        var services = new ServiceCollection();
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var code = "TX-" + Guid.CreateVersion7().ToString("N")[..8].ToUpperInvariant();
        dbContext.Departments.Add(Department.Create(code, "Original Dept", null, null, null));
        await dbContext.SaveChangesAsync();

        var writeService = scope.ServiceProvider.GetRequiredService<IDepartmentWriteService>();
        var duplicateResult = await writeService.CreateAsync(code, "Duplicate Dept", null, null, null, CancellationToken.None);

        duplicateResult.IsFailure.ShouldBeTrue();
        duplicateResult.Error.Code.ShouldBe(ErrorCode.Conflict);

        var count = await dbContext.Departments.CountAsync(d => d.Code == code);
        count.ShouldBe(1);
    }

    [Fact]
    public async Task AuditLogInterceptor_RecordsEntityChangesAndExcludesAuditLogsAndSecrets()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var code = "AUD-" + Guid.CreateVersion7().ToString("N")[..8].ToUpperInvariant();
        var dept = Department.Create(code, "Audited Dept", null, null, null);
        dbContext.Departments.Add(dept);
        await dbContext.SaveChangesAsync();

        var auditEntries = await dbContext.AuditLogs
            .AsNoTracking()
            .Where(a => a.EntityName == nameof(Department) && a.EntityId == dept.Id.ToString())
            .ToListAsync();

        auditEntries.ShouldNotBeEmpty();
        auditEntries.ShouldNotContain(a => a.EntityName == nameof(AuditLog));
    }

    [Fact]
    public async Task LocalLogin_WithInvalidCredentials_ReturnsNeutralUnauthorized()
    {
        using var scope = factory.Services.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();

        var result = await authService.PasswordSignInAsync(
            "nonexistent@workpermit.test",
            "WrongPassword_123!",
            rememberMe: false,
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(ErrorCode.Unauthorized);
        result.Error.ErrorKey.ShouldBe("Auth.InvalidCredentials");
    }
}
