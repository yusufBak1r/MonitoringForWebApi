using MongoDB.Driver.Core.Events;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace Reputation.Common.Monitoring.Mongo;

public sealed class MongoDbCommandListener : IEventSubscriber
{
    private readonly PrometheusMetricsService _metrics;

    private readonly ConcurrentDictionary<long, MongoOperationInfo> _operations = new();

    public MongoDbCommandListener(PrometheusMetricsService metrics)
    {
        _metrics = metrics;
    }

    public bool TryGetEventHandler<TEvent>(
        out Action<TEvent>? handler)
    {
        if (typeof(TEvent) == typeof(CommandStartedEvent))
        {
            handler = (Action<TEvent>)(object) new Action<CommandStartedEvent>(OnStarted);

            return true;
        }

        if (typeof(TEvent) == typeof(CommandSucceededEvent))
        {
            handler = (Action<TEvent>)(object) new Action<CommandSucceededEvent>(OnSucceeded);

            return true;
        }

        if (typeof(TEvent) == typeof(CommandFailedEvent))
        {
            handler = (Action<TEvent>)(object)new Action<CommandFailedEvent>(OnFailed);

            return true;
        }

        handler = null;
        return false;
    }

    private void OnStarted(CommandStartedEvent e)
    {
        if (!IsSupportedOperation(e.CommandName))
            return;

        _operations[e.RequestId] = new MongoOperationInfo
        {
            Stopwatch = Stopwatch.StartNew(), Collection = GetCollection(e), Operation = GetOperation(e.CommandName)
        };
    }

    private void OnSucceeded(CommandSucceededEvent e)
    {
        if (!_operations.TryRemove(e.RequestId, out var operation))
        {
            return;
        }

        operation.Stopwatch.Stop();

        _metrics.RecordDatabaseOperation(
            "MongoDB",  operation.Collection, operation.Operation,   "Success",   operation.Stopwatch.Elapsed.TotalSeconds);
    }

    private void OnFailed(CommandFailedEvent e)
    {
        if (!_operations.TryRemove(e.RequestId, out var operation))
        {
            return;
        }

        operation.Stopwatch.Stop();

        _metrics.RecordDatabaseOperation(
            "MongoDB", operation.Collection, operation.Operation,  "Error", operation.Stopwatch.Elapsed.TotalSeconds);
    }

    private static bool IsSupportedOperation(
        string commandName)
    {
        return commandName switch
        {
            "find" => true,
            "insert" => true,
            "update" => true,
            "delete" => true,
            "aggregate" => true,
            "count" => true,
            "distinct" => true,
            "findAndModify" => true,
            _ => false
        };
    }

    private static string GetOperation(
        string commandName)
    {
        return commandName switch
        {
            "find" => "Find",
            "insert" => "Insert",
            "update" => "Update",
            "delete" => "Delete",
            "aggregate" => "Aggregate",
            "count" => "Count",
            "distinct" => "Distinct",
            "findAndModify" => "FindAndModify",
            _ => commandName
        };
    }

    private static string GetCollection( CommandStartedEvent e)
    {
        var command = e.Command;

        if (!command.Contains(e.CommandName))
            return "unknown";

        var value = command[e.CommandName];

        return value.IsString? value.AsString : "unknown";
    }

    private sealed class MongoOperationInfo
    {
        public Stopwatch Stopwatch { get; init; } = default!;

        public string Collection { get; init; } = "unknown";

        public string Operation { get; init; } = "unknown";
    }
}
