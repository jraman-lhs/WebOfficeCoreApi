using Hangfire.Dashboard;

namespace LHS_WEB_API.Middlewares
{
    public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context)
        {
            var httpContext = context.GetHttpContext();

            // User must be authenticated
            if (!httpContext.User.Identity?.IsAuthenticated ?? true)
                return false;

            // Only Admin role can access
            return httpContext.User.IsInRole("Admin");
        }
    }
}
