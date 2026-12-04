using Hangfire.Dashboard;

namespace BudgetTracker.Web.Authorization
{
    public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context)
        {
            var httpContext = context.GetHttpContext();
            return httpContext.User.Identity != null && httpContext.User.Identity.IsAuthenticated; // Then add roles to check if it's admin IsInRole("Admin") or any other role you want to allow access to the Hangfire dashboard.
        }
    }
}
