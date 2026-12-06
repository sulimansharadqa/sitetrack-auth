using Hangfire.Dashboard;

namespace sitetrack_02.API.Middleware;

/// <summary>
/// Restricts access to the Hangfire dashboard (/hangfire) to authenticated Admin users only.
/// </summary>
public sealed class HangfireAdminAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        return httpContext.User.Identity?.IsAuthenticated == true
            && httpContext.User.IsInRole("Admin");
    }
}
