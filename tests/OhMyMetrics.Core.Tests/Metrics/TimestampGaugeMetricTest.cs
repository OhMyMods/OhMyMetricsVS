using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Metrics;

public sealed class TimestampGaugeMetricTest
{
    private static readonly TimestampGaugeMetric LastRun = new(
        "OhMyMetrics.Test",
        "run.last.timestamp",
        "Time of the last run"
    );

    [Fact]
    public void Timestamp_is_a_gauge_in_seconds_with_the_given_name_and_description()
    {
        using var meter = new RecordingMeter();

        LastRun.CreateStateWriter(meter.Meter);

        var gauge = Assert.IsType<Gauge<double>>(Assert.Single(meter.Published));
        Assert.Equal("run.last.timestamp", gauge.Name);
        Assert.Equal("s", gauge.Unit);
        Assert.Equal("Time of the last run", gauge.Description);
    }

    [Fact]
    public void Nothing_is_recorded_until_a_value_is_written()
    {
        using var meter = new RecordingMeter();

        LastRun.CreateStateWriter(meter.Meter);

        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void A_point_in_time_is_recorded_as_unix_time_in_seconds()
    {
        using var meter = new RecordingMeter();
        var write = LastRun.CreateStateWriter(meter.Meter);

        write(new DateTimeOffset(2001, 9, 9, 1, 46, 40, TimeSpan.Zero));
        write(new DateTimeOffset(2001, 9, 9, 1, 46, 41, 500, TimeSpan.Zero));

        Assert.Equal([1_000_000_000, 1_000_000_001.5], meter.Values);
    }

    [Fact]
    public void The_unix_time_does_not_depend_on_the_time_zone_of_the_value()
    {
        using var meter = new RecordingMeter();
        var write = LastRun.CreateStateWriter(meter.Meter);

        write(new DateTimeOffset(2001, 9, 9, 3, 46, 40, TimeSpan.FromHours(2)));

        Assert.Equal([1_000_000_000], meter.Values);
    }

    [Fact]
    public void A_missing_point_in_time_is_not_recorded()
    {
        using var meter = new RecordingMeter();
        var write = LastRun.CreateStateWriter(meter.Meter);

        write(null);
        write(new DateTimeOffset(2001, 9, 9, 1, 46, 40, TimeSpan.Zero));
        write(null);

        Assert.Equal([1_000_000_000], meter.Values);
    }
}
