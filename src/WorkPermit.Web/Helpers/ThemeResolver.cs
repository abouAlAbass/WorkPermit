using WorkPermit.Application.Common.Cqrs;
using WorkPermit.Application.Features.Settings.Queries.GetOrganizationSettings;
using WorkPermit.Domain.Enums;

namespace WorkPermit.Web.Helpers;

public sealed record ResolvedTheme(string DataBsTheme, string DataThemeMode, string BrandColorKey);

public interface IThemeResolver
{
    Task<ResolvedTheme> ResolveAsync(HttpContext httpContext, CancellationToken cancellationToken);
}

internal sealed class ThemeResolver(IDispatcher dispatcher) : IThemeResolver
{
    public const string ThemeCookieName = "WorkPermit.Theme";
    private const string PreferredThemeClaim = "workpermit.preferred_theme";

    public async Task<ResolvedTheme> ResolveAsync(HttpContext httpContext, CancellationToken cancellationToken)
    {
        var settingsResult = await dispatcher.QueryAsync(new GetOrganizationSettingsQuery(), cancellationToken);
        var defaultTheme = settingsResult.IsSuccess ? settingsResult.Value.DefaultTheme : ThemeMode.Light;
        var brandColor = settingsResult.IsSuccess ? settingsResult.Value.BrandColorKey : "indigo";

        var themeMode = defaultTheme;

        var claimTheme = httpContext.User.FindFirst(PreferredThemeClaim)?.Value;
        if (!string.IsNullOrWhiteSpace(claimTheme) && Enum.TryParse<ThemeMode>(claimTheme, ignoreCase: true, out var parsedClaim))
        {
            themeMode = parsedClaim;
        }
        else if (httpContext.Request.Cookies.TryGetValue(ThemeCookieName, out var cookieTheme) &&
                 TryParseThemeKey(cookieTheme, out var parsedCookie))
        {
            themeMode = parsedCookie;
        }

        var modeKey = ToThemeKey(themeMode);
        var effectiveBsTheme = themeMode == ThemeMode.System ? "light" : modeKey;

        return new ResolvedTheme(effectiveBsTheme, modeKey, brandColor);
    }

    public static string ToThemeKey(ThemeMode mode) => mode switch
    {
        ThemeMode.System => "system",
        ThemeMode.Light => "light",
        ThemeMode.Dark => "dark",
        ThemeMode.CorporateBlue => "corporate-blue",
        ThemeMode.EmeraldSlate => "emerald-slate",
        ThemeMode.Claude => "claude",
        ThemeMode.Sap => "sap",
        _ => "light"
    };

    public static bool TryParseThemeKey(string? key, out ThemeMode mode)
    {
        mode = key?.ToLowerInvariant() switch
        {
            "system" => ThemeMode.System,
            "light" => ThemeMode.Light,
            "dark" => ThemeMode.Dark,
            "corporate-blue" => ThemeMode.CorporateBlue,
            "emerald-slate" => ThemeMode.EmeraldSlate,
            "claude" => ThemeMode.Claude,
            "sap" => ThemeMode.Sap,
            _ => ThemeMode.Light
        };

        return key?.ToLowerInvariant() is "system" or "light" or "dark" or "corporate-blue" or "emerald-slate" or "claude" or "sap";
    }
}
