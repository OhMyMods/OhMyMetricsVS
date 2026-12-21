using OhMyMetrics.Core.Metrics;

namespace OhMyMetrics.Core.Tests.Samplers;

public sealed class StateSamplerTest
{
    private static readonly UpDownCounterMetric Level = new(
        "OhMyMetrics.Test",
        "level",
        "{thing}",
        "A level"
    );

    [Fact]
    public void A_sampler_names_the_metric_it_feeds()
    {
        var sampler = new TestStateSampler<long>(Level, TimeSpan.FromSeconds(5), () => 3);

        Assert.Same(Level, sampler.Metric);
    }

    [Fact]
    public void Read_returns_the_current_value()
    {
        var value = 3;
        var sampler = new TestStateSampler<long>(Level, TimeSpan.FromSeconds(5), () => value);

        Assert.Equal(3, sampler.Read());
        value = 5;
        Assert.Equal(5, sampler.Read());
    }

    [Fact]
    public void Attaching_creates_the_instrument_of_the_metric()
    {
        using var meter = new RecordingMeter();
        var scheduler = new MockScheduler();
        var sampler = new TestStateSampler<long>(Level, TimeSpan.FromSeconds(5), () => 3);

        sampler.Attach(meter.Meter, scheduler.Schedule);

        Assert.Equal("level", Assert.Single(meter.Published).Name);
    }

    [Fact]
    public void Attaching_registers_with_the_scheduler_at_the_samplers_interval()
    {
        using var meter = new RecordingMeter();
        var scheduler = new MockScheduler();
        var sampler = new TestStateSampler<long>(Level, TimeSpan.FromSeconds(9), () => 3);

        sampler.Attach(meter.Meter, scheduler.Schedule);

        var registration = Assert.Single(scheduler.Registrations);
        Assert.Equal(TimeSpan.FromSeconds(9), registration.Interval);
    }

    [Fact]
    public void Attaching_registers_without_a_delay_by_default()
    {
        using var meter = new RecordingMeter();
        var scheduler = new MockScheduler();
        var sampler = new TestStateSampler<long>(Level, TimeSpan.FromSeconds(9), () => 3);

        sampler.Attach(meter.Meter, scheduler.Schedule);

        Assert.Equal(TimeSpan.Zero, Assert.Single(scheduler.Registrations).Delay);
    }

    [Fact]
    public void Attaching_registers_with_the_samplers_delay()
    {
        using var meter = new RecordingMeter();
        var scheduler = new MockScheduler();
        var sampler = new TestStateSampler<long>(
            Level,
            TimeSpan.FromSeconds(9),
            () => 3,
            TimeSpan.FromSeconds(4)
        );

        sampler.Attach(meter.Meter, scheduler.Schedule);

        Assert.Equal(TimeSpan.FromSeconds(4), Assert.Single(scheduler.Registrations).Delay);
    }

    [Fact]
    public void Attaching_reads_and_writes_nothing_by_itself()
    {
        using var meter = new RecordingMeter();
        var scheduler = new MockScheduler();
        var reads = 0;
        var sampler = new TestStateSampler<long>(Level, TimeSpan.FromSeconds(5), () => ++reads);

        sampler.Attach(meter.Meter, scheduler.Schedule);

        Assert.Equal(0, reads);
        Assert.Empty(meter.Recorded);
    }

    [Fact]
    public void The_scheduled_action_reads_the_sampler_and_writes_to_the_instrument()
    {
        using var meter = new RecordingMeter();
        var scheduler = new MockScheduler();
        var value = 5;
        var sampler = new TestStateSampler<long>(Level, TimeSpan.FromSeconds(5), () => value);
        sampler.Attach(meter.Meter, scheduler.Schedule);

        scheduler.Registrations[0].Action();
        value = 8;
        scheduler.Registrations[0].Action();

        Assert.Equal([5, 3], meter.Values);
    }

    [Fact]
    public void Disposing_the_attachment_releases_the_registration()
    {
        using var meter = new RecordingMeter();
        var scheduler = new MockScheduler();
        var sampler = new TestStateSampler<long>(Level, TimeSpan.FromSeconds(5), () => 3);
        var attachment = sampler.Attach(meter.Meter, scheduler.Schedule);

        attachment.Dispose();

        Assert.True(scheduler.Registrations[0].Disposed);
    }

    [Fact]
    public void Each_attachment_feeds_its_own_instrument_from_zero()
    {
        using var first = new RecordingMeter();
        using var second = new RecordingMeter();
        var scheduler = new MockScheduler();
        var sampler = new TestStateSampler<long>(Level, TimeSpan.FromSeconds(5), () => 5);
        sampler.Attach(first.Meter, scheduler.Schedule);
        scheduler.Registrations[0].Action();

        sampler.Attach(second.Meter, scheduler.Schedule);
        scheduler.Registrations[1].Action();

        Assert.Equal([5], first.Values);
        Assert.Equal([5], second.Values);
    }
}
