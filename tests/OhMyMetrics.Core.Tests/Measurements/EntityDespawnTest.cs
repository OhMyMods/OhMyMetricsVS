using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Tests.Measurements;

public sealed class EntityDespawnTest
{
    [Fact]
    public void A_despawn_is_measured_as_one_entity()
    {
        var despawn = new EntityDespawn("game", "creature", "death", "game:wolf-male");

        Assert.Equal(1, Assert.Single(despawn.ToMeasurements()).Value);
    }

    [Fact]
    public void A_despawn_is_measured_with_its_domain_kind_reason_and_code()
    {
        var despawn = new EntityDespawn("game", "creature", "death", "game:wolf-male");

        var tags = Assert.Single(despawn.ToMeasurements()).Tags.ToArray();

        Assert.Equal(
            [
                new("vintagestory.domain", "game"),
                new("vintagestory.entity.kind", "creature"),
                new("vintagestory.despawn.reason", "death"),
                new("vintagestory.entity.code", "game:wolf-male"),
            ],
            tags
        );
    }
}
