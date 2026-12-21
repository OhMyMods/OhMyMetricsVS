using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Tests.Measurements;

public sealed class LogEntriesTest
{
    [Fact]
    public void Levels_that_are_not_given_count_nothing()
    {
        Assert.Equal(new LogEntries(Warnings: 0, Errors: 1, Fatals: 0), new LogEntries(Errors: 1));
    }

    [Fact]
    public void Each_count_is_measured_with_its_level()
    {
        var entries = new LogEntries(Warnings: 7, Errors: 2, Fatals: 1);

        var measurements = entries
            .ToMeasurements()
            .Select(measurement =>
                (measurement.Value, Level: Tag(measurement.Tags, "vintagestory.log.level"))
            );

        Assert.Equal([(7, "warning"), (2, "error"), (1, "fatal")], measurements);
    }

    [Fact]
    public void Each_measurement_carries_only_the_level()
    {
        var entries = new LogEntries(Warnings: 7, Errors: 2, Fatals: 1);

        Assert.All(entries.ToMeasurements(), measurement =>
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
