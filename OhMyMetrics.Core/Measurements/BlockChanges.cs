using System.Diagnostics.Metrics;
using OhMyMetrics.Core.Namespaces;

namespace OhMyMetrics.Core.Measurements;

public readonly record struct BlockChanges(long Placed = 0, long Broken = 0)
    : IMeasurementGroup<long>
{
    private static readonly KeyValuePair<string, object?> Place = new(
        AttributeKeys.BlockAction,
        "place"
    );
    private static readonly KeyValuePair<string, object?> Break = new(
        AttributeKeys.BlockAction,
        "break"
    );

    public Measurement<long>[] ToMeasurements() => [new(Placed, Place), new(Broken, Break)];
}
