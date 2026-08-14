
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using System.Diagnostics;
using System.Net.Http;

namespace Reputasyon.Web.Api.Monitoring;

public class HttpMetricsMiddleware
{
    private readonly RequestDelegate _next;
    private readonly PrometheusMetricsService _metrics;
    public HttpMetricsMiddleware(RequestDelegate next, PrometheusMetricsService metrics)
    {
        _next = next;
        _metrics = metrics;

    }

    public async Task InvokeAsync(HttpContext context)
    {
        _metrics.IncrementActiveRequests();

        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            var routeEndpoint = context.GetEndpoint() as RouteEndpoint;

            var path = routeEndpoint?.RoutePattern?.RawText ?? context.Request.Path.Value ?? "unknown";

            var clientType = context.Request.Headers["X-Client-Type"].FirstOrDefault();

            _metrics.RecordHttpRequest(context.Request.Method, path, context.Response.StatusCode, stopwatch.Elapsed.TotalSeconds, clientType ?? "unknown");
            _metrics.DecrementActiveRequests();
        }
    }

}