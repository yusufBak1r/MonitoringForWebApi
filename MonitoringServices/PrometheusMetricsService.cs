using Prometheus;
using System.Text.RegularExpressions;

public class PrometheusMetricsService
{
   
    private readonly Counter _httpRequests;
    private readonly Histogram _httpDuration;

    // mongo db için  promethues histogram counter nesnelerini tanımlıyoruz 
    private readonly Counter _dbOperations;
    private readonly Histogram _dbDuration;


    private readonly Counter _cacheOperations;


    private readonly Gauge _activeRequests;

    private static readonly Regex NumericIdPattern =new(@"/\d+", RegexOptions.Compiled);

    private static readonly Regex GuidPattern =new(@"/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}", RegexOptions.Compiled);

    public PrometheusMetricsService()
    {

        _httpRequests = Metrics.CreateCounter(
            "http_requests_total","Total HTTP requests",
            new CounterConfiguration
            {
                LabelNames = new[]
                {
                    "method",
                    "path",
                    "status",
                    "client"
                }
            });

        _httpDuration = Metrics.CreateHistogram(
            "app_http_request_duration_seconds","HTTP request duration in seconds",
            new HistogramConfiguration
            {
                LabelNames = new[]
                {
                    "method", "path", "client"
                },

                Buckets = Histogram.ExponentialBuckets(0.001, 2,12)
            });




        _dbOperations = Metrics.CreateCounter(
            "database_operations_total",
            "Total database operations",
            new CounterConfiguration
            {
                LabelNames = new[]
                {
                    "database",
                    "collection",
                    "operation",
                    "status"
                }
            });

        _dbDuration = Metrics.CreateHistogram(
            "database_operation_duration_seconds",
            "Database operation duration in seconds",
            new HistogramConfiguration
            {
                LabelNames = new[]
                {
                    "database",
                    "collection",
                    "operation",
                    "status"
                },

                 Buckets = new[]
                {
                    0.001, 
                    0.002, 
                    0.005, 
                    0.010, 
                    0.025, 
                    0.050, 
                    0.100  
                }
            });




        _cacheOperations = Metrics.CreateCounter(
            "cache_operations_total",
            "Cache operations",
            new CounterConfiguration
            {
                LabelNames = new[]
                {
                    "result"
                }
            });


        _activeRequests = Metrics.CreateGauge(
            "http_requests_in_flight",
            "Number of HTTP requests currently being processed");
    }


    public void RecordHttpRequest( string method,string path,int statusCode, double durationSeconds, string clientType)
    {
        var normalizedPath = NormalizePath(path);

        clientType = NormalizeClientType(clientType);

        _httpRequests .WithLabels( method, normalizedPath, statusCode.ToString(), clientType).Inc();

        _httpDuration.WithLabels( method, normalizedPath, clientType).Observe(durationSeconds);
    }




    public void RecordDatabaseOperation(string database, string collection, string operation,string status,double duration)
    {
        // Operation count
        _dbOperations.WithLabels(  database,collection, operation, status).Inc();

        _dbDuration
            .WithLabels(database,collection,  operation, status) .Observe(duration);
    }


 
    public void RecordCacheOperation(bool hit)
    {
        _cacheOperations.WithLabels(hit ? "hit" : "miss").Inc();
    }

    public void IncrementActiveRequests()
    {
        _activeRequests.Inc();
    }

    public void DecrementActiveRequests()
    {
        _activeRequests.Dec();
    }

    private static string NormalizeClientType(
        string? clientType)
    {
        return clientType?.ToLowerInvariant() switch
        {
            "mobile" => "mobile","web" => "web", _ => "unknown"
        };
    }

    private static string NormalizePath(
        string path)
    {
        path = GuidPattern.Replace(path, "/{id}");

        path = NumericIdPattern.Replace( path,"/{id}");

        return path;
    }
}
