using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Serilog;
using WorkPermit.Application;
using WorkPermit.Application.Common.Interfaces;
using WorkPermit.Infrastructure;
using WorkPermit.Infrastructure.Logging;
using WorkPermit.Infrastructure.Persistence.Seeding;
using WorkPermit.Web.Helpers;
using WorkPermit.Web.Hubs;
using WorkPermit.Web.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration.ConfigureWorkPermitLogging(context.Configuration);
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICorrelationContext, HttpCorrelationContext>();
builder.Services.AddScoped<IThemeResolver, ThemeResolver>();
builder.Services.AddScoped<INotificationPublisher, SignalRNotificationPublisher>();
builder.Services.AddSignalR();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddLocalization();

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Auth/Login");
    options.Conventions.AllowAnonymousToPage("/Auth/ForgotPassword");
    options.Conventions.AllowAnonymousToPage("/Auth/ResetPassword");
    options.Conventions.AllowAnonymousToPage("/Auth/AccessDenied");
    options.Conventions.AllowAnonymousToPage("/Settings/Culture");
    options.Conventions.AllowAnonymousToPage("/Error");
});

var app = builder.Build();

var supportedCultures = new[]
{
    new CultureInfo("fr-FR"),
    new CultureInfo("fr"),
    new CultureInfo("en-US"),
    new CultureInfo("en")
};
var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("fr-FR"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
};
localizationOptions.RequestCultureProviders =
[
    new CookieRequestCultureProvider(),
    new AcceptLanguageHeaderRequestCultureProvider()
];
app.UseRequestLocalization(localizationOptions);

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<MustChangePasswordMiddleware>();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapRazorPages();

var isSeedOnly = args.Any(a =>
    a.Equals("--seed-only", StringComparison.OrdinalIgnoreCase) ||
    a.StartsWith("--seed-only=", StringComparison.OrdinalIgnoreCase));

var migrateOnStartup = app.Configuration.GetValue("Database:MigrateOnStartup", false);
var seedOnStartup = app.Configuration.GetValue("Database:SeedOnStartup", false) || isSeedOnly;

if (migrateOnStartup || seedOnStartup)
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();

    if (migrateOnStartup)
    {
        await seeder.MigrateAsync();
    }

    if (seedOnStartup)
    {
        await seeder.SeedAsync();
    }

    if (isSeedOnly)
    {
        return;
    }
}

app.Run();

public partial class Program;
