using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Tests.Measurements;

public sealed class PlayerDeathTest
{
    [Fact]
    public void A_death_is_measured_as_one_death()
    {
        var death = new PlayerDeath("fall");

        Assert.Equal(1, Assert.Single(death.ToMeasurements()).Value);
    }

    [Fact]
    public void A_death_is_measured_with_its_damage_source()
    {
        var death = new PlayerDeath("fall");

        var tags = Assert.Single(death.ToMeasurements()).Tags.ToArray();

        Assert.Equal([new("vintagestory.damage.source", "fall")], tags);
    }
}
