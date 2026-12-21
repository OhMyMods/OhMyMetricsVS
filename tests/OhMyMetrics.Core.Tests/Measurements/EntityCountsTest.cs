using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Tests.Measurements;

public sealed class EntityCountsTest
{
    private static readonly EntityCountKey Wolf = new("game", "creature", "game:wolf-male");
    private static readonly EntityCountKey Hare = new("game", "creature", "game:hare-female");
    private static readonly EntityCountKey Drone = new("coolmod", "other", "coolmod:drone");

    private static EntityCounts Counts(params (EntityCountKey Key, long Count)[] counts) =>
        new(counts.ToDictionary(count => count.Key, count => count.Count));

    [Fact]
    public void Counts_that_were_never_given_are_empty()
    {
        Assert.Empty(default(EntityCounts).Counts);
        Assert.Empty(default(EntityCounts).ToMeasurements());
    }

    [Fact]
    public void Each_count_is_measured_with_its_domain_kind_and_code()
    {
        var measurement = Assert.Single(Counts((Wolf, 3)).ToMeasurements());

        Assert.Equal(3, measurement.Value);
        Assert.Equal(
            [
                new("vintagestory.domain", "game"),
                new("vintagestory.entity.kind", "creature"),
                new("vintagestory.entity.code", "game:wolf-male"),
            ],
            measurement.Tags.ToArray()
        );
    }

    [Fact]
    public void Every_code_is_measured()
    {
        var measured = Counts((Wolf, 3), (Hare, 2), (Drone, 7))
            .ToMeasurements()
            .Select(measurement => measurement.Value);

        Assert.Equal([2, 3, 7], measured.Order());
    }

    [Fact]
    public void Subtracting_gives_the_change_of_every_code()
    {
        var difference = Counts((Wolf, 5), (Hare, 2)) - Counts((Wolf, 3), (Hare, 2));

        Assert.Equal(
            new Dictionary<EntityCountKey, long> { [Wolf] = 2, [Hare] = 0 },
            difference.Counts
        );
    }

    [Fact]
    public void A_code_that_is_no_longer_counted_changes_by_all_it_had()
    {
        var difference = Counts((Hare, 2)) - Counts((Wolf, 3), (Hare, 2));

        Assert.Equal(
            new Dictionary<EntityCountKey, long> { [Wolf] = -3, [Hare] = 0 },
            difference.Counts
        );
    }

    [Fact]
    public void A_code_that_is_counted_for_the_first_time_changes_by_its_count()
    {
        var difference = Counts((Wolf, 3), (Drone, 7)) - Counts((Wolf, 3));

        Assert.Equal(
            new Dictionary<EntityCountKey, long> { [Wolf] = 0, [Drone] = 7 },
            difference.Counts
        );
    }

    [Fact]
    public void Subtracting_nothing_leaves_the_counts()
    {
        var difference = Counts((Wolf, 3), (Hare, 2)) - default(EntityCounts);

        Assert.Equal(
            new Dictionary<EntityCountKey, long> { [Wolf] = 3, [Hare] = 2 },
            difference.Counts
        );
    }

    [Fact]
    public void Subtracting_does_not_change_either_side()
    {
        var left = Counts((Wolf, 5));
        var right = Counts((Wolf, 3), (Hare, 2));

        _ = left - right;

        Assert.Equal(new Dictionary<EntityCountKey, long> { [Wolf] = 5 }, left.Counts);
        Assert.Equal(new Dictionary<EntityCountKey, long> { [Wolf] = 3, [Hare] = 2 }, right.Counts);
    }
}
