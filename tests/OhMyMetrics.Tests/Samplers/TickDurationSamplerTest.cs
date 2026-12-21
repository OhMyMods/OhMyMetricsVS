using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;

namespace OhMyMetrics.Tests.Samplers;

public sealed class TickDurationSamplerTest
{
    [Fact]
    public void Feeds_the_tick_duration_metric()
    {
        Assert.Same(ServerMetrics.TickDuration, new TickDurationSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_tick()
    {
        Assert.Equal(TimeSpan.Zero, new TickDurationSampler(null!).Interval);
    }

    [Fact]
    public void Reports_nothing_while_no_tick_has_completed()
    {
        var server = TestServer.Create();
        server.StatsCollector[0].ticksTotal = 1;
        server.StatsCollector[0].tickTimes[0] = 10;
        server.StatsCollector[0].tickTimeIndex = 1;
        var sampler = new TickDurationSampler(server);
        sampler.Read();
        server.StatsCollectorIndex = 1;

        Assert.Empty(sampler.Read());
    }

    [Fact]
    public void Reports_the_most_recently_written_tick_time()
    {
        var server = TestServer.Create();
        var stats = server.StatsCollector[0];
        stats.ticksTotal = 3;
        stats.tickTimes[0] = 10;
        stats.tickTimes[1] = 20;
        stats.tickTimes[2] = 33;
        stats.tickTimeIndex = 3;
        var sampler = new TickDurationSampler(server);

        Assert.Equal([TimeSpan.FromMilliseconds(33)], sampler.Read());
    }

    [Fact]
    public void Reports_the_last_slot_when_the_write_position_has_wrapped_around()
    {
        var server = TestServer.Create();
        var stats = server.StatsCollector[0];
        stats.ticksTotal = stats.tickTimes.Length;
        stats.tickTimes[0] = 10;
        stats.tickTimes[^1] = 250;
        stats.tickTimeIndex = 0;
        var sampler = new TickDurationSampler(server);

        Assert.Equal([TimeSpan.FromMilliseconds(250)], sampler.Read());
    }

    [Fact]
    public void Reads_the_statistics_window_the_server_is_currently_writing()
    {
        var server = TestServer.Create();
        server.StatsCollector[0].ticksTotal = 1;
        server.StatsCollector[0].tickTimes[0] = 10;
        server.StatsCollector[0].tickTimeIndex = 1;
        server.StatsCollector[2].ticksTotal = 1;
        server.StatsCollector[2].tickTimes[0] = 50;
        server.StatsCollector[2].tickTimeIndex = 1;
        server.StatsCollectorIndex = 2;
        var sampler = new TickDurationSampler(server);

        Assert.Equal([TimeSpan.FromMilliseconds(50)], sampler.Read());
    }
}
