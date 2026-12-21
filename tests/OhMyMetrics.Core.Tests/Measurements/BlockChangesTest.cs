using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Tests.Measurements;

public sealed class BlockChangesTest
{
    [Fact]
    public void Actions_that_are_not_given_count_nothing()
    {
        Assert.Equal(new BlockChanges(Placed: 0, Broken: 1), new BlockChanges(Broken: 1));
    }

    [Fact]
    public void Each_count_is_measured_with_its_action()
    {
        var changes = new BlockChanges(Placed: 5, Broken: 2);

        var measurements = changes
            .ToMeasurements()
            .Select(measurement =>
                (measurement.Value, Action: Tag(measurement.Tags, "vintagestory.block.action"))
            );

        Assert.Equal([(5, "place"), (2, "break")], measurements);
    }

    [Fact]
    public void Each_measurement_carries_only_the_action()
    {
        var changes = new BlockChanges(Placed: 5, Broken: 2);

        Assert.All(changes.ToMeasurements(), measurement =>
            Assert.Equal(1, measurement.Tags.Length)
        );
    }

    private static string? Tag(ReadOnlySpan<KeyValuePair<string, object?>> tags, string key)
    {
        foreach (var tag in tags)
        {
            if (tag.Key == key)
                return (string?)tag.Value;
        }

        return null;
    }
}
