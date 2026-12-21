using System.Reflection;
using System.Runtime.CompilerServices;
using NSubstitute;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class PlayerPingSamplerTest
{
    private readonly IWorldAccessor _world = Substitute.For<IWorldAccessor>();

    private static IPlayer PlayerWithPing(float seconds)
    {
        var client = (ConnectedClient)
            RuntimeHelpers.GetUninitializedObject(typeof(ConnectedClient));
        client.LastPing = seconds;
        var player = PlayerWithoutConnection();
        typeof(ServerPlayer)
            .GetField("client", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(player, client);
        return player;
    }

    private static IPlayer PlayerWithoutConnection() =>
        (ServerPlayer)RuntimeHelpers.GetUninitializedObject(typeof(ServerPlayer));

    [Fact]
    public void Feeds_the_player_ping_metric()
    {
        Assert.Same(PlayerMetrics.PlayerPing, new PlayerPingSampler(null!).Metric);
    }

    [Fact]
    public void Samples_every_five_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), new PlayerPingSampler(null!).Interval);
    }

    [Fact]
    public void Reports_the_ping_of_every_online_player()
    {
        _world.AllOnlinePlayers.Returns([
            PlayerWithPing(0.05f),
            PlayerWithPing(0.25f),
            PlayerWithPing(1.5f),
        ]);
        var sampler = new PlayerPingSampler(_world);

        Assert.Equal(
            [TimeSpan.FromSeconds(0.05f), TimeSpan.FromSeconds(0.25f), TimeSpan.FromSeconds(1.5f)],
            sampler.Read()
        );
    }

    [Fact]
    public void Skips_a_player_who_has_not_answered_a_ping_yet()
    {
        _world.AllOnlinePlayers.Returns([PlayerWithPing(0), PlayerWithPing(0.05f)]);
        var sampler = new PlayerPingSampler(_world);

        Assert.Equal([TimeSpan.FromSeconds(0.05f)], sampler.Read());
    }

    [Fact]
    public void Reports_a_ping_of_one_millisecond()
    {
        _world.AllOnlinePlayers.Returns([PlayerWithPing(0.001f)]);
        var sampler = new PlayerPingSampler(_world);

        Assert.Equal([TimeSpan.FromSeconds(0.001f)], sampler.Read());
    }

    [Fact]
    public void Skips_a_player_whose_connection_is_gone()
    {
        _world.AllOnlinePlayers.Returns([PlayerWithPing(0.05f), PlayerWithoutConnection()]);
        var sampler = new PlayerPingSampler(_world);

        Assert.Equal([TimeSpan.FromSeconds(0.05f)], sampler.Read());
    }

    [Fact]
    public void Reports_nothing_while_nobody_is_online()
    {
        _world.AllOnlinePlayers.Returns([]);
        var sampler = new PlayerPingSampler(_world);

        Assert.Empty(sampler.Read());
    }

    [Fact]
    public void Reads_the_pings_again_on_every_sample()
    {
        _world.AllOnlinePlayers.Returns([PlayerWithPing(0.05f)]);
        var sampler = new PlayerPingSampler(_world);
        sampler.Read();

        _world.AllOnlinePlayers.Returns([PlayerWithPing(0.25f), PlayerWithPing(0.5f)]);

        Assert.Equal([TimeSpan.FromSeconds(0.25f), TimeSpan.FromSeconds(0.5f)], sampler.Read());
    }
}
