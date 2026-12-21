using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class UptimeSamplerTest
{
    [Fact]
    public void Feeds_the_uptime_metric()
    {
        Assert.Same(ServerMetrics.Uptime, new UptimeSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_five_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), new UptimeSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_server_uptime_in_seconds_as_a_time_span()
    {
        var server = Substitute.For<IServerAPI>();
        server.ServerUptimeSeconds.Returns(90);
        var sampler = new UptimeSampler(server);

        Assert.Equal(TimeSpan.FromSeconds(90), sampler.Read());
    }
}
