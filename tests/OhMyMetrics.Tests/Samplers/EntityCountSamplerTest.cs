using System.Collections.Concurrent;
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

public sealed class EntityCountSamplerTest
{
    private readonly IServerWorldAccessor _world = Substitute.For<IServerWorldAccessor>();
    private readonly ConcurrentDictionary<long, Entity> _loaded = new();

    public EntityCountSamplerTest() => _world.LoadedEntities.Returns(_loaded);

    private void Load(Type type, string code)
    {
        var entity = (Entity)RuntimeHelpers.GetUninitializedObject(type);
        entity.Code = new AssetLocation(code);
        _loaded[_loaded.Count + 1] = entity;
    }

    [Fact]
    public void Feeds_the_entity_count_metric()
    {
        Assert.Same(WorldMetrics.EntityCount, new EntityCountSampler(_world).Metric);
    }

    [Fact]
    public void Samples_every_thirty_seconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(30), new EntityCountSampler(_world).Interval);
    }

    [Fact]
    public void Samples_without_a_delay()
    {
        Assert.Equal(TimeSpan.Zero, new EntityCountSampler(_world).Delay);
    }

    [Fact]
    public void Counts_nothing_when_no_entity_is_loaded()
    {
        var sampler = new EntityCountSampler(_world);

        Assert.Empty(sampler.Read().Counts);
    }

    [Fact]
    public void Counts_the_loaded_entities_by_domain_kind_and_code()
    {
        Load(typeof(EntityAgent), "game:wolf-male");
        Load(typeof(EntityAgent), "game:wolf-male");
        Load(typeof(EntityAgent), "game:hare-female");
        Load(typeof(EntityItem), "game:item");
        Load(typeof(EntityAgent), "coolmod:drone");
        var sampler = new EntityCountSampler(_world);

        Assert.Equal(
            new Dictionary<EntityCountKey, long>
            {
                [new("game", "creature", "game:wolf-male")] = 2,
                [new("game", "creature", "game:hare-female")] = 1,
                [new("game", "item", "game:item")] = 1,
                [new("coolmod", "creature", "coolmod:drone")] = 1,
            },
            sampler.Read().Counts
        );
    }

    [Theory]
    [InlineData(typeof(EntityItem), "item")]
    [InlineData(typeof(EntityAgent), "creature")]
    [InlineData(typeof(EntityProjectile), "projectile")]
    [InlineData(typeof(EntityBlockFalling), "falling_block")]
    [InlineData(typeof(EntityChunky), "other")]
    public void The_kind_follows_the_entity_class(Type type, string kind)
    {
        Load(type, "game:thing");
        var sampler = new EntityCountSampler(_world);

        Assert.Equal(kind, Assert.Single(sampler.Read().Counts).Key.Kind);
    }

    [Fact]
    public void Players_are_not_counted()
    {
        Load(typeof(EntityPlayer), "game:player");
        Load(typeof(EntityAgent), "game:wolf-male");
        var sampler = new EntityCountSampler(_world);

        Assert.Equal(
            new Dictionary<EntityCountKey, long>
            {
                [new("game", "creature", "game:wolf-male")] = 1,
            },
            sampler.Read().Counts
        );
    }

    [Fact]
    public void Counts_what_is_loaded_at_the_time_of_each_reading()
    {
        Load(typeof(EntityAgent), "game:wolf-male");
        var sampler = new EntityCountSampler(_world);
        sampler.Read();

        _loaded.Clear();

        Assert.Empty(sampler.Read().Counts);
    }
}
