using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Namespaces;

public static class ServerMetrics
{
    public const string MeterName = "OhMyMetrics.Server";

    public static readonly DurationHistogramMetric TickDuration = new(
        MeterName,
        "vintagestory.server.tick.duration",
        "Time spent doing the work of one server tick"
    )
    {
        Buckets = [0.005, 0.01, 0.015, 0.02, 0.025, 0.033, 0.05, 0.075, 0.1, 0.25, 0.5, 1, 2.5, 5],
    };

    public static readonly DurationGaugeMetric Uptime = new(
        MeterName,
        "vintagestory.server.uptime",
        "Time the server has been running since it started, not counting the time it was paused"
    );

    public static readonly DurationGaugeMetric TickBudget = new(
        MeterName,
        "vintagestory.server.tick.budget",
        "Time the server is configured to allow for one tick"
    );

    public static readonly DurationHistogramMetric SuspendDuration = new(
        MeterName,
        "vintagestory.server.suspend.duration",
        "Time the server stayed suspended, as it is during every autosave"
    )
    {
        Buckets = [0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60],
    };

    public static readonly CounterMetric<LogEntries> LogEntries = new(
        MeterName,
        "vintagestory.server.log.entries",
        "{entry}",
        "Warnings, errors and fatal errors the server has logged"
    )
    {
        Attributes = [AttributeKeys.LogLevel],
        Initial = new LogEntries(),
    };

    public static readonly UpDownCounterMetric MemoryLimit = new(
        MeterName,
        "vintagestory.server.memory.limit",
        "By",
        "Memory use above which the server is configured to shut itself down"
    );

    public static readonly UpDownCounterMetric ErrorLimit = new(
        MeterName,
        "vintagestory.server.error.limit",
        "{error}",
        "Logged errors above which the server is configured to shut itself down"
    );
}
