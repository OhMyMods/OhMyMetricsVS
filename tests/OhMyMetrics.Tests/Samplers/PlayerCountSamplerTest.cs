using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;

namespace OhMyMetrics.Tests.Samplers;

public sealed class PlayerCountSamplerTest
{
    [Fact]
    public void Feeds_the_player_count_metric()
    {
        Assert.Same(PlayerMetrics.PlayerCount, new PlayerCountSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_five_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), new PlayerCountSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_number_of_online_players()
    {
        var world = Substitute.For<IWorldAccessor>();
        world.AllOnlinePlayers.Returns(new IPlayer[3]);
        var sampler = new PlayerCountSampler(world);

        Assert.Equal(3, sampler.Read());
    }
}
