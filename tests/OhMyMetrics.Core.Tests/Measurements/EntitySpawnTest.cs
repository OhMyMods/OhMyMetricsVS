using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Tests.Measurements;

public sealed class EntitySpawnTest
{
    [Fact]
    public void A_spawn_is_measured_as_one_entity()
    {
        var spawn = new EntitySpawn("game", "creature", "created", "game:wolf-male");

        Assert.Equal(1, Assert.Single(spawn.ToMeasurements()).Value);
    }

    [Fact]
    public void A_spawn_is_measured_with_its_domain_kind_reason_and_code()
    {
        var spawn = new EntitySpawn("game", "creature", "created", "game:wolf-male");

        var tags = Assert.Single(spawn.ToMeasurements()).Tags.ToArray();

        Assert.Equal(
            [
                new("vintagestory.domain", "game"),
                new("vintagestory.entity.kind", "creature"),
                new("vintagestory.spawn.reason", "created"),
                new("vintagestory.entity.code", "game:wolf-male"),
            ],
            tags
        );
    }
}
