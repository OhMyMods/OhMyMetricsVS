using OhMyMetrics.Core.Measurements;

namespace OhMyMetrics.Core.Tests.Measurements;

public sealed class ChunkGenerationPassesTest
{
    [Fact]
    public void Passes_that_are_not_given_count_nothing()
    {
        Assert.Equal(
            new ChunkGenerationPasses(
                Terrain: 0,
                TerrainFeatures: 0,
                Vegetation: 8,
                NeighbourSunLightFlood: 0,
                PreDone: 0
            ),
            new ChunkGenerationPasses(Vegetation: 8)
        );
    }

    [Fact]
    public void Each_count_is_measured_with_its_pass()
    {
        var passes = new ChunkGenerationPasses(
            Terrain: 40,
            TerrainFeatures: 32,
            Vegetation: 24,
            NeighbourSunLightFlood: 16,
            PreDone: 8
        );

        var measurements = passes
            .ToMeasurements()
            .Select(measurement =>
                (measurement.Value, Pass: Tag(measurement.Tags, "vintagestory.worldgen.pass"))
            );

        Assert.Equal(
            [
                (40, "terrain"),
                (32, "terrain_features"),
                (24, "vegetation"),
                (16, "neighbour_sun_light_flood"),
                (8, "pre_done"),
            ],
            measurements
        );
    }

    [Fact]
    public void Each_measurement_carries_only_the_pass()
    {
        var passes = new ChunkGenerationPasses(
            Terrain: 40,
            TerrainFeatures: 32,
            Vegetation: 24,
            NeighbourSunLightFlood: 16,
            PreDone: 8
        );

        Assert.All(passes.ToMeasurements(), measurement =>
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
