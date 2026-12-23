using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Domain.Enums;
using WorkPermit.Infrastructure.ActiveDirectory;
using WorkPermit.Infrastructure.Email;
using WorkPermit.Infrastructure.HealthChecks;
using WorkPermit.Infrastructure.Identity;
using WorkPermit.Infrastructure.Logging;
using WorkPermit.Infrastructure.Options;
using WorkPermit.Infrastructure.Persistence;
using WorkPermit.Infrastructure.Persistence.Interceptors;
using WorkPermit.Infrastructure.Persistence.Seeding;
using WorkPermit.Infrastructure.Persistence.Services;
using WorkPermit.Infrastructure.Services;
using AppAuthService = WorkPermit.Application.Common.Interfaces.IAuthenticationService;
using InfraAuthService = WorkPermit.Infrastructure.Identity.AuthenticationService;
using WorkPermitAuthOptions = WorkPermit.Infrastructure.Options.AuthenticationOptions;

namespace WorkPermit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMemoryCache();

        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<LoggingOptions>()
            .Bind(configuration.GetSection(LoggingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<WorkPermitAuthOptions>()
            .Bind(configuration.GetSection(WorkPermitAuthOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ActiveDirectoryOptions>()
            .Bind(configuration.GetSection(ActiveDirectoryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<ISessionRevocationService, SessionRevocationService>();

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddScoped<AuditLogInterceptor>();

        var databaseOptions = new DatabaseOptions();
        configuration.GetSection(DatabaseOptions.SectionName).Bind(databaseOptions);

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        var isPostgreSql = string.Equals(
            databaseOptions.Provider,
            DatabaseProviders.PostgreSql,
            StringComparison.OrdinalIgnoreCase);

        if (isPostgreSql)
        {
            services.AddDbContext<PostgreSqlApplicationDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(PostgreSqlApplicationDbContext).Assembly.FullName);
                    npgsql.EnableRetryOnFailure(maxRetryCount: 3);
                });
                options.AddInterceptors(
                    sp.GetRequiredService<AuditableEntityInterceptor>(),
                    sp.GetRequiredService<AuditLogInterceptor>());
            });

            services.AddScoped<ApplicationDbContext>(sp =>
                sp.GetRequiredService<PostgreSqlApplicationDbContext>());
        }
        else if (string.Equals(
                     databaseOptions.Provider,
                     DatabaseProviders.SqlServer,
                     StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<ApplicationDbContext>((sp, options) =>
            {
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                    sql.EnableRetryOnFailure(maxRetryCount: 3);
                });
                options.AddInterceptors(
                    sp.GetRequiredService<AuditableEntityInterceptor>(),
                    sp.GetRequiredService<AuditLogInterceptor>());
            });
        }
        else
        {
            throw new InvalidOperationException(
                $"Unsupported database provider '{databaseOptions.Provider}'. Supported values: '{DatabaseProviders.SqlServer}', '{DatabaseProviders.PostgreSql}'.");
        }

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

        var authSettings = new WorkPermitAuthOptions();
        configuration.GetSection(WorkPermitAuthOptions.SectionName).Bind(authSettings);

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = authSettings.LockoutMaxFailedAccessAttempts;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(authSettings.LockoutMinutes);
                options.Password.RequiredLength = authSettings.PasswordRequiredLength;
                options.Password.RequireDigit = authSettings.PasswordRequireDigit;
                options.Password.RequireLowercase = authSettings.PasswordRequireLowercase;
                options.Password.RequireUppercase = authSettings.PasswordRequireUppercase;
                options.Password.RequireNonAlphanumeric = authSettings.PasswordRequireNonAlphanumeric;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders()
            .AddClaimsPrincipalFactory<WorkPermitClaimsPrincipalFactory>();

        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.FromSeconds(30);
        });

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "WorkPermit.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.LoginPath = "/Auth/Login";
            options.LogoutPath = "/Auth/Logout";
            options.AccessDeniedPath = "/Auth/AccessDenied";
            options.SlidingExpiration = true;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);

            var originalValidate = options.Events.OnValidatePrincipal;
            options.Events.OnValidatePrincipal = async context =>
            {
                if (originalValidate is not null)
                {
                    await originalValidate(context);
                }

                if (context.Principal is null)
                {
                    return;
                }

                var userIdStr = context.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
                if (Guid.TryParse(userIdStr, out var userId))
                {
                    var revocation = context.HttpContext.RequestServices.GetRequiredService<ISessionRevocationService>();
                    if (revocation.IsRevoked(userId, context.Properties.IssuedUtc?.UtcDateTime))
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                    }
                }
            };
        });

        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IActiveDirectoryAuthenticator, LdapActiveDirectoryAuthenticator>();
        services.AddScoped<AppAuthService, InfraAuthService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddScoped<IOrganizationSettingsReadService, OrganizationSettingsService>();
        services.AddScoped<IOrganizationSettingsWriteService, OrganizationSettingsService>();
        services.AddScoped<IUserReadService, UserManagementService>();
        services.AddScoped<IUserWriteService, UserManagementService>();
        services.AddScoped<IDepartmentReadService, DepartmentManagementService>();
        services.AddScoped<IDepartmentWriteService, DepartmentManagementService>();
        services.AddScoped<IRoleReadService, RoleManagementService>();
        services.AddScoped<IRoleWriteService, RoleManagementService>();
        services.AddScoped<INotificationReadService, NotificationService>();
        services.AddScoped<INotificationWriteService, NotificationService>();
        services.AddScoped<IAuditLogReadService, AuditLogReadService>();
        services.AddScoped<IDashboardReadService, DashboardReadService>();
        services.AddScoped<IPermitReadService, PermitService>();
        services.AddScoped<IPermitWriteService, PermitService>();
        services.AddSingleton<ILogReader, FileJsonLogReader>();
        services.AddSingleton<IEmailRenderer, FluidEmailRenderer>();
        services.AddScoped<IEmailSender, MailKitEmailSender>();
        if (isPostgreSql)
        {
            services.AddScoped<IEmailQueueLock, PostgreSqlEmailQueueLock>();
        }
        else
        {
            services.AddScoped<IEmailQueueLock, SqlServerEmailQueueLock>();
        }
        services.AddScoped<IEmailOutboxService, EmailOutboxService>();
        services.AddScoped<IEmailTemplateReadService, EmailTemplateService>();
        services.AddScoped<IEmailTemplateWriteService, EmailTemplateService>();
        services.AddScoped<IEmailQueueReadService, EmailQueueService>();
        services.AddScoped<IEmailQueueWriteService, EmailQueueService>();
        services.AddHostedService<EmailOutboxProcessor>();
        services.AddScoped<DatabaseSeeder>();

        var healthChecks = services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>("database")
            .AddCheck<SmtpHealthCheck>("smtp");

        if (authSettings.Mode is AuthenticationMode.ActiveDirectory or AuthenticationMode.Hybrid)
        {
            healthChecks.AddCheck<ActiveDirectoryHealthCheck>("active-directory");
        }

        return services;
    }
}
