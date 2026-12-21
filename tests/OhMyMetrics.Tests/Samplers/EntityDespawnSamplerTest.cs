using System.Runtime.CompilerServices;
using NSubstitute;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace OhMyMetrics.Tests.Samplers;

public sealed class EntityDespawnSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly List<EntityDespawn> _recorded = [];
    private EntityDespawnDelegate? _despawned;

    public EntityDespawnSamplerTest()
    {
        _events
            .When(events => events.OnEntityDespawn += Arg.Any<EntityDespawnDelegate>())
            .Do(call => _despawned += call.Arg<EntityDespawnDelegate>());
        _events
            .When(events => events.OnEntityDespawn -= Arg.Any<EntityDespawnDelegate>())
            .Do(call => _despawned -= call.Arg<EntityDespawnDelegate>());
    }

    private EntityDespawnSampler CreateSampler()
    {
        var sampler = new EntityDespawnSampler(_events);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    private static Entity EntityOf(Type type, string code)
    {
        var entity = (Entity)RuntimeHelpers.GetUninitializedObject(type);
        entity.Code = new AssetLocation(code);
        return entity;
    }

    private static EntityDespawnData Because(EnumDespawnReason reason) => new() { Reason = reason };

    [Fact]
    public void Feeds_the_entity_despawned_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(WorldMetrics.EntityDespawned, sampler.Metric);
    }

    [Fact]
    public void A_despawned_entity_is_recorded_with_its_domain_kind_reason_and_code()
    {
        using var sampler = CreateSampler();

        _despawned!(
            EntityOf(typeof(EntityAgent), "coolmod:drone"),
            Because(EnumDespawnReason.Death)
        );

        Assert.Equal(
            [new EntityDespawn("coolmod", "creature", "death", "coolmod:drone")],
            _recorded
        );
    }

    [Theory]
    [InlineData(EnumDespawnReason.Death, "death")]
    [InlineData(EnumDespawnReason.Combusted, "combusted")]
    [InlineData(EnumDespawnReason.OutOfRange, "out_of_range")]
    [InlineData(EnumDespawnReason.PickedUp, "picked_up")]
    [InlineData(EnumDespawnReason.Unload, "unload")]
    [InlineData(EnumDespawnReason.Disconnect, "disconnect")]
    [InlineData(EnumDespawnReason.Expire, "expire")]
    [InlineData(EnumDespawnReason.Removed, "removed")]
    [InlineData((EnumDespawnReason)42, "unknown")]
    public void The_reason_is_the_one_the_server_gives(EnumDespawnReason reason, string expected)
    {
        using var sampler = CreateSampler();

        _despawned!(EntityOf(typeof(EntityAgent), "game:wolf-male"), Because(reason));

        Assert.Equal(expected, Assert.Single(_recorded).Reason);
    }

    [Fact]
    public void Every_reason_the_server_knows_has_a_name()
    {
        using var sampler = CreateSampler();

        foreach (var reason in Enum.GetValues<EnumDespawnReason>())
            _despawned!(EntityOf(typeof(EntityAgent), "game:wolf-male"), Because(reason));

        Assert.DoesNotContain(_recorded, despawn => despawn.Reason == "unknown");
    }

    [Fact]
    public void The_reason_is_unknown_when_the_server_gives_none()
    {
        using var sampler = CreateSampler();

        _despawned!(EntityOf(typeof(EntityAgent), "game:wolf-male"), null);

        Assert.Equal(
            [new EntityDespawn("game", "creature", "unknown", "game:wolf-male")],
            _recorded
        );
    }

    [Fact]
    public void The_kind_follows_the_entity_class()
    {
        using var sampler = CreateSampler();

        _despawned!(EntityOf(typeof(EntityItem), "game:item"), Because(EnumDespawnReason.PickedUp));

        Assert.Equal([new EntityDespawn("game", "item", "picked_up", "game:item")], _recorded);
    }

    [Fact]
    public void Records_every_despawn_when_it_happens()
    {
        using var sampler = CreateSampler();

        _despawned!(
            EntityOf(typeof(EntityAgent), "game:wolf-male"),
            Because(EnumDespawnReason.Death)
        );
        _despawned!(
            EntityOf(typeof(EntityAgent), "game:wolf-male"),
            Because(EnumDespawnReason.Unload)
        );
        _despawned!(
            EntityOf(typeof(EntityAgent), "game:wolf-male"),
            Because(EnumDespawnReason.Death)
        );

        Assert.Equal(
            [
                new EntityDespawn("game", "creature", "death", "game:wolf-male"),
                new EntityDespawn("game", "creature", "unload", "game:wolf-male"),
                new EntityDespawn("game", "creature", "death", "game:wolf-male"),
            ],
            _recorded
        );
    }

    [Fact]
    public void Players_are_not_counted()
    {
        using var sampler = CreateSampler();

        _despawned!(
            EntityOf(typeof(EntityPlayer), "game:player"),
            Because(EnumDespawnReason.Disconnect)
        );

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_despawned);
    }
}
