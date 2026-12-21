using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Tests.Namespaces;

public sealed class ServerMetricsTest
{
    public static TheoryData<MetricBase> All =>
        new()
        {
            ServerMetrics.TickDuration,
            ServerMetrics.Uptime,
            ServerMetrics.TickBudget,
            ServerMetrics.SuspendDuration,
            ServerMetrics.LogEntries,
            ServerMetrics.MemoryLimit,
            ServerMetrics.ErrorLimit,
        };

    public static TheoryData<MetricBase> WithoutAttributes =>
        new()
        {
            ServerMetrics.TickDuration,
            ServerMetrics.Uptime,
            ServerMetrics.TickBudget,
            ServerMetrics.SuspendDuration,
            ServerMetrics.MemoryLimit,
            ServerMetrics.ErrorLimit,
        };

    [Theory]
    [MemberData(nameof(All))]
    public void Every_metric_belongs_to_the_server_meter_and_is_described(MetricBase metric)
    {
        Assert.Equal("OhMyMetrics.Server", metric.MeterName);
        Assert.False(string.IsNullOrWhiteSpace(metric.Description));
    }

    [Theory]
    [MemberData(nameof(WithoutAttributes))]
    public void Metrics_without_attributes_declare_none(MetricBase metric)
    {
        Assert.Empty(metric.Attributes);
        Assert.Null(metric.DetailAttribute);
        Assert.Null(metric.Detailed);
    }

    [Fact]
    public void Tick_duration_is_a_histogram_in_seconds_with_millisecond_buckets()
    {
        DurationHistogramMetric metric = ServerMetrics.TickDuration;

        Assert.Equal("vintagestory.server.tick.duration", metric.Name);
        Assert.Equal("s", metric.Unit);
        Assert.Equal(
            [0.005, 0.01, 0.015, 0.02, 0.025, 0.033, 0.05, 0.075, 0.1, 0.25, 0.5, 1, 2.5, 5],
            metric.Buckets
        );
    }

    [Fact]
    public void Suspend_duration_is_a_histogram_in_seconds_with_buckets_from_milliseconds_to_a_minute()
    {
        DurationHistogramMetric metric = ServerMetrics.SuspendDuration;

        Assert.Equal("vintagestory.server.suspend.duration", metric.Name);
        Assert.Equal("s", metric.Unit);
        Assert.Equal(
            [0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60],
            metric.Buckets
        );
    }

    [Fact]
    public void Uptime_is_a_gauge_in_seconds()
    {
        DurationGaugeMetric metric = ServerMetrics.Uptime;

        Assert.Equal("vintagestory.server.uptime", metric.Name);
        Assert.Equal("s", metric.Unit);
    }

    [Fact]
    public void Tick_budget_is_a_gauge_in_seconds()
    {
        DurationGaugeMetric metric = ServerMetrics.TickBudget;

        Assert.Equal("vintagestory.server.tick.budget", metric.Name);
        Assert.Equal("s", metric.Unit);
    }

    [Fact]
    public void Memory_limit_is_an_up_down_counter_in_bytes()
    {
        UpDownCounterMetric metric = ServerMetrics.MemoryLimit;

        Assert.Equal("vintagestory.server.memory.limit", metric.Name);
        Assert.Equal("By", metric.Unit);
    }

    [Fact]
    public void Error_limit_is_an_up_down_counter_counted_in_errors()
    {
        UpDownCounterMetric metric = ServerMetrics.ErrorLimit;

        Assert.Equal("vintagestory.server.error.limit", metric.Name);
        Assert.Equal("{error}", metric.Unit);
    }

    [Fact]
    public void Log_entries_is_a_counter_counted_in_entries()
    {
        CounterMetric<LogEntries> metric = ServerMetrics.LogEntries;

        Assert.Equal("vintagestory.server.log.entries", metric.Name);
        Assert.Equal("{entry}", metric.Unit);
    }

    [Fact]
    public void Log_entries_export_the_log_level_and_have_no_detail()
    {
        Assert.Equal(["vintagestory.log.level"], ServerMetrics.LogEntries.Attributes);
        Assert.Null(ServerMetrics.LogEntries.DetailAttribute);
        Assert.Null(ServerMetrics.LogEntries.Detailed);
    }

    [Fact]
    public void A_log_entries_sample_sends_exactly_the_declared_keys() =>
        SampleAssert.SendsExactlyTheDeclaredKeys(
            ServerMetrics.LogEntries,
            new LogEntries(Warnings: 1, Errors: 2, Fatals: 3)
        );

    [Fact]
    public void Log_entries_start_every_level_at_zero()
    {
        var initial = Assert.NotNull(ServerMetrics.LogEntries.Initial);

        var measurements = initial.ToMeasurements();

        Assert.Equal(3, measurements.Length);
        Assert.All(measurements, measurement => Assert.Equal(0, measurement.Value));
    }
}
