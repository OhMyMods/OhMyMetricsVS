using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class PlayerJoinSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly List<long> _recorded = [];
    private PlayerDelegate? _nowPlaying;

    public PlayerJoinSamplerTest()
    {
        _events
            .When(events => events.PlayerNowPlaying += Arg.Any<PlayerDelegate>())
            .Do(call => _nowPlaying += call.Arg<PlayerDelegate>());
        _events
            .When(events => events.PlayerNowPlaying -= Arg.Any<PlayerDelegate>())
            .Do(call => _nowPlaying -= call.Arg<PlayerDelegate>());
    }

    private PlayerJoinSampler CreateSampler()
    {
        var sampler = new PlayerJoinSampler(_events);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    [Fact]
    public void Feeds_the_player_joined_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(PlayerMetrics.PlayerJoined, sampler.Metric);
    }

    [Fact]
    public void A_player_who_is_now_playing_counts_as_one()
    {
        using var sampler = CreateSampler();

        _nowPlaying!(null!);

        Assert.Equal([1L], _recorded);
    }

    [Fact]
    public void Records_every_join_when_it_happens()
    {
        using var sampler = CreateSampler();

        _nowPlaying!(null!);
        _nowPlaying!(null!);
        _nowPlaying!(null!);

        Assert.Equal([1L, 1L, 1L], _recorded);
    }

    [Fact]
    public void Records_nothing_until_a_player_is_playing()
    {
        using var sampler = CreateSampler();

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Does_not_listen_to_the_join_that_precedes_loading()
    {
        using var sampler = CreateSampler();

        _events.DidNotReceive().PlayerJoin += Arg.Any<PlayerDelegate>();
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_nowPlaying);
    }
}
