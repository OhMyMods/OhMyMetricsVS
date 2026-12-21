using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Samplers;

public sealed class EventSamplerTest
{
    private static readonly DurationHistogramMetric Pauses = new(
        "OhMyMetrics.Test",
        "pauses",
        "Time paused"
    )
    {
        Buckets = [1, 2, 5],
    };

    [Fact]
    public void A_sampler_names_the_metric_it_feeds()
    {
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);

        Assert.Same(Pauses, sampler.Metric);
    }

    [Fact]
    public void Attaching_creates_the_instrument_of_the_metric()
    {
        using var meter = new RecordingMeter();
        var scheduler = new MockScheduler();
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);

        sampler.Attach(meter.Meter, scheduler.Schedule);

        Assert.Equal("pauses", Assert.Single(meter.Published).Name);
    }

    [Fact]
    public void Attaching_does_not_use_the_scheduler()
    {
        using var meter = new RecordingMeter();
        var scheduler = new MockScheduler();
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);

        sampler.Attach(meter.Meter, scheduler.Schedule);

        Assert.Empty(scheduler.Registrations);
    }

    [Fact]
    public void A_recorded_sample_is_written_to_the_instrument_when_it_happens()
    {
        using var meter = new RecordingMeter();
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);
        sampler.Attach(meter.Meter, new MockScheduler().Schedule);

        sampler.Raise([TimeSpan.FromSeconds(2)]);
        sampler.Raise([TimeSpan.FromMilliseconds(500)]);

        Assert.Equal([2, 0.5], meter.Values);
    }

    [Fact]
    public void A_sample_recorded_while_the_sampler_is_not_attached_is_dropped()
    {
        using var meter = new RecordingMeter();
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);

        sampler.Raise([TimeSpan.FromSeconds(2)]);
        sampler.Attach(meter.Meter, new MockScheduler().Schedule);

        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void Nothing_is_written_after_the_attachment_is_disposed()
    {
        using var meter = new RecordingMeter();
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);
        var attachment = sampler.Attach(meter.Meter, new MockScheduler().Schedule);
        sampler.Raise([TimeSpan.FromSeconds(2)]);

        attachment.Dispose();
        sampler.Raise([TimeSpan.FromSeconds(3)]);

        Assert.Equal([2], meter.Values);
    }

    [Fact]
    public void Every_attachment_receives_a_recorded_sample()
    {
        using var first = new RecordingMeter();
        using var second = new RecordingMeter();
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);
        sampler.Attach(first.Meter, new MockScheduler().Schedule);
        sampler.Attach(second.Meter, new MockScheduler().Schedule);

        sampler.Raise([TimeSpan.FromSeconds(2)]);

        Assert.Equal([2], first.Values);
        Assert.Equal([2], second.Values);
    }

    [Fact]
    public void Disposing_one_attachment_keeps_the_other()
    {
        using var first = new RecordingMeter();
        using var second = new RecordingMeter();
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);
        var attachment = sampler.Attach(first.Meter, new MockScheduler().Schedule);
        sampler.Attach(second.Meter, new MockScheduler().Schedule);

        attachment.Dispose();
        sampler.Raise([TimeSpan.FromSeconds(2)]);

        Assert.Empty(first.Recorded);
        Assert.Equal([2], second.Values);
    }

    [Fact]
    public void A_sample_recorded_on_another_thread_is_written()
    {
        using var meter = new RecordingMeter();
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);
        sampler.Attach(meter.Meter, new MockScheduler().Schedule);
        var recording = new Thread(() => sampler.Raise([TimeSpan.FromSeconds(2)]));

        recording.Start();
        recording.Join();

        Assert.Equal([2], meter.Values);
    }
}
