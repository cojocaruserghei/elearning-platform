using EducationPlatform.Infrastructure.Jobs;
using Hangfire;
using Hangfire.Dashboard;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Api.Extensions;

public static class JobsDashboardExtensions
{
    /// <summary>
    /// Maps Hangfire's dashboard at <c>Jobs:Dashboard:Path</c> when <c>Jobs:Dashboard:Enabled</c>. The options
    /// validator allows that only in Development, and the dashboard answers local requests only until an
    /// Admin can be authenticated on a browser page (spec FR-010, research R9).
    /// </summary>
    public static WebApplication MapJobsDashboard(this WebApplication app)
    {
        var dashboard = app.Services.GetRequiredService<IOptions<JobsOptions>>().Value.Dashboard;

        if (dashboard.Enabled)
        {
            app.UseHangfireDashboard(dashboard.Path, new DashboardOptions
            {
                Authorization = [new LocalRequestsOnlyAuthorizationFilter()],
                DisplayStorageConnectionString = false,
                AppPath = null,
            });
        }

        return app;
    }
}
