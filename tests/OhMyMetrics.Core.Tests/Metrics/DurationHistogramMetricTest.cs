using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Metrics;

public sealed class DurationHistogramMetricTest
{
    private static readonly DurationHistogramMetric Elapsed = new(
        "OhMyMetrics.Test",
        "elapsed",
        "Time elapsed"
    )
    {
        Buckets = [1, 2, 5],
    };

    [Fact]
    public void Histogram_fed_by_a_polled_sampler_is_created_in_seconds_with_the_given_name_description_and_buckets()
    {
        using var meter = new RecordingMeter();

        Elapsed.CreateStateWriter(meter.Meter);

        var histogram = Assert.IsType<Histogram<double>>(Assert.Single(meter.Published));
        Assert.Equal("elapsed", histogram.Name);
        Assert.Equal("s", histogram.Unit);
        Assert.Equal("Time elapsed", histogram.Description);
        Assert.Equal([1, 2, 5], histogram.Advice!.HistogramBucketBoundaries);
    }

    [Fact]
    public void Histogram_fed_by_an_event_sampler_is_created_in_seconds_with_the_given_name_description_and_buckets()
    {
        using var meter = new RecordingMeter();

        Elapsed.CreateEventWriter(meter.Meter);

        var histogram = Assert.IsType<Histogram<double>>(Assert.Single(meter.Published));
        Assert.Equal("elapsed", histogram.Name);
        Assert.Equal("s", histogram.Unit);
        Assert.Equal("Time elapsed", histogram.Description);
        Assert.Equal([1, 2, 5], histogram.Advice!.HistogramBucketBoundaries);
    }

    [Fact]
    public void Nothing_is_recorded_until_a_value_is_written()
    {
        using var meter = new RecordingMeter();

        Elapsed.CreateStateWriter(meter.Meter);
        Elapsed.CreateEventWriter(meter.Meter);

        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void Every_polled_duration_is_recorded_in_seconds()
    {
        using var meter = new RecordingMeter();
        var write = Elapsed.CreateStateWriter(meter.Meter);

        write([TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(2)]);
        write([TimeSpan.FromSeconds(3)]);

        Assert.Equal([0.25, 2, 3], meter.Values);
    }

    [Fact]
    public void A_poll_without_durations_records_nothing()
    {
        using var meter = new RecordingMeter();
        var write = Elapsed.CreateStateWriter(meter.Meter);

        write([]);

        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void Every_duration_of_an_event_is_recorded_in_seconds()
    {
        using var meter = new RecordingMeter();
        var write = Elapsed.CreateEventWriter(meter.Meter);

        write([TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(2)]);
        write([TimeSpan.FromSeconds(3)]);

        Assert.Equal([0.25, 2, 3], meter.Values);
    }

    [Fact]
    public void An_event_without_durations_records_nothing()
    {
        using var meter = new RecordingMeter();
        var write = Elapsed.CreateEventWriter(meter.Meter);

        write([]);

        Assert.Empty(meter.Recorded);
    }
}
