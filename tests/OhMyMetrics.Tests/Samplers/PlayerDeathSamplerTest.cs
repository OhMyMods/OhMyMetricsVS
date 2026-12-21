using NSubstitute;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class PlayerDeathSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly List<PlayerDeath> _recorded = [];
    private PlayerDeathDelegate? _died;

    public PlayerDeathSamplerTest()
    {
        _events
            .When(events => events.PlayerDeath += Arg.Any<PlayerDeathDelegate>())
            .Do(call => _died += call.Arg<PlayerDeathDelegate>());
        _events
            .When(events => events.PlayerDeath -= Arg.Any<PlayerDeathDelegate>())
            .Do(call => _died -= call.Arg<PlayerDeathDelegate>());
    }

    private PlayerDeathSampler CreateSampler()
    {
        var sampler = new PlayerDeathSampler(_events);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    private void Die(EnumDamageSource source) =>
        _died!(null!, new DamageSource { Source = source });

    [Fact]
    public void Feeds_the_player_deaths_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(PlayerMetrics.PlayerDeaths, sampler.Metric);
    }

    [Theory]
    [InlineData(EnumDamageSource.Block, "block")]
    [InlineData(EnumDamageSource.Player, "player")]
    [InlineData(EnumDamageSource.Fall, "fall")]
    [InlineData(EnumDamageSource.Drown, "drown")]
    [InlineData(EnumDamageSource.Revive, "revive")]
    [InlineData(EnumDamageSource.Void, "void")]
    [InlineData(EnumDamageSource.Suicide, "suicide")]
    [InlineData(EnumDamageSource.Internal, "internal")]
    [InlineData(EnumDamageSource.Entity, "entity")]
    [InlineData(EnumDamageSource.Explosion, "explosion")]
    [InlineData(EnumDamageSource.Machine, "machine")]
    [InlineData(EnumDamageSource.Unknown, "unknown")]
    [InlineData(EnumDamageSource.Weather, "weather")]
    [InlineData(EnumDamageSource.Bleed, "bleed")]
    [InlineData((EnumDamageSource)42, "unknown")]
    public void The_source_is_the_one_the_server_gives(EnumDamageSource source, string expected)
    {
        using var sampler = CreateSampler();

        Die(source);

        Assert.Equal([new PlayerDeath(expected)], _recorded);
    }

    [Fact]
    public void Every_source_the_server_knows_has_its_own_name()
    {
        using var sampler = CreateSampler();

        foreach (var source in Enum.GetValues<EnumDamageSource>())
            Die(source);

        Assert.Equal(Enum.GetValues<EnumDamageSource>().Length, _recorded.Distinct().Count());
    }

    [Fact]
    public void The_source_is_unknown_when_the_server_gives_none()
    {
        using var sampler = CreateSampler();

        _died!(null!, null!);

        Assert.Equal([new PlayerDeath("unknown")], _recorded);
    }

    [Fact]
    public void Records_every_death_when_it_happens()
    {
        using var sampler = CreateSampler();

        Die(EnumDamageSource.Fall);
        Die(EnumDamageSource.Entity);
        Die(EnumDamageSource.Fall);

        Assert.Equal(
            [new PlayerDeath("fall"), new PlayerDeath("entity"), new PlayerDeath("fall")],
            _recorded
        );
    }

    [Fact]
    public void Records_nothing_until_a_player_dies()
    {
        using var sampler = CreateSampler();

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_died);
    }
}
