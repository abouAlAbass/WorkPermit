namespace WorkPermit.Web.Middleware;

public sealed class MustChangePasswordMiddleware(RequestDelegate next)
{
    private const string MustChangePasswordClaim = "workpermit.must_change_password";

    private static readonly string[] AllowedPaths =
    [
        "/auth/changepassword",
        "/auth/logout",
        "/settings/theme",
        "/health",
        "/error"
    ];

    public Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            context.User.HasClaim(MustChangePasswordClaim, "true"))
        {
            var path = context.Request.Path.Value ?? string.Empty;
            var isStatic = path.StartsWith("/lib/", StringComparison.OrdinalIgnoreCase) ||
                           path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase) ||
                           path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase);

            var isAllowed = isStatic || AllowedPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
            if (!isAllowed)
            {
                context.Response.Redirect("/Auth/ChangePassword");
                return Task.CompletedTask;
            }
        }

        return next(context);
    }
}
