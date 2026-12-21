using System.Runtime.CompilerServices;
using NSubstitute;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Namespaces;
using OhMyMetrics.Samplers;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace OhMyMetrics.Tests.Samplers;

public sealed class EntitySpawnSamplerTest
{
    private readonly IServerEventAPI _events = Substitute.For<IServerEventAPI>();
    private readonly List<EntitySpawn> _recorded = [];
    private EntityDelegate? _spawned;
    private EntityDelegate? _loaded;

    public EntitySpawnSamplerTest()
    {
        _events
            .When(events => events.OnEntitySpawn += Arg.Any<EntityDelegate>())
            .Do(call => _spawned += call.Arg<EntityDelegate>());
        _events
            .When(events => events.OnEntitySpawn -= Arg.Any<EntityDelegate>())
            .Do(call => _spawned -= call.Arg<EntityDelegate>());
        _events
            .When(events => events.OnEntityLoaded += Arg.Any<EntityDelegate>())
            .Do(call => _loaded += call.Arg<EntityDelegate>());
        _events
            .When(events => events.OnEntityLoaded -= Arg.Any<EntityDelegate>())
            .Do(call => _loaded -= call.Arg<EntityDelegate>());
    }

    private EntitySpawnSampler CreateSampler()
    {
        var sampler = new EntitySpawnSampler(_events);
        sampler.Recorded += _recorded.Add;
        return sampler;
    }

    private static Entity EntityOf(Type type, string code)
    {
        var entity = (Entity)RuntimeHelpers.GetUninitializedObject(type);
        entity.Code = new AssetLocation(code);
        return entity;
    }

    [Fact]
    public void Feeds_the_entity_spawned_metric()
    {
        using var sampler = CreateSampler();

        Assert.Same(WorldMetrics.EntitySpawned, sampler.Metric);
    }

    [Fact]
    public void A_new_entity_counts_as_created()
    {
        using var sampler = CreateSampler();

        _spawned!(EntityOf(typeof(EntityAgent), "game:wolf-male"));

        Assert.Equal([new EntitySpawn("game", "creature", "created", "game:wolf-male")], _recorded);
    }

    [Fact]
    public void An_entity_that_comes_in_with_its_chunk_counts_as_loaded()
    {
        using var sampler = CreateSampler();

        _loaded!(EntityOf(typeof(EntityAgent), "game:wolf-male"));

        Assert.Equal([new EntitySpawn("game", "creature", "loaded", "game:wolf-male")], _recorded);
    }

    [Theory]
    [InlineData(typeof(EntityItem), "item")]
    [InlineData(typeof(EntityAgent), "creature")]
    [InlineData(typeof(EntityProjectile), "projectile")]
    [InlineData(typeof(EntityBlockFalling), "falling_block")]
    [InlineData(typeof(EntityChunky), "other")]
    public void The_kind_follows_the_entity_class(Type type, string kind)
    {
        using var sampler = CreateSampler();

        _spawned!(EntityOf(type, "game:thing"));

        Assert.Equal(kind, Assert.Single(_recorded).Kind);
    }

    [Fact]
    public void The_domain_is_the_one_of_the_entity_code()
    {
        using var sampler = CreateSampler();

        _spawned!(EntityOf(typeof(EntityAgent), "coolmod:drone"));

        Assert.Equal(
            [new EntitySpawn("coolmod", "creature", "created", "coolmod:drone")],
            _recorded
        );
    }

    [Fact]
    public void Records_every_spawn_when_it_happens()
    {
        using var sampler = CreateSampler();

        _spawned!(EntityOf(typeof(EntityAgent), "game:wolf-male"));
        _loaded!(EntityOf(typeof(EntityAgent), "game:wolf-male"));
        _spawned!(EntityOf(typeof(EntityItem), "game:item"));
        _spawned!(EntityOf(typeof(EntityAgent), "game:wolf-male"));

        Assert.Equal(
            [
                new EntitySpawn("game", "creature", "created", "game:wolf-male"),
                new EntitySpawn("game", "creature", "loaded", "game:wolf-male"),
                new EntitySpawn("game", "item", "created", "game:item"),
                new EntitySpawn("game", "creature", "created", "game:wolf-male"),
            ],
            _recorded
        );
    }

    [Fact]
    public void Players_are_not_counted()
    {
        using var sampler = CreateSampler();

        _spawned!(EntityOf(typeof(EntityPlayer), "game:player"));
        _loaded!(EntityOf(typeof(EntityPlayer), "game:player"));

        Assert.Empty(_recorded);
    }

    [Fact]
    public void Stops_listening_once_disposed()
    {
        var sampler = CreateSampler();

        sampler.Dispose();

        Assert.Null(_spawned);
        Assert.Null(_loaded);
    }
}
