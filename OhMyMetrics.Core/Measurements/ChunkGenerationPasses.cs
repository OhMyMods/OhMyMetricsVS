using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Measurements;

public readonly record struct ChunkGenerationPasses(
    long Terrain = 0,
    long TerrainFeatures = 0,
    long Vegetation = 0,
    long NeighbourSunLightFlood = 0,
    long PreDone = 0
) : IMeasurementGroup<long>
{
    private static readonly KeyValuePair<string, object?> TerrainPass = new(
        AttributeKeys.WorldgenPass,
        "terrain"
    );
    private static readonly KeyValuePair<string, object?> TerrainFeaturesPass = new(
        AttributeKeys.WorldgenPass,
        "terrain_features"
    );
    private static readonly KeyValuePair<string, object?> VegetationPass = new(
        AttributeKeys.WorldgenPass,
        "vegetation"
    );
    private static readonly KeyValuePair<string, object?> NeighbourSunLightFloodPass = new(
        AttributeKeys.WorldgenPass,
        "neighbour_sun_light_flood"
    );
    private static readonly KeyValuePair<string, object?> PreDonePass = new(
        AttributeKeys.WorldgenPass,
        "pre_done"
    );

    public Measurement<long>[] ToMeasurements() =>
        [
            new(Terrain, TerrainPass),
            new(TerrainFeatures, TerrainFeaturesPass),
            new(Vegetation, VegetationPass),
            new(NeighbourSunLightFlood, NeighbourSunLightFloodPass),
            new(PreDone, PreDonePass),
        ];
}
