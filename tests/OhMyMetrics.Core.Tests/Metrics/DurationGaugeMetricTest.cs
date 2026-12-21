using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Metrics;

public sealed class DurationGaugeMetricTest
{
    private static readonly DurationGaugeMetric Uptime = new(
        "OhMyMetrics.Test",
        "uptime",
        "Time running"
    );

    [Fact]
    public void Gauge_is_created_in_seconds_with_the_given_name_and_description()
    {
        using var meter = new RecordingMeter();

        Uptime.CreateStateWriter(meter.Meter);

        var gauge = Assert.IsType<Gauge<double>>(Assert.Single(meter.Published));
        Assert.Equal("uptime", gauge.Name);
        Assert.Equal("s", gauge.Unit);
        Assert.Equal("Time running", gauge.Description);
    }

    [Fact]
    public void Nothing_is_recorded_until_a_value_is_written()
    {
        using var meter = new RecordingMeter();

        Uptime.CreateStateWriter(meter.Meter);

        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void A_polled_duration_is_recorded_in_seconds()
    {
        using var meter = new RecordingMeter();
        var write = Uptime.CreateStateWriter(meter.Meter);

        write(TimeSpan.FromSeconds(90));
        write(TimeSpan.FromMilliseconds(1500));

        Assert.Equal([90, 1.5], meter.Values);
    }
}
