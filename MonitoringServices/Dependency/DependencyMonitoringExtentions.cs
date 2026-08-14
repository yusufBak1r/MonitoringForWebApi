using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Prometheus;
using Reputasyon.Web.Api.Monitoring;
using Reputation.Common.Monitoring.Mongo;

namespace MonitoringServices.Dependency
{
    public static class DependencyMonitoringExtentions
    {
        public static void RegisterMonitoring(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddSingleton<PrometheusMetricsService>();
            //services.AddSingleton<MongoDbCommandListener>();
        }

        public static IApplicationBuilder RegisterMiddleware( this IApplicationBuilder app)
        {
            app.UseRouting();

            app.UseMiddleware<HttpMetricsMiddleware>();

            app.UseHttpMetrics(options =>
            {
                options.AddCustomLabel(
                    "service",context => "Reputasyon.Web.Api");
            });

            return app;
        }

        public static IEndpointRouteBuilder MapMonitoring(
            this IEndpointRouteBuilder endpoints)
        {
       
            endpoints.MapMetrics();

            return endpoints;
        }
    }
}
