using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class PlayerLimitSamplerTest
{
    [Fact]
    public void Feeds_the_player_limit_metric()
    {
        Assert.Same(PlayerMetrics.PlayerLimit, new PlayerLimitSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_fifteen_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(15), new PlayerLimitSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_configured_maximum_number_of_clients()
    {
        var server = Substitute.For<IServerAPI>();
        server.Config.MaxClients.Returns(16);
        var sampler = new PlayerLimitSampler(server);

        Assert.Equal(16, sampler.Read());
    }
}
