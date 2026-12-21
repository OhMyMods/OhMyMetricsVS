using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Tests.Measurements;

public sealed class BlockEntityCountsTest
{
    private static readonly BlockEntityCountKey Chest = new("game", "game:chest-east");
    private static readonly BlockEntityCountKey Farmland = new("game", "game:farmland-dry-medium");
    private static readonly BlockEntityCountKey Machine = new("coolmod", "coolmod:machine");

    private static BlockEntityCounts Counts(
        params (BlockEntityCountKey Key, long Count)[] counts
    ) => new(counts.ToDictionary(count => count.Key, count => count.Count));

    [Fact]
    public void Counts_that_were_never_given_are_empty()
    {
        Assert.Empty(default(BlockEntityCounts).Counts);
        Assert.Empty(default(BlockEntityCounts).ToMeasurements());
    }

    [Fact]
    public void Each_count_is_measured_with_its_domain_and_block_code()
    {
        var measurement = Assert.Single(Counts((Chest, 3)).ToMeasurements());

        Assert.Equal(3, measurement.Value);
        Assert.Equal(
            [new("vintagestory.domain", "game"), new("vintagestory.block.code", "game:chest-east")],
            measurement.Tags.ToArray()
        );
    }

    [Fact]
    public void Every_block_code_is_measured()
    {
        var measured = Counts((Chest, 3), (Farmland, 20), (Machine, 7))
            .ToMeasurements()
            .Select(measurement => measurement.Value);

        Assert.Equal([3, 7, 20], measured.Order());
    }

    [Fact]
    public void Subtracting_gives_the_change_of_every_block_code()
    {
        var difference = Counts((Chest, 5), (Farmland, 20)) - Counts((Chest, 3), (Farmland, 20));

        Assert.Equal(
            new Dictionary<BlockEntityCountKey, long> { [Chest] = 2, [Farmland] = 0 },
            difference.Counts
        );
    }

    [Fact]
    public void A_block_code_that_is_no_longer_counted_changes_by_all_it_had()
    {
        var difference = Counts((Farmland, 20)) - Counts((Chest, 3), (Farmland, 20));

        Assert.Equal(
            new Dictionary<BlockEntityCountKey, long> { [Chest] = -3, [Farmland] = 0 },
            difference.Counts
        );
    }

    [Fact]
    public void A_block_code_that_is_counted_for_the_first_time_changes_by_its_count()
    {
        var difference = Counts((Chest, 3), (Machine, 7)) - Counts((Chest, 3));

        Assert.Equal(
            new Dictionary<BlockEntityCountKey, long> { [Chest] = 0, [Machine] = 7 },
            difference.Counts
        );
    }

    [Fact]
    public void Subtracting_nothing_leaves_the_counts()
    {
        var difference = Counts((Chest, 3), (Farmland, 20)) - default(BlockEntityCounts);

        Assert.Equal(
            new Dictionary<BlockEntityCountKey, long> { [Chest] = 3, [Farmland] = 20 },
            difference.Counts
        );
    }
}
